using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Api.Services;
using catstume.Core.DTOs.Orders;
using catstume.Core.Enums;
using Npgsql;
using NpgsqlTypes;

namespace catstume.Api.Repositories
{
    public class OrderRepository : IOrderRepository
    {
        public const int MaxNoteLength = 300;

        private readonly IDbConnectionFactory _factory;
        private readonly IInventoryTransactionService _inventory;

        public OrderRepository(IDbConnectionFactory factory, IInventoryTransactionService inventory)
        {
            _factory = factory;
            _inventory = inventory;
        }

        // ---------------------------------------------------------------- Đọc

        public async Task<List<OrderSummaryDto>> SearchAsync(string? keyword, string? status, DateTime? fromDate, DateTime? toDate, Guid? createdBy, CancellationToken ct = default)
        {
            string cleanKeyword = (keyword ?? string.Empty).Trim();
            string orderIdSearch = cleanKeyword.TrimStart('#');
            static string Escape(string s) => s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(@"
                SELECT o.order_id, o.order_date, c.full_name, c.phone, o.status,
                       o.payment_method, o.total_amount,
                       COALESCE(SUM(oi.quantity), 0)::INT AS item_count,
                       o.note, o.created_by, u.full_name, u.username
                FROM orders o
                LEFT JOIN customers c ON c.customer_id = o.customer_id
                LEFT JOIN users u ON u.id = o.created_by
                LEFT JOIN order_items oi ON oi.order_id = o.order_id
                WHERE (@status = '' OR o.status = @status)
                  AND (CAST(@fromDate AS TIMESTAMP) IS NULL OR o.order_date >= CAST(@fromDate AS TIMESTAMP))
                  AND (CAST(@exclusiveToDate AS TIMESTAMP) IS NULL OR o.order_date < CAST(@exclusiveToDate AS TIMESTAMP))
                  AND (CAST(@createdBy AS UUID) IS NULL OR o.created_by = CAST(@createdBy AS UUID))
                  AND (@keyword = '' OR CAST(o.order_id AS TEXT) ILIKE @orderIdPattern
                       OR COALESCE(c.full_name, '') ILIKE @pattern
                       OR COALESCE(c.phone, '') ILIKE @pattern)
                GROUP BY o.order_id, c.full_name, c.phone, u.full_name, u.username
                ORDER BY o.order_date DESC, o.order_id DESC
                LIMIT 300", conn);
            cmd.Parameters.AddWithValue("status", status ?? string.Empty);
            cmd.Parameters.AddWithValue("keyword", cleanKeyword);
            cmd.Parameters.AddWithValue("pattern", "%" + Escape(cleanKeyword) + "%");
            cmd.Parameters.AddWithValue("orderIdPattern", "%" + Escape(orderIdSearch) + "%");
            cmd.Parameters.Add("fromDate", NpgsqlDbType.Timestamp).Value = (object?)fromDate?.Date ?? DBNull.Value;
            cmd.Parameters.Add("exclusiveToDate", NpgsqlDbType.Timestamp).Value = (object?)toDate?.Date.AddDays(1) ?? DBNull.Value;
            cmd.Parameters.Add("createdBy", NpgsqlDbType.Uuid).Value = (object?)createdBy ?? DBNull.Value;

            var list = new List<OrderSummaryDto>();
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) list.Add(MapSummary(r));
            return list;
        }

