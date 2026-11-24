using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Core.DTOs.Ai;
using catstume.Core.DTOs.Orders;
using catstume.Core.Enums;
using Npgsql;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// K15 - AI Tool đề xuất lập đơn hàng có xác nhận (create_order).
    /// IsProposalOnly = true: Tool chỉ tạo bản thảo đề xuất và trả về AiPendingActionDto,
    /// TUYỆT ĐỐI KHÔNG ghi đơn vào database hay trừ tồn kho. Người dùng xác nhận trên UI mới thực thi qua API.
    /// Quyền: Admin, Manager, Sales (Warehouse bị chặn tại Server RBAC Gate).
    /// </summary>
    public sealed class CreateOrderTool : IAiTool
    {
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Sales };
        private readonly IDbConnectionFactory _factory;

        public CreateOrderTool(IDbConnectionFactory factory)
        {
            _factory = factory;
        }

        public string Name => "create_order";

        public string Description =>
            "Đề xuất tạo đơn hàng mới tại quầy cho khách hàng. " +
            "Công cụ chỉ tạo bản thảo đề xuất (isProposalOnly = true) để người dùng xác nhận trên giao diện, " +
            "TUYỆT ĐỐI KHÔNG tự ý lưu đơn vào cơ sở dữ liệu. Chỉ dành cho vai trò Admin, Manager, Sales (Warehouse bị cấm).";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;

        public bool IsProposalOnly => true;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                customerId = new { type = "integer", description = "Mã khách hàng (nếu khách đã có trong hệ thống)." },
                customerKeyword = new { type = "string", description = "Tên hoặc số điện thoại khách để tra cứu nếu chưa biết customerId." },
                paymentMethod = new
                {
                    type = "string",
                    description = "Phương thức thanh toán: Cash (Tiền mặt, mặc định), Transfer (Chuyển khoản) hoặc Card (Thẻ).",
                    @enum = new[] { "Cash", "Transfer", "Card" }
                },
                note = new { type = "string", description = "Ghi chú đơn hàng (tối đa 500 ký tự)." },
                items = new
                {
                    type = "array",
                    description = "Danh sách các mặt hàng cần lập đơn (bắt buộc ít nhất 1 mặt hàng).",
                    items = new
                    {
                        type = "object",
                        properties = new
                        {
                            variantId = new { type = "integer", description = "Mã biến thể sản phẩm (variant_id)." },
                            sku = new { type = "string", description = "Mã SKU của biến thể (nếu có)." },
                            productName = new { type = "string", description = "Tên sản phẩm để tra cứu nếu chưa có variantId." },
                            size = new { type = "string", description = "Kích cỡ sản phẩm (S, M, L, XL, 29, 30...)." },
                            color = new { type = "string", description = "Màu sắc sản phẩm." },
                            quantity = new { type = "integer", minimum = 1, description = "Số lượng mua (bắt buộc, tối thiểu 1)." }
                        },
                        required = new[] { "quantity" }
                    }
                }
            },
            required = new[] { "items" }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            // 1. Phân tích danh sách mặt hàng
            if (!arguments.TryGetProperty("items", out var itemsElement) || itemsElement.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("Danh sách mặt hàng 'items' là bắt buộc và phải là một mảng.");
            }

            var rawItems = new List<RawOrderItem>();
            foreach (var itemEl in itemsElement.EnumerateArray())
            {
                int quantity = AiToolArgumentParser.GetInt(itemEl, "quantity") ?? 1;
                if (quantity <= 0)
                {
                    throw new ArgumentException("Số lượng sản phẩm mua phải lớn hơn 0.");
                }

                rawItems.Add(new RawOrderItem
                {
                    VariantId = AiToolArgumentParser.GetInt(itemEl, "variantId"),
                    Sku = AiToolArgumentParser.GetString(itemEl, "sku"),
                    ProductName = AiToolArgumentParser.GetString(itemEl, "productName"),
                    Size = AiToolArgumentParser.GetString(itemEl, "size"),
                    Color = AiToolArgumentParser.GetString(itemEl, "color"),
                    Quantity = quantity
                });
            }

            if (rawItems.Count == 0)
            {
                throw new ArgumentException("Đơn hàng phải có ít nhất một sản phẩm.");
            }

            // Ghi chú và phương thức thanh toán
            string note = (AiToolArgumentParser.GetString(arguments, "note") ?? string.Empty).Trim();
            if (note.Length > 500)
            {
                throw new ArgumentException("Ghi chú đơn hàng tối đa 500 ký tự.");
            }
            string paymentMethod = NormalizePaymentMethod(AiToolArgumentParser.GetString(arguments, "paymentMethod"));

            await using var conn = await _factory.OpenConnectionAsync();

            // 2. Tra cứu & kiểm tra khách hàng (nếu có)
            int? customerId = AiToolArgumentParser.GetInt(arguments, "customerId");
            string? customerKeyword = AiToolArgumentParser.GetString(arguments, "customerKeyword");
            CustomerLookupResult? customer = null;

            if (customerId.HasValue)
            {
                customer = await FindCustomerByIdAsync(conn, customerId.Value, ct);
                if (customer == null)
                {
                    return AiToolExecutionResult.Ok(
                        new { success = false, error = "CUSTOMER_NOT_FOUND", message = $"Không tìm thấy khách hàng với mã #{customerId.Value}." },
                        $"Không tìm thấy khách hàng #{customerId.Value}.");
                }
                if (!customer.IsActive)
                {
                    return AiToolExecutionResult.Ok(
                        new { success = false, error = "CUSTOMER_INACTIVE", message = $"Khách hàng '{customer.FullName}' (#{customer.CustomerId}) đã ngưng hoạt động, không thể lập đơn." },
                        $"Khách hàng #{customer.CustomerId} đã ngưng hoạt động.");
                }
            }
            else if (!string.IsNullOrWhiteSpace(customerKeyword))
            {
                var matches = await SearchCustomersAsync(conn, customerKeyword, ct);
                if (matches.Count > 1)
                {
                    // Nhiều khách khớp -> yêu cầu người dùng làm rõ (không tự đoán khách)
                    return AiToolExecutionResult.Ok(
                        new
                        {
                            needsClarification = true,
                            message = $"Tìm thấy {matches.Count} khách hàng phù hợp với từ khóa '{customerKeyword}'. Vui lòng xác định rõ mã khách hàng.",
                            candidates = matches.Select(c => new { c.CustomerId, c.FullName, c.PhoneNumber })
                        },
                        $"Có {matches.Count} khách hàng khớp '{customerKeyword}', cần làm rõ.");
                }

                if (matches.Count == 1)
                {
                    customer = matches[0];
                }
            }

            // 3. Tra cứu biến thể, lấy giá gốc từ DB và kiểm tra tồn kho
            var resolvedLines = new List<ResolvedOrderLine>();

            foreach (var raw in rawItems)
            {
                var variant = await ResolveVariantAsync(conn, raw, ct);
                if (variant == null)
                {
                    string identifier = raw.VariantId.HasValue ? $"mã #{raw.VariantId.Value}" :
                                        !string.IsNullOrWhiteSpace(raw.Sku) ? $"SKU '{raw.Sku}'" :
                                        $"sản phẩm '{raw.ProductName}'";
                    return AiToolExecutionResult.Ok(
                        new { success = false, error = "VARIANT_NOT_FOUND", message = $"Không tìm thấy biến thể sản phẩm cho {identifier} trong hệ thống." },
                        $"Không tìm thấy sản phẩm cho {identifier}.");
                }

                if (!string.Equals(variant.Status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    return AiToolExecutionResult.Ok(
                        new { success = false, error = "PRODUCT_INACTIVE", message = $"Sản phẩm '{variant.ProductName}' đã ngưng kinh doanh, không thể tạo đơn." },
                        $"Sản phẩm '{variant.ProductName}' đã ngưng bán.");
                }

                // Kiểm tra tồn kho phía Server: AI không tạo đề xuất nếu kho không đủ
                if (variant.StockQuantity < raw.Quantity)
                {
                    return AiToolExecutionResult.Ok(
                        new
                        {
                            success = false,
                            insufficientStock = true,
                            error = "INSUFFICIENT_STOCK",
                            variantId = variant.VariantId,
                            productName = variant.ProductName,
                            sku = variant.Sku,
                            requestedQuantity = raw.Quantity,
                            availableStock = variant.StockQuantity,
                            message = $"Mặt hàng '{variant.ProductName}' (SKU: {variant.Sku}, Size: {variant.Size}, Màu: {variant.Color}) tồn kho không đủ (chỉ còn tồn {variant.StockQuantity} cái, yêu cầu {raw.Quantity} cái). Vui lòng điều chỉnh số lượng."
                        },
                        $"Hàng '{variant.ProductName}' ({variant.Sku}) tồn kho không đủ (còn {variant.StockQuantity}, yêu cầu {raw.Quantity}).");
                }

                resolvedLines.Add(new ResolvedOrderLine
                {
                    VariantId = variant.VariantId,
                    ProductName = variant.ProductName,
                    Sku = variant.Sku,
                    Size = variant.Size,
                    Color = variant.Color,
                    Quantity = raw.Quantity,
                    UnitPrice = variant.Price,
                    Subtotal = variant.Price * raw.Quantity
                });
            }

            // Gộp các dòng trùng biến thể
            var mergedLines = resolvedLines
                .GroupBy(l => l.VariantId)
                .Select(g =>
                {
                    var first = g.First();
                    int totalQty = g.Sum(x => x.Quantity);
                    return new ResolvedOrderLine
                    {
                        VariantId = first.VariantId,
                        ProductName = first.ProductName,
                        Sku = first.Sku,
                        Size = first.Size,
                        Color = first.Color,
                        Quantity = totalQty,
                        UnitPrice = first.UnitPrice,
                        Subtotal = first.UnitPrice * totalQty
                    };
                })
                .ToList();

            decimal totalAmount = mergedLines.Sum(l => l.Subtotal);

            // 4. Tạo đối tượng đề xuất hành động (AiPendingActionDto)
            string customerLabel = customer != null
                ? $"{customer.FullName} ({customer.PhoneNumber ?? $"#{customer.CustomerId}"})"
                : "Khách vãng lai tại quầy";

            string paymentMethodLabel = paymentMethod switch
            {
                "Transfer" => "Chuyển khoản",
                "Card" => "Thẻ",
                _ => "Tiền mặt"
            };

            string itemsSummary = string.Join(", ", mergedLines.Select(l => $"{l.Quantity}x {l.ProductName} ({l.Size}/{l.Color})"));

            var pendingAction = new AiPendingActionDto
            {
                ActionType = "create_order",
                Title = "Xác nhận tạo đơn hàng mới",
                Summary = $"Tạo đơn cho {customerLabel}: {itemsSummary}. Tổng tiền tạm tính: {totalAmount:N0}đ ({paymentMethodLabel}).",
                Payload = JsonSerializer.SerializeToElement(new
                {
                    customerId = customer?.CustomerId,
                    customerName = customer?.FullName,
                    customerPhone = customer?.PhoneNumber,
                    paymentMethod,
                    note,
                    totalAmount,
                    lines = mergedLines,
                    createOrderRequest = new CreateOrderRequest
                    {
                        CustomerId = customer?.CustomerId,
                        PaymentMethod = paymentMethod,
                        Note = note,
                        Lines = mergedLines.Select(l => new CreateOrderLineRequest
                        {
                            VariantId = l.VariantId,
                            Quantity = l.Quantity
                        }).ToList()
                    }
                }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
            };

            var proposalData = new
            {
                isProposal = true,
                requiresConfirmation = true,
                customerId = customer?.CustomerId,
                customerName = customer?.FullName,
                customerPhone = customer?.PhoneNumber,
                paymentMethod,
                note,
                totalAmount,
                totalItems = mergedLines.Sum(l => l.Quantity),
                lines = mergedLines,
                message = "Đã lập bản thảo đề xuất tạo đơn hàng. Vui lòng kiểm tra lại thông tin và bấm 'Xác nhận tạo đơn' trên giao diện để hoàn tất lưu vào cơ sở dữ liệu."
            };

            string resultSummary = $"Đã tạo bản thảo đề xuất đơn hàng ({mergedLines.Count} mặt hàng, tổng {totalAmount:N0}đ). Chờ người dùng xác nhận.";

            return AiToolExecutionResult.Ok(proposalData, resultSummary, pendingAction);
        }

        private static string NormalizePaymentMethod(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Cash";
            string trimmed = raw.Trim();
            if (trimmed.Equals("Transfer", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Chuyển khoản", StringComparison.OrdinalIgnoreCase))
                return "Transfer";
            if (trimmed.Equals("Card", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("Thẻ", StringComparison.OrdinalIgnoreCase))
                return "Card";
            return "Cash";
        }

        private static async Task<CustomerLookupResult?> FindCustomerByIdAsync(NpgsqlConnection conn, int id, CancellationToken ct)
        {
            await using var cmd = new NpgsqlCommand(
                "SELECT customer_id, full_name, phone_number, is_active FROM customers WHERE customer_id = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct)) return null;

            return new CustomerLookupResult
            {
                CustomerId = reader.GetInt32(0),
                FullName = reader.GetString(1),
                PhoneNumber = reader.IsDBNull(2) ? null : reader.GetString(2),
                IsActive = reader.GetBoolean(3)
            };
        }

        private static async Task<List<CustomerLookupResult>> SearchCustomersAsync(NpgsqlConnection conn, string keyword, CancellationToken ct)
        {
            var list = new List<CustomerLookupResult>();
            await using var cmd = new NpgsqlCommand(
                @"SELECT customer_id, full_name, phone_number, is_active 
                  FROM customers 
                  WHERE is_active = true AND (full_name ILIKE @kw OR phone_number ILIKE @kw) 
                  ORDER BY customer_id LIMIT 5", conn);
            cmd.Parameters.AddWithValue("kw", $"%{keyword.Trim()}%");
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                list.Add(new CustomerLookupResult
                {
                    CustomerId = reader.GetInt32(0),
                    FullName = reader.GetString(1),
                    PhoneNumber = reader.IsDBNull(2) ? null : reader.GetString(2),
                    IsActive = reader.GetBoolean(3)
                });
            }
            return list;
        }

        private static async Task<VariantLookupResult?> ResolveVariantAsync(NpgsqlConnection conn, RawOrderItem item, CancellationToken ct)
        {
            // Ưu tiên 1: tra cứu theo variantId
            if (item.VariantId.HasValue && item.VariantId.Value > 0)
            {
                await using var cmd = new NpgsqlCommand(
                    @"SELECT pv.variant_id, p.name, pv.sku, pv.size, pv.color, p.price, pv.stock_qty, p.status
                      FROM product_variants pv
                      JOIN products p ON p.product_id = pv.product_id
                      WHERE pv.variant_id = @id", conn);
                cmd.Parameters.AddWithValue("id", item.VariantId.Value);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    return ReadVariant(reader);
                }
            }

            // Ưu tiên 2: tra cứu theo SKU
            if (!string.IsNullOrWhiteSpace(item.Sku))
            {
                await using var cmd = new NpgsqlCommand(
                    @"SELECT pv.variant_id, p.name, pv.sku, pv.size, pv.color, p.price, pv.stock_qty, p.status
                      FROM product_variants pv
                      JOIN products p ON p.product_id = pv.product_id
                      WHERE pv.sku ILIKE @sku LIMIT 1", conn);
                cmd.Parameters.AddWithValue("sku", item.Sku.Trim());
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    return ReadVariant(reader);
                }
            }

            // Ưu tiên 3: tra cứu theo tên sản phẩm (+ size / màu nếu có)
            if (!string.IsNullOrWhiteSpace(item.ProductName))
            {
                string sql = @"
                    SELECT pv.variant_id, p.name, pv.sku, pv.size, pv.color, p.price, pv.stock_qty, p.status
                    FROM product_variants pv
                    JOIN products p ON p.product_id = pv.product_id
                    WHERE p.name ILIKE @pname";

                if (!string.IsNullOrWhiteSpace(item.Size)) sql += " AND pv.size ILIKE @size";
                if (!string.IsNullOrWhiteSpace(item.Color)) sql += " AND pv.color ILIKE @color";
                sql += " ORDER BY pv.variant_id LIMIT 1";

                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("pname", $"%{item.ProductName.Trim()}%");
                if (!string.IsNullOrWhiteSpace(item.Size)) cmd.Parameters.AddWithValue("size", item.Size.Trim());
                if (!string.IsNullOrWhiteSpace(item.Color)) cmd.Parameters.AddWithValue("color", item.Color.Trim());

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (await reader.ReadAsync(ct))
                {
                    return ReadVariant(reader);
                }
            }

            return null;
        }

        private static VariantLookupResult ReadVariant(DbDataReader reader) =>
            new()
            {
                VariantId = reader.GetInt32(0),
                ProductName = reader.GetString(1),
                Sku = reader.GetString(2),
                Size = reader.GetString(3),
                Color = reader.GetString(4),
                Price = reader.GetDecimal(5),
                StockQuantity = reader.GetInt32(6),
                Status = reader.GetString(7)
            };

        private sealed class RawOrderItem
        {
            public int? VariantId { get; set; }
            public string? Sku { get; set; }
            public string? ProductName { get; set; }
            public string? Size { get; set; }
            public string? Color { get; set; }
            public int Quantity { get; set; }
        }

        private sealed class CustomerLookupResult
        {
            public int CustomerId { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string? PhoneNumber { get; set; }
            public bool IsActive { get; set; }
        }

        private sealed class VariantLookupResult
        {
            public int VariantId { get; set; }
            public string ProductName { get; set; } = string.Empty;
            public string Sku { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public decimal Price { get; set; }
            public int StockQuantity { get; set; }
            public string Status { get; set; } = string.Empty;
        }

        private sealed class ResolvedOrderLine
        {
            public int VariantId { get; set; }
            public string ProductName { get; set; } = string.Empty;
            public string Sku { get; set; } = string.Empty;
            public string Size { get; set; } = string.Empty;
            public string Color { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal Subtotal { get; set; }
        }
    }
}
