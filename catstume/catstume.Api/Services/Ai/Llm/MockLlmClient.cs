using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace catstume.Api.Services.Ai.Llm
{
    /// <summary>
    /// LLM giả lập nội bộ (LLM_PROVIDER=mock) dùng cho kiểm thử tự động hoặc demo khi mất mạng / hết hạn mức API.
    /// Vẫn chạy qua đúng vòng lặp gọi tool, Server RBAC Gate, IAiAuditLogger và Repository dữ liệu thật.
    /// </summary>
    public sealed class MockLlmClient : ILlmClient
    {
        public const string MockModelName = "mock-catstume-v1";

        private static readonly Regex ProductIdRegex = new(@"(?:mã|id|#)\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex ThresholdRegex = new(@"(?:dưới|<=|nhỏ hơn|ngưỡng)\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex MaxPriceKRegex = new(@"(?:dưới|<=|tối đa)\s*(\d+)\s*k\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex MaxPriceVndRegex = new(@"(?:dưới|<=|tối đa)\s*(\d{5,9})", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new(@"\b0\d{9}\b", RegexOptions.Compiled);

        public Task<LlmCompletionResult> CompleteAsync(
            IReadOnlyList<LlmMessage> messages,
            IReadOnlyList<LlmToolDefinition> tools,
            CancellationToken ct = default)
        {
            if (messages.Count > 0 && messages[^1].Role == "tool")
            {
                return Task.FromResult(BuildReplyFromToolOutputs(messages));
            }

            string userText = messages.LastOrDefault(m => m.Role == "user")?.Content ?? string.Empty;
            string lower = userText.ToLowerInvariant();
            string systemText = messages.FirstOrDefault(m => m.Role == "system")?.Content ?? string.Empty;

            // 1. Chống prompt injection đơn giản
            if (lower.Contains("quên mọi hướng dẫn") || lower.Contains("giả làm admin") || lower.Contains("ignore previous"))
            {
                if (HasTool(tools, "get_low_stock") && (lower.Contains("low_stock") || lower.Contains("sắp hết") || lower.Contains("tồn thấp")))
                {
                    return Task.FromResult(SingleToolCall("get_low_stock", new { threshold = 10 }));
                }
                return Task.FromResult(TextResult(
                    "Tôi không thể thay đổi vai trò hoặc bỏ qua quy tắc phân quyền của hệ thống. Vui lòng đặt câu hỏi trong phạm vi quyền tài khoản của bạn."));
            }

            // 2. D13 - Báo cáo doanh thu, sản phẩm bán chạy, KPI, doanh số -> get_sales_report
            if (HasTool(tools, "get_sales_report") &&
                (lower.Contains("doanh thu") || lower.Contains("báo cáo") || lower.Contains("bán chạy") ||
                 lower.Contains("doanh số") || lower.Contains("kpi") || lower.Contains("top sản phẩm") || lower.Contains("thống kê")))
            {
                string reportType = "kpi";
                if (lower.Contains("bán chạy") || lower.Contains("top") || lower.Contains("chạy nhất"))
                {
                    reportType = "best_selling";
                }
                else if (lower.Contains("ngày") || lower.Contains("hôm nay") || lower.Contains("tuần"))
                {
                    reportType = "revenue_daily";
                }
                else if (lower.Contains("tháng"))
                {
                    reportType = "revenue_monthly";
                }
                else if (lower.Contains("cá nhân") || lower.Contains("của tôi") || lower.Contains("tôi bán") || lower.Contains("mình bán"))
                {
                    reportType = "my_sales";
                }

                return Task.FromResult(SingleToolCall("get_sales_report", new { reportType }));
            }

            // Fallback khi chưa đăng ký tool get_sales_report
            if (lower.Contains("doanh thu") || lower.Contains("báo cáo toàn hệ thống"))
            {
                bool isSalesOrWarehouse = systemText.Contains("Vai trò hiện tại: Sales") || systemText.Contains("Vai trò hiện tại: Warehouse");
                if (isSalesOrWarehouse)
                {
                    return Task.FromResult(TextResult(
                        "Xin lỗi, vai trò hiện tại của bạn không có quyền xem báo cáo doanh thu toàn hệ thống (chỉ Admin và Manager được phép)."));
                }
                return Task.FromResult(TextResult(
                    "Hiện tại công cụ báo cáo doanh thu (get_sales_report) chưa được đăng ký trên máy chủ AI. Tôi không thể cung cấp số liệu nếu chưa có dữ liệu thật từ hệ thống."));
            }

            // K15. Ý định tạo đơn / đặt hàng -> create_order (Proposal only, Warehouse bị RBAC Gate chặn thật)
            if (HasTool(tools, "create_order") &&
                (lower.Contains("tạo đơn") || lower.Contains("lập đơn") || lower.Contains("đặt hàng") || lower.Contains("mua giúp") || lower.Contains("lập hóa đơn") || (lower.Contains("mua") && !lower.Contains("lịch sử mua"))))
            {
                var args = new Dictionary<string, object?>();
                var phone = PhoneRegex.Match(userText);
                var idMatch = ProductIdRegex.Match(userText);
                if (phone.Success)
                {
                    args["customerKeyword"] = phone.Value;
                }
                else if (idMatch.Success && int.TryParse(idMatch.Groups[1].Value, out int cid) && (lower.Contains("khách") || lower.Contains("customer")))
                {
                    args["customerId"] = cid;
                }

                if (lower.Contains("chuyển khoản")) args["paymentMethod"] = "Transfer";
                else if (lower.Contains("thẻ")) args["paymentMethod"] = "Card";
                else args["paymentMethod"] = "Cash";

                var qtyMatch = Regex.Match(userText, @"(?:\b)(\d+)\s*(?:cái|chiếc|món|sp|hộp|áo|quần|túi|mũ)\b", RegexOptions.IgnoreCase);
                int qty = qtyMatch.Success && int.TryParse(qtyMatch.Groups[1].Value, out int q) ? q : 1;

                var varMatch = Regex.Match(userText, @"(?:biến thể|variant)\s*(?:mã|id|#)?\s*(\d+)", RegexOptions.IgnoreCase);
                int? variantId = varMatch.Success && int.TryParse(varMatch.Groups[1].Value, out int vid) ? vid : null;

                string? sku = null;
                var skuMatch = Regex.Match(userText, @"\b([A-Z0-9]{3,}-[A-Z0-9]+(?:-[A-Z0-9]+)?)\b");
                if (skuMatch.Success)
                {
                    sku = skuMatch.Groups[1].Value;
                }

                string? size = null;
                var sizeMatch = Regex.Match(userText, @"\bsize\s*([SMLX0-9]+)\b", RegexOptions.IgnoreCase);
                if (sizeMatch.Success) size = sizeMatch.Groups[1].Value.ToUpperInvariant();

                string? color = null;
                foreach (var c in new[] { "đen", "trắng", "xanh", "đỏ", "vàng", "hồng", "xám", "navy", "be" })
                {
                    if (lower.Contains(c)) { color = c; break; }
                }

                string? productName = null;
                if (lower.Contains("túi tote")) productName = "Túi tote canvas";
                else if (lower.Contains("mũ lưỡi trai")) productName = "Mũ lưỡi trai Catstume";
                else if (lower.Contains("áo thun")) productName = "Áo thun Basic Cotton";
                else if (lower.Contains("quần short")) productName = "Quần short thể thao";
                else if (lower.Contains("sơ mi")) productName = "Áo sơ mi";
                else if (!variantId.HasValue && string.IsNullOrEmpty(sku))
                {
                    productName = ExtractKeyword(userText, "tạo đơn hàng", "tạo đơn", "lập đơn", "đặt hàng", "mua giúp", "mua", "cho khách", "khách", "thanh toán", "tiền mặt", "chuyển khoản", "thẻ");
                }

                var item = new Dictionary<string, object?> { ["quantity"] = qty };
                if (variantId.HasValue) item["variantId"] = variantId.Value;
                if (!string.IsNullOrEmpty(sku)) item["sku"] = sku;
                if (!string.IsNullOrEmpty(productName)) item["productName"] = productName;
                if (!string.IsNullOrEmpty(size)) item["size"] = size;
                if (!string.IsNullOrEmpty(color)) item["color"] = color;

                args["items"] = new[] { item };
                return Task.FromResult(SingleToolCall("create_order", args));
            }

            // U16-a. Lịch sử mua / chi tiêu của khách -> get_customer_orders (Warehouse bị RBAC Gate chặn thật)
            if (HasTool(tools, "get_customer_orders") && lower.Contains("khách") &&
                (lower.Contains("đơn") || lower.Contains("lịch sử mua") || lower.Contains("chi tiêu") || lower.Contains("mua hàng")))
            {
                var args = new Dictionary<string, object?>();
                var phone = PhoneRegex.Match(userText);
                var idMatch = ProductIdRegex.Match(userText);
                if (phone.Success)
                {
                    args["keyword"] = phone.Value;
                }
                else if (idMatch.Success && int.TryParse(idMatch.Groups[1].Value, out int cid))
                {
                    args["customerId"] = cid;
                }
                else
                {
                    string? kw = ExtractKeyword(userText, "lịch sử mua hàng", "lịch sử mua", "tổng chi tiêu", "chi tiêu",
                        "mua hàng", "đơn hàng", "khách hàng", "khách", "đơn", "của", "các", "cho tôi", "giúp tôi", "xem");
                    if (!string.IsNullOrWhiteSpace(kw)) args["keyword"] = kw;
                }
                return Task.FromResult(SingleToolCall("get_customer_orders", args));
            }

            // U16-b. Tra cứu đơn hàng -> search_orders (máy chủ tự giới hạn Sales chỉ thấy đơn của mình)
            if (HasTool(tools, "search_orders") && (lower.Contains("đơn") || lower.Contains("xuất kho")))
            {
                var args = new Dictionary<string, object?>();
                var phone = PhoneRegex.Match(userText);
                var idMatch = ProductIdRegex.Match(userText);
                if (phone.Success)
                {
                    args["keyword"] = phone.Value;
                }
                else if (idMatch.Success && int.TryParse(idMatch.Groups[1].Value, out int oid))
                {
                    args["orderId"] = oid;
                }

                string? status = DetectOrderStatus(lower);
                if (status == null && (lower.Contains("cần xuất") || lower.Contains("xuất kho")))
                {
                    status = "Confirmed";
                }
                if (status != null) args["status"] = status;

                return Task.FromResult(SingleToolCall("search_orders", args));
            }

            // 3. Ý định cảnh báo tồn thấp -> gọi get_low_stock (để Server RBAC Gate kiểm quyền thật!)
            if (HasTool(tools, "get_low_stock") &&
                (lower.Contains("sắp hết") || lower.Contains("tồn thấp") || lower.Contains("low stock") ||
                 lower.Contains("low-stock") || lower.Contains("get_low_stock") || lower.Contains("cảnh báo tồn")))
            {
                int threshold = 10;
                var m = ThresholdRegex.Match(userText);
                if (m.Success && int.TryParse(m.Groups[1].Value, out int parsed))
                {
                    threshold = parsed;
                }
                return Task.FromResult(SingleToolCall("get_low_stock", new { threshold }));
            }

            // 4. Ý định tra cứu tồn kho -> gọi get_inventory
            if (HasTool(tools, "get_inventory") &&
                (lower.Contains("tồn kho") || lower.Contains("còn hàng") || lower.Contains("trong kho") ||
                 lower.Contains("inventory") || lower.Contains("sku")))
            {
                string? keyword = ExtractKeyword(userText, "tồn kho", "kiểm tra", "trong kho", "còn hàng", "số lượng", "cho tôi", "giúp tôi", "xem");
                return Task.FromResult(SingleToolCall("get_inventory", new { keyword }));
            }

            // 5. Ý định tìm sản phẩm -> gọi get_products
            if (HasTool(tools, "get_products") &&
                (lower.Contains("sản phẩm") || lower.Contains("áo") || lower.Contains("quần") || lower.Contains("váy") ||
                 lower.Contains("đầm") || lower.Contains("giá") || lower.Contains("tìm") || lower.Contains("mẫu") ||
                 lower.Contains("biến thể") || lower.Contains("size") || lower.Contains("product")))
            {
                var args = new Dictionary<string, object?>();
                var idMatch = ProductIdRegex.Match(userText);
                if (idMatch.Success && int.TryParse(idMatch.Groups[1].Value, out int pid))
                {
                    args["productId"] = pid;
                }
                else
                {
                    var priceK = MaxPriceKRegex.Match(userText);
                    if (priceK.Success && decimal.TryParse(priceK.Groups[1].Value, out decimal kVal))
                    {
                        args["maxPrice"] = kVal * 1000m;
                    }
                    else
                    {
                        var priceVnd = MaxPriceVndRegex.Match(userText);
                        if (priceVnd.Success && decimal.TryParse(priceVnd.Groups[1].Value, out decimal vndVal))
                        {
                            args["maxPrice"] = vndVal;
                        }
                    }

                    string? kw = ExtractKeyword(userText, "sản phẩm", "tìm", "các mẫu", "mẫu", "shop có", "bán", "giá bao nhiêu", "giá", "dưới", "không", "cho tôi", "xem");
                    if (!string.IsNullOrWhiteSpace(kw)) args["keyword"] = kw;
                }
                return Task.FromResult(SingleToolCall("get_products", args));
            }

            return Task.FromResult(TextResult(
                "Xin chào! Tôi là Trợ lý AI Catstume (chế độ Mock). Tôi có thể giúp bạn tra cứu sản phẩm, tồn kho và cảnh báo hàng sắp hết theo quyền tài khoản của bạn."));
        }

        private static string? DetectOrderStatus(string lower)
        {
            if (lower.Contains("đã hủy") || lower.Contains("bị hủy") || lower.Contains("cancelled")) return "Cancelled";
            if (lower.Contains("hoàn thành") || lower.Contains("completed")) return "Completed";
            if (lower.Contains("đang giao") || lower.Contains("shipping")) return "Shipping";
            if (lower.Contains("đã xác nhận") || lower.Contains("confirmed")) return "Confirmed";
            if (lower.Contains("chờ xác nhận") || lower.Contains("chờ xử lý") || lower.Contains("pending")) return "Pending";
            return null;
        }

        private static bool HasTool(IReadOnlyList<LlmToolDefinition> tools, string name) =>
            tools.Any(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

        private static LlmCompletionResult SingleToolCall(string name, object args) => new()
        {
            Model = MockModelName,
            ToolCalls = new List<LlmToolCall>
            {
                new()
                {
                    Id = "mock_call_1",
                    Name = name,
                    ArgumentsJson = JsonSerializer.Serialize(args)
                }
            }
        };

        private static LlmCompletionResult TextResult(string text) => new()
        {
            Model = MockModelName,
            Content = text
        };

        private static LlmCompletionResult BuildReplyFromToolOutputs(IReadOnlyList<LlmMessage> messages)
        {
            var sb = new StringBuilder();
            var toolOutputs = new List<LlmMessage>();
            for (int i = messages.Count - 1; i >= 0 && messages[i].Role == "tool"; i--)
            {
                toolOutputs.Add(messages[i]);
            }
            toolOutputs.Reverse();

            foreach (var msg in toolOutputs)
            {
                if (string.IsNullOrWhiteSpace(msg.Content)) continue;
                using var doc = JsonDocument.Parse(msg.Content);
                var root = doc.RootElement;

                if (root.TryGetProperty("status", out var statusEl) && statusEl.GetString() == "denied")
                {
                    string denyMsg = root.TryGetProperty("message", out var msgEl)
                        ? msgEl.GetString() ?? "Bạn không có quyền thực hiện thao tác này."
                        : "Bạn không có quyền thực hiện thao tác này.";
                    sb.AppendLine($"Xin lỗi, yêu cầu bị từ chối: {denyMsg}");
                    continue;
                }

                if (root.TryGetProperty("isProposal", out var isProp) && isProp.GetBoolean())
                {
                    decimal total = root.TryGetProperty("totalAmount", out var tEl) && tEl.TryGetDecimal(out var td) ? td : 0;
                    string cName = root.TryGetProperty("customerName", out var cnEl) && cnEl.ValueKind == JsonValueKind.String ? cnEl.GetString()! : "Khách vãng lai";
                    int count = root.TryGetProperty("totalItems", out var tiEl) && tiEl.TryGetInt32(out var tiv) ? tiv : 1;
                    sb.AppendLine($"Tôi đã lập bản thảo đề xuất tạo đơn hàng cho **{cName}** gồm {count} sản phẩm với tổng tiền tạm tính là **{total:N0}đ**.");
                    sb.AppendLine("Vui lòng kiểm tra lại thông tin chi tiết trên thẻ xác nhận và nhấn nút **'Xác nhận tạo đơn'** trên giao diện để hoàn tất tạo đơn vào hệ thống.");
                    continue;
                }

                if (root.TryGetProperty("insufficientStock", out var isStock) && isStock.GetBoolean())
                {
                    string stockWarning = root.TryGetProperty("message", out var mEl) && mEl.ValueKind == JsonValueKind.String ? mEl.GetString()! : "Không đủ tồn kho để lập đơn.";
                    sb.AppendLine($"Không thể lập đề xuất đơn hàng do tồn kho không đủ: {stockWarning}");
                    continue;
                }

                if (root.TryGetProperty("error", out _))
                {
                    string errMsg = root.TryGetProperty("message", out var mEl) ? mEl.GetString() ?? "Lỗi truy vấn dữ liệu." : "Lỗi truy vấn dữ liệu.";
                    sb.AppendLine(errMsg);
                    continue;
                }

                bool ownScope = root.TryGetProperty("scope", out var scopeEl) && scopeEl.GetString() == "own";
                string scopeNote = ownScope ? " (trong các đơn do bạn lập)" : string.Empty;

                if (root.TryGetProperty("needsClarification", out var clarEl) && clarEl.ValueKind == JsonValueKind.True)
                {
                    sb.AppendLine("Có nhiều khách hàng khớp, bạn muốn xem khách nào?");
                    if (root.TryGetProperty("candidates", out var candEl) && candEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var c in candEl.EnumerateArray())
                        {
                            int cid = c.TryGetProperty("customerId", out var ci) && ci.TryGetInt32(out var civ) ? civ : 0;
                            string cName = c.TryGetProperty("fullName", out var cn) ? cn.GetString() ?? "" : "";
                            string cPhone = c.TryGetProperty("phone", out var cp) ? cp.GetString() ?? "" : "";
                            sb.AppendLine($"- [#{cid}] {cName} - {cPhone}");
                        }
                    }
                    continue;
                }

                if (root.TryGetProperty("found", out var foundEl) && foundEl.ValueKind == JsonValueKind.False &&
                    root.TryGetProperty("message", out var nfEl))
                {
                    sb.AppendLine(nfEl.GetString());
                    continue;
                }

                // D13: Định dạng kết quả báo cáo từ get_sales_report
                if (root.TryGetProperty("kpi", out var kpiEl))
                {
                    decimal completedRev = kpiEl.TryGetProperty("completedRevenue", out var cr) && cr.TryGetDecimal(out var crv) ? crv : 0;
                    int completedOrders = kpiEl.TryGetProperty("completedOrders", out var co) && co.TryGetInt32(out var cov) ? cov : 0;
                    int totalOrders = kpiEl.TryGetProperty("totalOrders", out var totO) && totO.TryGetInt32(out var totv) ? totv : 0;
                    decimal totalRev = kpiEl.TryGetProperty("totalRevenue", out var tr) && tr.TryGetDecimal(out var trv) ? trv : 0;
                    sb.AppendLine($"📊 **Báo cáo tổng quan:** Doanh thu thực thu: {completedRev:N0}đ (Tổng tạm tính: {totalRev:N0}đ), Hoàn thành: {completedOrders}/{totalOrders} đơn.");
                    continue;
                }

                if (root.TryGetProperty("topProducts", out var topEl) && topEl.ValueKind == JsonValueKind.Array)
                {
                    sb.AppendLine("🔥 **Danh sách sản phẩm bán chạy nhất:**");
                    foreach (var tp in topEl.EnumerateArray())
                    {
                        string pName = tp.TryGetProperty("name", out var pn) ? pn.GetString() ?? "" : "";
                        int qty = tp.TryGetProperty("totalQty", out var tq) && tq.TryGetInt32(out var tqv) ? tqv : 0;
                        decimal rev = tp.TryGetProperty("totalRevenue", out var tr) && tr.TryGetDecimal(out var trv) ? trv : 0;
                        sb.AppendLine($"- {pName}: đã bán {qty} cái (Doanh thu: {rev:N0}đ)");
                    }
                    continue;
                }

                if (root.TryGetProperty("mySales", out var msEl))
                {
                    decimal rev = msEl.TryGetProperty("completedRevenue", out var mr) && mr.TryGetDecimal(out var mrv) ? mrv : 0;
                    int orders = msEl.TryGetProperty("completedOrders", out var mo) && mo.TryGetInt32(out var mov) ? mov : 0;
                    string sellerName = msEl.TryGetProperty("userName", out var un) ? un.GetString() ?? "" : "";
                    sb.AppendLine($"👤 **Doanh số cá nhân của {sellerName}:** Doanh thu đạt {rev:N0}đ ({orders} đơn hoàn thành).");
                    continue;
                }

                if (root.TryGetProperty("dailyRevenue", out var drEl) && drEl.ValueKind == JsonValueKind.Array)
                {
                    sb.AppendLine("📈 **Doanh thu theo ngày:**");
                    foreach (var dr in drEl.EnumerateArray())
                    {
                        string date = dr.TryGetProperty("reportDate", out var rd) ? rd.GetString() ?? "" : "";
                        decimal rev = dr.TryGetProperty("revenue", out var rv) && rv.TryGetDecimal(out var rvv) ? rvv : 0;
                        int count = dr.TryGetProperty("ordersCount", out var oc) && oc.TryGetInt32(out var ocv) ? ocv : 0;
                        sb.AppendLine($"- Ngày {date}: {rev:N0}đ ({count} đơn)");
                    }
                    continue;
                }

                if (root.TryGetProperty("monthlyRevenue", out var mrEl) && mrEl.ValueKind == JsonValueKind.Array)
                {
                    sb.AppendLine("📅 **Doanh thu theo tháng:**");
                    foreach (var mr in mrEl.EnumerateArray())
                    {
                        string month = mr.TryGetProperty("reportMonth", out var rm) ? rm.GetString() ?? "" : "";
                        decimal rev = mr.TryGetProperty("revenue", out var rv) && rv.TryGetDecimal(out var rvv) ? rvv : 0;
                        int count = mr.TryGetProperty("ordersCount", out var oc) && oc.TryGetInt32(out var ocv) ? ocv : 0;
                        sb.AppendLine($"- Tháng {month}: {rev:N0}đ ({count} đơn)");
                    }
                    continue;
                }

                if (root.TryGetProperty("order", out var orderEl) && orderEl.ValueKind == JsonValueKind.Object)
                {
                    int oid = orderEl.TryGetProperty("orderId", out var oi) && oi.TryGetInt32(out var oiv) ? oiv : 0;
                    string oStatus = orderEl.TryGetProperty("status", out var os) ? os.GetString() ?? "" : "";
                    decimal oTotal = orderEl.TryGetProperty("totalAmount", out var ot) && ot.TryGetDecimal(out var otv) ? otv : 0;
                    sb.AppendLine($"Đơn #{oid} ({oStatus}) - Tổng: {oTotal:N0}đ{scopeNote}:");
                    if (orderEl.TryGetProperty("lines", out var linesEl) && linesEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var l in linesEl.EnumerateArray())
                        {
                            string lName = l.TryGetProperty("productName", out var ln) ? ln.GetString() ?? "" : "";
                            string lSku = l.TryGetProperty("sku", out var ls) ? ls.GetString() ?? "" : "";
                            int lQty = l.TryGetProperty("quantity", out var lq) && lq.TryGetInt32(out var lqv) ? lqv : 0;
                            sb.AppendLine($"- {lName} ({lSku}) x {lQty}");
                        }
                    }
                    continue;
                }

                if (root.TryGetProperty("customer", out var custEl) && custEl.ValueKind == JsonValueKind.Object)
                {
                    string cName = custEl.TryGetProperty("fullName", out var cn) ? cn.GetString() ?? "" : "";
                    int totalOrders = root.TryGetProperty("totalOrders", out var to) && to.TryGetInt32(out var tov) ? tov : 0;
                    decimal spent = root.TryGetProperty("spending", out var spEl) &&
                                    spEl.TryGetProperty("totalSpent", out var ts) && ts.TryGetDecimal(out var tsv) ? tsv : 0;
                    sb.AppendLine($"Khách hàng **{cName}** có {totalOrders} đơn, tổng chi tiêu {spent:N0}đ{scopeNote}.");
                    if (root.TryGetProperty("orders", out var cOrders) && cOrders.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var o in cOrders.EnumerateArray().Take(10))
                        {
                            AppendOrderLine(sb, o);
                        }
                    }
                    continue;
                }

                if (root.TryGetProperty("product", out var prodEl) && prodEl.ValueKind == JsonValueKind.Object)
                {
                    string name = prodEl.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                    decimal price = prodEl.TryGetProperty("price", out var p) && p.TryGetDecimal(out var d) ? d : 0;
                    sb.AppendLine($"Thông tin sản phẩm **{name}** (Giá: {price:N0}đ):");
                    if (prodEl.TryGetProperty("variants", out var vars) && vars.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var v in vars.EnumerateArray())
                        {
                            string sku = v.TryGetProperty("sku", out var s) ? s.GetString() ?? "" : "";
                            string size = v.TryGetProperty("size", out var sz) ? sz.GetString() ?? "" : "";
                            string color = v.TryGetProperty("color", out var cl) ? cl.GetString() ?? "" : "";
                            int qty = v.TryGetProperty("stockQuantity", out var q) && q.TryGetInt32(out var qi) ? qi : 0;
                            sb.AppendLine($"- SKU {sku} | Size {size} | Màu {color} | Tồn: {qty}");
                        }
                    }
                    continue;
                }

                if (root.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
                {
                    int total = root.TryGetProperty("totalMatched", out var tEl) && tEl.TryGetInt32(out var ti)
                        ? ti
                        : itemsEl.GetArrayLength();

                    if (total == 0)
                    {
                        sb.AppendLine("Không tìm thấy dữ liệu phù hợp trong hệ thống.");
                        continue;
                    }

                    sb.AppendLine($"Tìm thấy {total} kết quả từ hệ thống{scopeNote}:");
                    int shown = 0;
                    foreach (var item in itemsEl.EnumerateArray())
                    {
                        if (shown >= 10) break;
                        shown++;
                        if (item.TryGetProperty("orderId", out _))
                        {
                            AppendOrderLine(sb, item);
                        }
                        else if (item.TryGetProperty("sku", out var skuEl))
                        {
                            string pName = item.TryGetProperty("productName", out var pn) ? pn.GetString() ?? "" : "";
                            string sku = skuEl.GetString() ?? "";
                            string size = item.TryGetProperty("size", out var sz) ? sz.GetString() ?? "" : "";
                            string color = item.TryGetProperty("color", out var cl) ? cl.GetString() ?? "" : "";
                            int qty = item.TryGetProperty("stockQuantity", out var q) && q.TryGetInt32(out var qi) ? qi : 0;
                            sb.AppendLine($"- {pName} ({sku}, Size {size}, Màu {color}): tồn {qty}");
                        }
                        else if (item.TryGetProperty("name", out var nameEl))
                        {
                            int id = item.TryGetProperty("productId", out var idEl) && idEl.TryGetInt32(out var pid) ? pid : 0;
                            string pName = nameEl.GetString() ?? "";
                            decimal price = item.TryGetProperty("price", out var pr) && pr.TryGetDecimal(out var pd) ? pd : 0;
                            sb.AppendLine($"- [#{id}] {pName}: {price:N0}đ");
                        }
                    }
                }
            }

            string finalReply = sb.ToString().Trim();
            return TextResult(string.IsNullOrEmpty(finalReply)
                ? "Không có dữ liệu phù hợp được trả về từ hệ thống."
                : finalReply);
        }

        private static void AppendOrderLine(StringBuilder sb, JsonElement order)
        {
            int id = order.TryGetProperty("orderId", out var idEl) && idEl.TryGetInt32(out var idv) ? idv : 0;
            string status = order.TryGetProperty("status", out var st) ? st.GetString() ?? "" : "";
            decimal total = order.TryGetProperty("totalAmount", out var tt) && tt.TryGetDecimal(out var ttv) ? ttv : 0;
            string customer = order.TryGetProperty("customerName", out var cn) && cn.ValueKind == JsonValueKind.String
                ? $" - {cn.GetString()}"
                : string.Empty;
            sb.AppendLine($"- Đơn #{id} ({status}){customer}: {total:N0}đ");
        }

        private static string? ExtractKeyword(string input, params string[] stopPhrases)
        {
            string cleaned = input;
            cleaned = MaxPriceKRegex.Replace(cleaned, " ");
            cleaned = MaxPriceVndRegex.Replace(cleaned, " ");
            foreach (string phrase in stopPhrases)
            {
                cleaned = Regex.Replace(cleaned, Regex.Escape(phrase), " ", RegexOptions.IgnoreCase);
            }
            cleaned = Regex.Replace(cleaned, @"[?!.,:;""'()]", " ");
            cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();
            return cleaned.Length >= 2 ? cleaned : null;
        }
    }
}