        public async Task<OrderDetailDto?> GetByIdAsync(int orderId, Guid? createdBy, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();

            OrderDetailDto? order = null;
            await using (var cmd = new NpgsqlCommand(@"
                SELECT o.order_id, o.order_date, c.full_name, c.phone, o.status,
                       o.payment_method, o.total_amount,
                       COALESCE((SELECT SUM(i.quantity) FROM order_items i WHERE i.order_id = o.order_id), 0)::INT,
                       o.note, o.created_by, u.full_name, u.username
                FROM orders o
                LEFT JOIN customers c ON c.customer_id = o.customer_id
                LEFT JOIN users u ON u.id = o.created_by
                WHERE o.order_id = @id
                  AND (CAST(@createdBy AS UUID) IS NULL OR o.created_by = CAST(@createdBy AS UUID))", conn))
            {
                cmd.Parameters.AddWithValue("id", orderId);
                cmd.Parameters.Add("createdBy", NpgsqlDbType.Uuid).Value = (object?)createdBy ?? DBNull.Value;
                await using var r = await cmd.ExecuteReaderAsync(ct);
                if (await r.ReadAsync(ct))
                {
                    var s = MapSummary(r);
                    order = new OrderDetailDto
                    {
                        OrderId = s.OrderId, OrderDate = s.OrderDate, CustomerName = s.CustomerName,
                        CustomerPhone = s.CustomerPhone, Status = s.Status, PaymentMethod = s.PaymentMethod,
                        TotalAmount = s.TotalAmount, ItemCount = s.ItemCount, Note = s.Note, CreatedBy = s.CreatedBy,
                        CreatedByName = s.CreatedByName, CreatedByUsername = s.CreatedByUsername
                    };
                }
            }
            if (order == null) return null;

            await using var linesCmd = new NpgsqlCommand(@"
                SELECT p.name, pv.sku, pv.size, pv.color, oi.quantity, oi.unit_price
                FROM order_items oi
                JOIN product_variants pv ON pv.variant_id = oi.variant_id
                JOIN products p ON p.product_id = pv.product_id
                WHERE oi.order_id = @id
                ORDER BY oi.order_item_id", conn);
            linesCmd.Parameters.AddWithValue("id", orderId);
            await using var lr = await linesCmd.ExecuteReaderAsync(ct);
            while (await lr.ReadAsync(ct))
            {
                order.Lines.Add(new OrderLineDto
                {
                    ProductName = lr.GetString(0), Sku = lr.GetString(1), Size = lr.GetString(2),
                    Color = lr.GetString(3), Quantity = lr.GetInt32(4), UnitPrice = lr.GetDecimal(5)
                });
            }
            return order;
        }

        private static OrderSummaryDto MapSummary(NpgsqlDataReader r) => new OrderSummaryDto
        {
            OrderId = r.GetInt32(0),
            OrderDate = r.GetDateTime(1),
            CustomerName = r.IsDBNull(2) ? null : r.GetString(2),
            CustomerPhone = r.IsDBNull(3) ? null : r.GetString(3),
            Status = r.GetString(4),
            PaymentMethod = r.GetString(5),
            TotalAmount = r.GetDecimal(6),
            ItemCount = r.GetInt32(7),
            Note = r.IsDBNull(8) ? null : r.GetString(8),
            CreatedBy = r.IsDBNull(9) ? null : r.GetGuid(9),
            CreatedByName = r.IsDBNull(10) ? null : r.GetString(10),
            CreatedByUsername = r.IsDBNull(11) ? null : r.GetString(11)
        };

        // ---------------------------------------------------------------- Tạo đơn

        public async Task<CreateOrderResponse> CreateAsync(CreateOrderRequest request, Guid createdBy, CancellationToken ct = default)
        {
            // 1. Kiểm tra dữ liệu client gửi lên (không tin client)
            if (request.Lines == null || request.Lines.Count == 0)
                throw new InvalidOperationException("Đơn hàng chưa có sản phẩm nào.");
            if (request.Lines.Any(l => l.VariantId <= 0))
                throw new InvalidOperationException("Mã biến thể sản phẩm không hợp lệ.");
            if (request.Lines.Any(l => l.Quantity <= 0))
                throw new InvalidOperationException("Số lượng sản phẩm phải lớn hơn 0.");

            string note = (request.Note ?? string.Empty).Trim();
            if (note.Length > MaxNoteLength)
                throw new InvalidOperationException($"Ghi chú tối đa {MaxNoteLength} ký tự.");

            string paymentMethod = NormalizePaymentMethod(request.PaymentMethod);

            // Gộp các dòng trùng biến thể (order_items có UNIQUE(order_id, variant_id)); sắp theo id để khóa dòng cùng thứ tự, tránh deadlock
            var lines = request.Lines
                .GroupBy(l => l.VariantId)
                .Select(g => (VariantId: g.Key, Quantity: checked(g.Sum(x => x.Quantity))))
                .OrderBy(l => l.VariantId)
                .ToList();

            await using var conn = await _factory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync(ct);

            // 2. Khách hàng (nếu có) phải tồn tại và đang hoạt động
            if (request.CustomerId.HasValue)
            {
                await using var cc = new NpgsqlCommand("SELECT is_active FROM customers WHERE customer_id = @id", conn, tx);
                cc.Parameters.AddWithValue("id", request.CustomerId.Value);
                object? active = await cc.ExecuteScalarAsync(ct);
                if (active == null) throw new InvalidOperationException($"Không tìm thấy khách hàng mã {request.CustomerId.Value}.");
                if (!(bool)active) throw new InvalidOperationException("Khách hàng này đã ngưng hoạt động, không thể lập đơn.");
            }

            // 3. Lấy GIÁ từ database (không dùng giá client) và tự tính tổng tiền
            var priced = new List<(int VariantId, int Quantity, decimal UnitPrice)>();
            foreach (var (variantId, quantity) in lines)
            {
                await using var pc = new NpgsqlCommand(@"
                    SELECT p.price, p.status
                    FROM product_variants pv
                    JOIN products p ON p.product_id = pv.product_id
                    WHERE pv.variant_id = @id", conn, tx);
                pc.Parameters.AddWithValue("id", variantId);
                await using var pr = await pc.ExecuteReaderAsync(ct);
                if (!await pr.ReadAsync(ct))
                    throw new InvalidOperationException($"Không tìm thấy biến thể sản phẩm mã {variantId}.");
                decimal price = pr.GetDecimal(0);
                string status = pr.GetString(1);
                if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Sản phẩm đã ngưng bán, không thể tạo đơn hàng.");
                priced.Add((variantId, quantity, price));
            }
            decimal total = priced.Sum(l => l.UnitPrice * l.Quantity);

            // 4. Lưu đơn, người tạo lấy từ JWT
            int orderId;
            await using (var oc = new NpgsqlCommand(@"
                INSERT INTO orders (customer_id, status, payment_method, total_amount, note, created_by)
                VALUES (@customerId, 'Pending', @paymentMethod, @total, @note, @createdBy)
                RETURNING order_id", conn, tx))
            {
                oc.Parameters.Add("customerId", NpgsqlDbType.Integer).Value = (object?)request.CustomerId ?? DBNull.Value;
                oc.Parameters.AddWithValue("paymentMethod", paymentMethod);
                oc.Parameters.AddWithValue("total", total);
                oc.Parameters.Add("note", NpgsqlDbType.Varchar).Value = note.Length == 0 ? DBNull.Value : note;
                oc.Parameters.Add("createdBy", NpgsqlDbType.Uuid).Value = createdBy;
                orderId = Convert.ToInt32(await oc.ExecuteScalarAsync(ct));
            }

            // 5. Lưu từng dòng và trừ tồn kho (UPDATE ... WHERE stock_qty >= quantity: không bán quá tồn, chống race condition)
            foreach (var line in priced)
            {
                await using (var ic = new NpgsqlCommand(@"
                    INSERT INTO order_items (order_id, variant_id, quantity, unit_price)
                    VALUES (@orderId, @variantId, @quantity, @unitPrice)", conn, tx))
                {
                    ic.Parameters.AddWithValue("orderId", orderId);
                    ic.Parameters.AddWithValue("variantId", line.VariantId);
                    ic.Parameters.AddWithValue("quantity", line.Quantity);
                    ic.Parameters.AddWithValue("unitPrice", line.UnitPrice);
                    await ic.ExecuteNonQueryAsync(ct);
                }
                await _inventory.DeductStockAsync(conn, tx, line.VariantId, line.Quantity, orderId);
            }

            await tx.CommitAsync(ct);   // lỗi ở bất kỳ bước nào ở trên -> ném ngoại lệ, tx bị hủy (rollback) khi Dispose
            return new CreateOrderResponse { OrderId = orderId, TotalAmount = total, Status = nameof(OrderStatus.Pending) };
        }

        private static string NormalizePaymentMethod(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Cash";
            return value.Trim().ToLowerInvariant() switch
            {
                "cash" => "Cash",
                "transfer" => "Transfer",
                "card" => "Card",
                _ => throw new InvalidOperationException("Phương thức thanh toán không hợp lệ (Cash, Transfer hoặc Card).")
            };
        }

        // ---------------------------------------------------------------- Đổi trạng thái / hủy

        public async Task<bool> UpdateStatusAsync(int orderId, OrderStatus target, Guid? createdBy, CancellationToken ct = default)
        {
            if (target == OrderStatus.Cancelled)
                throw new InvalidOperationException("Hủy đơn phải dùng POST /api/orders/{id}/cancel.");

            await using var conn = await _factory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync(ct);

            OrderStatus current;
            await using (var cmd = new NpgsqlCommand(@"
                SELECT status FROM orders
                WHERE order_id = @id
                  AND (CAST(@createdBy AS UUID) IS NULL OR created_by = CAST(@createdBy AS UUID))
                FOR UPDATE", conn, tx))
            {
                cmd.Parameters.AddWithValue("id", orderId);
                cmd.Parameters.Add("createdBy", NpgsqlDbType.Uuid).Value = (object?)createdBy ?? DBNull.Value;
                object? result = await cmd.ExecuteScalarAsync(ct);
                if (result == null) return false;
                if (!OrderStatusRules.TryParse(result.ToString(), out current))
                    throw new InvalidOperationException("Trạng thái hiện tại của đơn không hợp lệ.");
            }

            if (!OrderStatusRules.CanTransition(current, target))
                throw new InvalidOperationException($"Không thể chuyển đơn từ trạng thái {current} sang {target}.");

            await using (var up = new NpgsqlCommand("UPDATE orders SET status = @status WHERE order_id = @id", conn, tx))
            {
                up.Parameters.AddWithValue("status", target.ToString());
                up.Parameters.AddWithValue("id", orderId);
                await up.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            return true;
        }

        public async Task<bool> CancelAsync(int orderId, string? reason, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync(ct);

            // Khóa dòng đơn (FOR UPDATE): hai người cùng hủy một đơn thì người sau phải chờ, không hoàn kho hai lần
            OrderStatus current;
            string? existingNote;
            await using (var cmd = new NpgsqlCommand("SELECT status, note FROM orders WHERE order_id = @id FOR UPDATE", conn, tx))
            {
                cmd.Parameters.AddWithValue("id", orderId);
                await using var r = await cmd.ExecuteReaderAsync(ct);
                if (!await r.ReadAsync(ct)) return false;
                if (!OrderStatusRules.TryParse(r.GetString(0), out current))
                    throw new InvalidOperationException("Trạng thái hiện tại của đơn không hợp lệ.");
                existingNote = r.IsDBNull(1) ? null : r.GetString(1);
            }

            if (current == OrderStatus.Completed) throw new InvalidOperationException("Đơn hàng đã hoàn tất, không thể hủy.");
            if (current == OrderStatus.Cancelled) throw new InvalidOperationException("Đơn hàng này đã bị hủy trước đó.");

            var items = new List<(int VariantId, int Quantity)>();
            await using (var ic = new NpgsqlCommand("SELECT variant_id, quantity FROM order_items WHERE order_id = @id ORDER BY variant_id", conn, tx))
            {
                ic.Parameters.AddWithValue("id", orderId);
                await using var ir = await ic.ExecuteReaderAsync(ct);
                while (await ir.ReadAsync(ct)) items.Add((ir.GetInt32(0), ir.GetInt32(1)));
            }

            foreach (var item in items)
                await _inventory.RestoreStockAsync(conn, tx, item.VariantId, item.Quantity, orderId);

            string? note = existingNote;
            if (!string.IsNullOrWhiteSpace(reason))
            {
                string tag = $"[Lý do hủy: {reason.Trim()}]";
                note = string.IsNullOrEmpty(existingNote) ? tag : $"{existingNote} | {tag}";
                if (note.Length > MaxNoteLength) note = note[..MaxNoteLength];   // cột note giới hạn 300 ký tự
            }

            await using (var up = new NpgsqlCommand("UPDATE orders SET status = 'Cancelled', note = @note WHERE order_id = @id", conn, tx))
            {
                up.Parameters.Add("note", NpgsqlDbType.Varchar).Value = (object?)note ?? DBNull.Value;
                up.Parameters.AddWithValue("id", orderId);
                await up.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            return true;
        }
    }
}
