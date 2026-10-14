using System;
using System.Collections.Generic;
using Npgsql;
using catstume.Core;
using catstume.Orders.Models;

namespace catstume.Products
{
    /// <summary>
    /// Truy vấn sản phẩm/biến thể và cập nhật tồn kho.
    /// Các thao tác kho nhận connection và transaction từ bên gọi để có thể
    /// tham gia transaction tạo hoặc hủy đơn hàng.
    /// </summary>
    public sealed class ProductRepository
    {
        private const string VariantSelect = @"
            SELECT pv.variant_id, p.name, pv.size, pv.color, p.price,
                   pv.stock_qty, p.status
            FROM product_variants pv
            JOIN products p ON p.product_id = pv.product_id";

        /// <summary>
        /// Tìm biến thể theo tên sản phẩm, SKU, size hoặc màu.
        /// Biến thể ngưng bán vẫn được trả về với IsActive = false để giao diện
        /// có thể hiển thị trạng thái chính xác.
        /// </summary>
        public List<VariantInfo> SearchVariants(string keyword)
        {
            string term = (keyword ?? string.Empty).Trim();
            var variants = new List<VariantInfo>();

            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand($@"
                {VariantSelect}
                WHERE @keyword = ''
                   OR p.name ILIKE @pattern
                   OR pv.sku ILIKE @pattern
                   OR pv.size ILIKE @pattern
                   OR pv.color ILIKE @pattern
                ORDER BY p.name, pv.size, pv.color", connection);
            command.Parameters.AddWithValue("keyword", term);
            command.Parameters.AddWithValue("pattern", $"%{term}%");

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                variants.Add(MapVariant(reader));

            return variants;
        }

        /// <summary>Lấy giá, tồn và trạng thái bán hiện tại của một biến thể.</summary>
        public VariantInfo? GetVariant(int variantId)
        {
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand($@"
                {VariantSelect}
                WHERE pv.variant_id = @variantId", connection);
            command.Parameters.AddWithValue("variantId", variantId);

            using NpgsqlDataReader reader = command.ExecuteReader();
            return reader.Read() ? MapVariant(reader) : null;
        }

        /// <summary>
        /// Trừ tồn và ghi lịch sử bán trong transaction của bên gọi.
        /// Không commit/rollback transaction tại đây.
        /// Trả về số lượng còn lại sau khi trừ.
        /// </summary>
        public int DeductStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId)
        {
            ValidateTransactionArguments(connection, transaction, variantId, quantity, orderId);

            using var update = new NpgsqlCommand(@"
                UPDATE product_variants pv
                SET stock_qty = pv.stock_qty - @quantity
                FROM products p
                WHERE pv.variant_id = @variantId
                  AND pv.product_id = p.product_id
                  AND p.status = 'Active'
                  AND pv.stock_qty >= @quantity
                RETURNING pv.stock_qty", connection, transaction);
            update.Parameters.AddWithValue("variantId", variantId);
            update.Parameters.AddWithValue("quantity", quantity);

            object? result = update.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                throw BuildStockUpdateException(connection, transaction, variantId, quantity);

            int remainingStock = Convert.ToInt32(result);
            InsertMovement(connection, transaction, variantId, orderId, -quantity,
                "Sale", "Xuất kho khi tạo đơn hàng");
            return remainingStock;
        }

        /// <summary>
        /// Hoàn tồn và ghi lịch sử hủy đơn trong transaction của bên gọi.
        /// Không commit/rollback transaction tại đây.
        /// Trả về số lượng còn lại sau khi hoàn.
        /// </summary>
        public int RestoreStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId)
        {
            ValidateTransactionArguments(connection, transaction, variantId, quantity, orderId);

            using var update = new NpgsqlCommand(@"
                UPDATE product_variants
                SET stock_qty = stock_qty + @quantity
                WHERE variant_id = @variantId
                RETURNING stock_qty", connection, transaction);
            update.Parameters.AddWithValue("variantId", variantId);
            update.Parameters.AddWithValue("quantity", quantity);

            object? result = update.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                throw new InvalidOperationException($"Không tìm thấy biến thể mã {variantId} để hoàn kho.");

            int remainingStock = Convert.ToInt32(result);
            InsertMovement(connection, transaction, variantId, orderId, quantity,
                "CancelOrder", "Hoàn kho khi hủy đơn hàng");
            return remainingStock;
        }

        private static VariantInfo MapVariant(NpgsqlDataReader reader)
        {
            return new VariantInfo
            {
                Id = reader.GetInt32(0),
                ProductName = reader.GetString(1),
                Size = reader.GetString(2),
                Color = reader.GetString(3),
                Price = reader.GetDecimal(4),
                Stock = reader.GetInt32(5),
                IsActive = string.Equals(reader.GetString(6), "Active", StringComparison.OrdinalIgnoreCase)
            };
        }

        private static void ValidateTransactionArguments(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(transaction);
            if (connection.State != System.Data.ConnectionState.Open)
                throw new InvalidOperationException("Connection phải được mở trước khi cập nhật tồn kho.");
            if (variantId <= 0)
                throw new ArgumentOutOfRangeException(nameof(variantId), "Mã biến thể phải lớn hơn 0.");
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Số lượng phải lớn hơn 0.");
            if (orderId <= 0)
                throw new ArgumentOutOfRangeException(nameof(orderId), "Mã đơn hàng phải lớn hơn 0.");
        }

        private static Exception BuildStockUpdateException(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int requestedQuantity)
        {
            using var check = new NpgsqlCommand(@"
                SELECT pv.stock_qty, p.status
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE pv.variant_id = @variantId", connection, transaction);
            check.Parameters.AddWithValue("variantId", variantId);

            using NpgsqlDataReader reader = check.ExecuteReader();
            if (!reader.Read())
                return new InvalidOperationException($"Không tìm thấy biến thể mã {variantId}.");

            int available = reader.GetInt32(0);
            string status = reader.GetString(1);
            if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                return new InvalidOperationException("Sản phẩm đã ngưng bán, không thể tạo đơn.");

            return new InvalidOperationException(
                $"Tồn kho không đủ cho biến thể mã {variantId}. Còn {available}, cần {requestedQuantity}.");
        }

        private static void InsertMovement(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int orderId,
            int changeQuantity,
            string reason,
            string note)
        {
            using var command = new NpgsqlCommand(@"
                INSERT INTO stock_movements (variant_id, order_id, change_qty, reason, note)
                VALUES (@variantId, @orderId, @changeQuantity, @reason, @note)",
                connection, transaction);
            command.Parameters.AddWithValue("variantId", variantId);
            command.Parameters.AddWithValue("orderId", orderId);
            command.Parameters.AddWithValue("changeQuantity", changeQuantity);
            command.Parameters.AddWithValue("reason", reason);
            command.Parameters.AddWithValue("note", note);
            command.ExecuteNonQuery();
        }
    }
}
