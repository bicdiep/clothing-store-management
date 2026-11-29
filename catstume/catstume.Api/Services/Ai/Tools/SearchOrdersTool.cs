using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Repositories;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// U16 - Tool AI tra cứu đơn hàng (danh sách có lọc, hoặc chi tiết một đơn theo orderId).
    /// Gọi lại IOrderRepository (cùng truy vấn với GET /api/orders). Quyền: AllRoles (khớp ma trận quyền).
    /// Phạm vi theo người đang hỏi: Sales chỉ thấy đơn do mình lập; Admin, Manager, Warehouse thấy tất cả.
    /// </summary>
    public sealed class SearchOrdersTool : IAiTool
    {
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Sales, UserRole.Warehouse };
        private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy" };

        private readonly IOrderRepository _orderRepository;

        public SearchOrdersTool(IOrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

        public string Name => "search_orders";

        public string Description =>
            "Tra cứu danh sách đơn hàng hoặc xem chi tiết một đơn hàng. " +
            "Có thể để trống tất cả tham số để lấy danh sách các đơn hàng mới nhất hoặc đơn hàng cần xuất kho. " +
            "Hỗ trợ lọc theo mã đơn (orderId), từ khóa tên hoặc SĐT khách (keyword), trạng thái (Pending, Confirmed, Shipping, Completed, Cancelled) và khoảng ngày. " +
            "Mọi vai trò (Admin, Manager, Sales, Warehouse) đều có quyền tra cứu đơn hàng để phục vụ quản lý và xuất kho; riêng nhân viên Sales máy chủ tự động giới hạn chỉ thấy đơn do mình lập.";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;
        public bool IsProposalOnly => false;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                orderId = new { type = "integer", description = "Mã đơn hàng cụ thể để xem chi tiết (kèm dòng sản phẩm)." },
                keyword = new { type = "string", description = "Từ khóa: mã đơn, tên khách hoặc số điện thoại khách." },
                status = new
                {
                    type = "string",
                    description = "Lọc trạng thái đơn.",
                    @enum = new[] { "Pending", "Confirmed", "Shipping", "Completed", "Cancelled" }
                },
                fromDate = new { type = "string", description = "Từ ngày (yyyy-MM-dd), tính theo ngày lập đơn." },
                toDate = new { type = "string", description = "Đến ngày (yyyy-MM-dd), tính cả ngày này." },
                limit = new { type = "integer", description = "Số đơn tối đa trả về (mặc định 20, tối đa 50)." }
            }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            // Phạm vi lấy từ JWT (AiUserContext), không nhận từ tham số LLM
            Guid? createdBy = user.OrderScopeUserId;
            string scope = createdBy.HasValue ? "own" : "all";

            int? orderId = AiToolArgumentParser.GetInt(arguments, "orderId");
            if (orderId.HasValue)
            {
                if (orderId.Value <= 0)
                {
                    throw new ArgumentException("Mã đơn hàng (orderId) phải là số nguyên dương.");
                }

                var order = await _orderRepository.GetByIdAsync(orderId.Value, createdBy, ct);
                if (order == null)
                {
                    // Sales hỏi đơn của người khác cũng nhận "không tìm thấy" (giống 404 của GET /api/orders/{id})
                    return AiToolExecutionResult.Ok(
                        new
                        {
                            found = false,
                            scope,
                            orderId = orderId.Value,
                            message = createdBy.HasValue
                                ? $"Không tìm thấy đơn #{orderId.Value} trong các đơn do bạn lập."
                                : $"Không tìm thấy đơn #{orderId.Value}."
                        },
                        $"Không tìm thấy đơn #{orderId.Value}.");
                }

                var detail = new
                {
                    found = true,
                    scope,
                    order = new
                    {
                        order.OrderId,
                        order.OrderDate,
                        order.Status,
                        order.PaymentMethod,
                        order.TotalAmount,
                        order.ItemCount,
                        order.CustomerName,
                        order.CustomerPhone,
                        order.CreatedByName,
                        order.Note,
                        lines = order.Lines.Select(l => new
                        {
                            l.ProductName,
                            l.Sku,
                            l.Size,
                            l.Color,
                            l.Quantity,
                            l.UnitPrice,
                            lineTotal = l.UnitPrice * l.Quantity
                        }).ToList()
                    }
                };

                return AiToolExecutionResult.Ok(
                    detail,
                    $"Tìm thấy đơn #{order.OrderId} ({order.Status}, {order.Lines.Count} dòng sản phẩm).");
            }

            string? status = null;
            string? rawStatus = AiToolArgumentParser.GetString(arguments, "status");
            if (!string.IsNullOrWhiteSpace(rawStatus))
            {
                if (!OrderStatusRules.TryParse(rawStatus, out var parsed))
                {
                    throw new ArgumentException("Trạng thái đơn không hợp lệ (Pending, Confirmed, Shipping, Completed, Cancelled).");
                }
                status = parsed.ToString();
            }

            DateTime? fromDate = ParseDate(arguments, "fromDate");
            DateTime? toDate = ParseDate(arguments, "toDate");
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                throw new ArgumentException("Ngày bắt đầu (fromDate) không được sau ngày kết thúc (toDate).");
            }

            string? keyword = AiToolArgumentParser.GetString(arguments, "keyword");
            if (keyword != null && keyword.Length > 100)
            {
                keyword = keyword.Substring(0, 100);
            }

            int limit = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "limit") ?? 20, 1, 50);

            var orders = await _orderRepository.SearchAsync(keyword, status, fromDate, toDate, createdBy, ct);
            var trimmed = orders.Take(limit).Select(o => new
            {
                o.OrderId,
                o.OrderDate,
                o.Status,
                o.PaymentMethod,
                o.TotalAmount,
                o.ItemCount,
                o.CustomerName,
                o.CustomerPhone,
                o.CreatedByName
            }).ToList();

            var payload = new
            {
                scope,
                totalMatched = orders.Count,
                returnedCount = trimmed.Count,
                truncated = orders.Count > trimmed.Count,
                // Tổng tiền không tính đơn đã hủy (khớp cách tính doanh thu/chi tiêu của hệ thống)
                totalAmountExcludingCancelled = orders
                    .Where(o => !string.Equals(o.Status, nameof(OrderStatus.Cancelled), StringComparison.OrdinalIgnoreCase))
                    .Sum(o => o.TotalAmount),
                items = trimmed
            };

            string scopeText = createdBy.HasValue ? " do bạn lập" : string.Empty;
            return AiToolExecutionResult.Ok(
                payload,
                $"Tìm thấy {orders.Count} đơn hàng{scopeText} (trả về {trimmed.Count}).");
        }

        private static DateTime? ParseDate(JsonElement arguments, string name)
        {
            string? raw = AiToolArgumentParser.GetString(arguments, name);
            if (string.IsNullOrWhiteSpace(raw)) return null;

            if (DateTime.TryParseExact(raw, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact))
            {
                return exact.Date;
            }
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var loose))
            {
                return loose.Date;
            }
            throw new ArgumentException($"Ngày '{raw}' ({name}) không đúng định dạng yyyy-MM-dd.");
        }
    }
}
