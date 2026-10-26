using System;
using System.Linq;
using Npgsql;
using catstume.Core;
using catstume.Orders.Models;
using catstume.Products;

namespace catstume.Orders.Services
{
    /// <summary>
    /// Bản thực thi lưu đơn hàng thật vào Database Supabase (Task T5).
    /// Thực hiện Transaction: tính lại tiền, insert orders, insert order_items,
    /// và gọi DeductStock của Kiên để trừ kho và ghi stock_movements.
    /// </summary>
    public class SqlOrderService : IOrderService
    {
        private readonly ProductService _productService = new ProductService();
        private readonly OrderRepository _orderRepository = new OrderRepository();

        public System.Collections.Generic.List<OrderSummary> SearchOrders(string keyword, string status, DateTime? fromDate = null, DateTime? toDate = null) =>
            _orderRepository.Search(keyword, status, fromDate, toDate);

        public System.Collections.Generic.List<OrderDetailLine> GetOrderDetails(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
            return _orderRepository.GetDetails(orderId);
        }

        public int CreateOrder(OrderDraft draft)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));

            // 1. Kiểm tra nghiệp vụ: đơn rỗng, số lượng <= 0, vượt tồn kho
            string? error = draft.Validate();
            if (error != null) throw new InvalidOperationException(error);

            // 2. Tính lại tổng tiền từ chi tiết đơn (Quy định thiết kế: không tin số nhập tay)
            decimal calculatedTotal = draft.Lines.Sum(l => l.UnitPrice * l.Quantity);

            // 3. Mở kết nối và bắt đầu Database Transaction
            using var conn = Database.CreateConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                // Ánh xạ phương thức thanh toán sang enum trong bảng orders
                string paymentMethod = draft.PaymentMethod switch
                {
                    "Chuyển khoản" => "Transfer",
                    "Thẻ" => "Card",
                    _ => "Cash"
                };

                // 4. Lưu bảng orders: đơn mới tạo khởi đầu ở trạng thái 'Pending' (Chờ xác nhận)
                // giúp Admin theo dõi trạng thái, xác nhận, giao hàng và hoàn tất/hủy theo đúng yêu cầu đồ án.
                int orderId;
                using (var cmd = new NpgsqlCommand(@"
                    INSERT INTO orders (customer_id, status, payment_method, total_amount, note)
                    VALUES (@customerId, 'Pending', @paymentMethod, @totalAmount, @note)
                    RETURNING order_id", conn, trans))
                {
                    cmd.Parameters.AddWithValue("customerId", (object?)draft.CustomerId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("paymentMethod", paymentMethod);
                    cmd.Parameters.AddWithValue("totalAmount", calculatedTotal);
                    cmd.Parameters.AddWithValue("note", (object?)draft.Note ?? DBNull.Value);

                    orderId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // 5. Lưu chi tiết đơn hàng (order_items) và trừ tồn kho (DeductStock của Kiên)
                foreach (var line in draft.Lines)
                {
                    using (var cmdItem = new NpgsqlCommand(@"
                        INSERT INTO order_items (order_id, variant_id, quantity, unit_price)
                        VALUES (@orderId, @variantId, @quantity, @unitPrice)", conn, trans))
                    {
                        cmdItem.Parameters.AddWithValue("orderId", orderId);
                        cmdItem.Parameters.AddWithValue("variantId", line.VariantId);
                        cmdItem.Parameters.AddWithValue("quantity", line.Quantity);
                        cmdItem.Parameters.AddWithValue("unitPrice", line.UnitPrice);
                        cmdItem.ExecuteNonQuery();
                    }

                    // Gọi hàm K2 của Kiên: trừ tồn kho trong product_variants và ghi stock_movements
                    _productService.DeductStock(conn, trans, line.VariantId, line.Quantity, orderId);
                }

                // 6. Commit toàn bộ transaction khi mọi dòng đều thành công
                trans.Commit();
                return orderId;
            }
            catch
            {
                // Bất kỳ lỗi nào (hết hàng, đứt mạng...) -> Rollback sạch sẽ
                trans.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Cập nhật trạng thái đơn hàng (Task T6).
        /// Kiểm tra luật chuyển đổi: Pending -> Confirmed -> Shipping -> Completed.
        /// Chặn chuyển trạng thái sai hoặc sửa đơn đã Hoàn tất/Đã hủy.
        /// Nếu đích là Cancelled, tự động chuyển sang luồng CancelOrder để hoàn tồn kho.
        /// </summary>
        public void UpdateOrderStatus(int orderId, string newStatus)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
            if (string.IsNullOrWhiteSpace(newStatus)) throw new ArgumentException("Trạng thái mới không hợp lệ.", nameof(newStatus));

            if (string.Equals(newStatus, OrderStatusHelper.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                CancelOrder(orderId, "Hủy đơn hàng");
                return;
            }

            using var conn = Database.CreateConnection();
            conn.Open();

            string currentStatus;
            using (var checkCmd = new NpgsqlCommand("SELECT status FROM orders WHERE order_id = @orderId", conn))
            {
                checkCmd.Parameters.AddWithValue("orderId", orderId);
                var result = checkCmd.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException($"Không tìm thấy đơn hàng #{orderId}.");
                currentStatus = result.ToString()!;
            }

            if (!OrderStatusHelper.CanTransition(currentStatus, newStatus))
            {
                throw new InvalidOperationException(
                    $"Không thể chuyển trạng thái đơn hàng từ '{OrderStatusHelper.ToVietnamese(currentStatus)}' sang '{OrderStatusHelper.ToVietnamese(newStatus)}'.");
            }

            using (var updateCmd = new NpgsqlCommand("UPDATE orders SET status = @status WHERE order_id = @orderId", conn))
            {
                updateCmd.Parameters.AddWithValue("status", newStatus);
                updateCmd.Parameters.AddWithValue("orderId", orderId);
                updateCmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Hủy đơn hàng và hoàn lại tồn kho trong cùng một transaction (Task T6).
        /// 1. Kiểm tra trạng thái: chỉ cho phép hủy khi đang Pending, Confirmed hoặc Shipping.
        /// 2. Khóa dòng đơn (FOR UPDATE).
        /// 3. Lấy toàn bộ chi tiết đơn và gọi RestoreStock của Kiên để hoàn kho và ghi stock_movements.
        /// 4. Đổi trạng thái đơn thành 'Cancelled'.
        /// </summary>
        public void CancelOrder(int orderId, string? cancelReason = null)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));

            using var conn = Database.CreateConnection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                string currentStatus;
                string? existingNote;

                using (var checkCmd = new NpgsqlCommand(
                    "SELECT status, note FROM orders WHERE order_id = @orderId FOR UPDATE", conn, trans))
                {
                    checkCmd.Parameters.AddWithValue("orderId", orderId);
                    using var reader = checkCmd.ExecuteReader();
                    if (!reader.Read())
                        throw new InvalidOperationException($"Không tìm thấy đơn hàng #{orderId}.");

                    currentStatus = reader.GetString(0);
                    existingNote = reader.IsDBNull(1) ? null : reader.GetString(1);
                }

                if (string.Equals(currentStatus, OrderStatusHelper.Completed, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Đơn hàng đã hoàn tất, không thể hủy.");

                if (string.Equals(currentStatus, OrderStatusHelper.Cancelled, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Đơn hàng này đã bị hủy trước đó.");

                // Lấy danh sách biến thể và số lượng cần hoàn trả kho
                var itemsToRestore = new System.Collections.Generic.List<(int variantId, int quantity)>();
                using (var itemsCmd = new NpgsqlCommand(
                    "SELECT variant_id, quantity FROM order_items WHERE order_id = @orderId", conn, trans))
                {
                    itemsCmd.Parameters.AddWithValue("orderId", orderId);
                    using var reader = itemsCmd.ExecuteReader();
                    while (reader.Read())
                    {
                        itemsToRestore.Add((reader.GetInt32(0), reader.GetInt32(1)));
                    }
                }

                // Gọi hàm K2 của Kiên: Hoàn lại tồn kho trong product_variants và ghi stock_movements lý do 'CancelOrder'
                foreach (var item in itemsToRestore)
                {
                    _productService.RestoreStock(conn, trans, item.variantId, item.quantity, orderId);
                }

                // Cập nhật trạng thái 'Cancelled' và ghi chú lý do hủy
                string updatedNote = string.IsNullOrWhiteSpace(cancelReason)
                    ? existingNote ?? string.Empty
                    : (string.IsNullOrEmpty(existingNote) ? $"[Lý do hủy: {cancelReason}]" : $"{existingNote} | [Lý do hủy: {cancelReason}]");

                using (var updateCmd = new NpgsqlCommand(
                    "UPDATE orders SET status = 'Cancelled', note = @note WHERE order_id = @orderId", conn, trans))
                {
                    updateCmd.Parameters.AddWithValue("note", (object)updatedNote ?? DBNull.Value);
                    updateCmd.Parameters.AddWithValue("orderId", orderId);
                    updateCmd.ExecuteNonQuery();
                }

                trans.Commit();
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }
    }
}

