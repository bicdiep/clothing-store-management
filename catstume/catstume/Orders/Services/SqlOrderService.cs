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

                // 4. Lưu bảng orders (Đơn bán tại quầy mặc định trạng thái 'Completed')
                int orderId;
                using (var cmd = new NpgsqlCommand(@"
                    INSERT INTO orders (customer_id, status, payment_method, total_amount, note)
                    VALUES (@customerId, 'Completed', @paymentMethod, @totalAmount, @note)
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
    }
}

