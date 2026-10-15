using System;
using Npgsql;
using catstume.Core;
using catstume.Orders.Models;
using catstume.Products;

namespace catstume.Orders.Services
{
    /// <summary>
    /// Service tạo đơn hàng thật vào cơ sở dữ liệu Supabase/PostgreSQL (Thư phụ trách - T5).
    /// Thực thi trong một Database Transaction:
    ///   1. Kiểm tra tính hợp lệ của đơn hàng (OrderDraft.Validate).
    ///   2. Tạo bản ghi trong bảng orders.
    ///   3. Tạo các bản ghi chi tiết trong bảng order_items.
    ///   4. Trừ tồn kho trong product_variants và ghi log stock_movements (gọi ProductService.DeductStock).
    ///   5. Commit transaction và trả về mã đơn hàng mới.
    /// </summary>
    public class OrderService : IOrderService
    {
        private readonly ProductService _productService;

        public OrderService() : this(new ProductService()) { }

        public OrderService(ProductService productService)
        {
            _productService = productService ?? throw new ArgumentNullException(nameof(productService));
        }

        public int CreateOrder(OrderDraft draft)
        {
            ArgumentNullException.ThrowIfNull(draft);

            string? validationError = draft.Validate();
            if (validationError != null)
            {
                throw new InvalidOperationException(validationError);
            }

            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using NpgsqlTransaction transaction = connection.BeginTransaction();

            try
            {
                // Chuẩn hóa hình thức thanh toán sang enum CSDL ('Cash', 'Transfer', 'Card')
                string paymentMethod = (draft.PaymentMethod ?? "").Trim().ToLowerInvariant() switch
                {
                    "chuyển khoản" or "transfer" => "Transfer",
                    "thẻ" or "card" => "Card",
                    _ => "Cash"
                };

                // 1. Tạo đơn hàng trong bảng orders
                using var cmdOrder = new NpgsqlCommand(@"
                    INSERT INTO orders (customer_id, order_date, status, payment_method, total_amount, note)
                    VALUES (@customerId, NOW() AT TIME ZONE 'Asia/Ho_Chi_Minh', 'Completed', @paymentMethod, @totalAmount, @note)
                    RETURNING order_id;", connection, transaction);

                if (draft.CustomerId.HasValue && draft.CustomerId.Value > 0)
                {
                    cmdOrder.Parameters.AddWithValue("customerId", draft.CustomerId.Value);
                }
                else
                {
                    cmdOrder.Parameters.AddWithValue("customerId", DBNull.Value);
                }

                cmdOrder.Parameters.AddWithValue("paymentMethod", paymentMethod);
                cmdOrder.Parameters.AddWithValue("totalAmount", draft.Total);
                cmdOrder.Parameters.AddWithValue("note", string.IsNullOrWhiteSpace(draft.Note) ? (object)DBNull.Value : draft.Note.Trim());

                object? orderResult = cmdOrder.ExecuteScalar();
                if (orderResult == null || orderResult == DBNull.Value)
                {
                    throw new InvalidOperationException("Không thể tạo bản ghi đơn hàng.");
                }
                int orderId = Convert.ToInt32(orderResult);

                // 2. Tạo chi tiết đơn hàng (order_items) và trừ tồn kho (product_variants + stock_movements)
                foreach (var line in draft.Lines)
                {
                    using var cmdItem = new NpgsqlCommand(@"
                        INSERT INTO order_items (order_id, variant_id, quantity, unit_price)
                        VALUES (@orderId, @variantId, @quantity, @unitPrice);", connection, transaction);

                    cmdItem.Parameters.AddWithValue("orderId", orderId);
                    cmdItem.Parameters.AddWithValue("variantId", line.VariantId);
                    cmdItem.Parameters.AddWithValue("quantity", line.Quantity);
                    cmdItem.Parameters.AddWithValue("unitPrice", line.UnitPrice);
                    cmdItem.ExecuteNonQuery();

                    // Trừ tồn kho và ghi nhật ký xuất kho trong cùng transaction
                    _productService.DeductStock(connection, transaction, line.VariantId, line.Quantity, orderId);
                }

                // 3. Xác nhận toàn bộ transaction
                transaction.Commit();
                return orderId;
            }
            catch
            {
                try { transaction.Rollback(); } catch { }
                throw;
            }
        }
    }
}
