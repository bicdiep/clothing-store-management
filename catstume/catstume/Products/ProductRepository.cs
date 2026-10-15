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
                   pv.stock_qty, p.status, p.image_url
            FROM product_variants pv
            JOIN products p ON p.product_id = pv.product_id";

        public List<Product> GetAllProducts()
        {
            var products = new List<Product>();
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                SELECT p.product_id, p.category_id, c.name, p.name, p.brand,
                       p.description, p.price, p.image_url, p.status
                FROM products p
                JOIN categories c ON c.category_id = p.category_id
                ORDER BY p.product_id DESC", connection);
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                products.Add(MapProduct(reader));
            return products;
        }

        /// <summary>
        /// Lấy danh mục đang hoạt động cho form sản phẩm. Khi sửa sản phẩm,
        /// vẫn kèm danh mục hiện tại nếu danh mục đó đã ngưng hoạt động.
        ///
        /// TODO (Diệp/D3): thay phần đọc categories ở đây bằng hàm dùng chung
        /// của module Danh mục khi Diệp cung cấp service/API phù hợp.
        /// </summary>
        public List<CategoryOption> GetCategories(int? includeCategoryId = null)
        {
            var categories = new List<CategoryOption>();
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();

            string sql = includeCategoryId.HasValue
                ? @"SELECT category_id, name, is_active
                    FROM categories
                    WHERE is_active = TRUE OR category_id = @includeCategoryId
                    ORDER BY name"
                : @"SELECT category_id, name, is_active
                    FROM categories
                    WHERE is_active = TRUE
                    ORDER BY name";
            using var command = new NpgsqlCommand(sql, connection);
            if (includeCategoryId.HasValue)
                command.Parameters.AddWithValue("includeCategoryId", includeCategoryId.Value);

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                categories.Add(new CategoryOption
                {
                    CategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    IsActive = reader.GetBoolean(2)
                });
            }
            return categories;
        }

        /// <summary>Thêm hoặc cập nhật thông tin chung của sản phẩm.</summary>
        public int SaveProduct(Product product)
        {
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();

            using var command = product.ProductId == 0
                ? new NpgsqlCommand(@"
                    INSERT INTO products
                        (category_id, name, brand, description, price, image_url, status)
                    VALUES
                        (@categoryId, @name, @brand, @description, @price, @imageUrl, @status)
                    RETURNING product_id", connection)
                : new NpgsqlCommand(@"
                    UPDATE products
                    SET category_id = @categoryId,
                        name = @name,
                        brand = @brand,
                        description = @description,
                        price = @price,
                        image_url = @imageUrl,
                        status = @status
                    WHERE product_id = @productId
                    RETURNING product_id", connection);

            command.Parameters.AddWithValue("categoryId", product.CategoryId);
            command.Parameters.AddWithValue("name", product.Name);
            AddNullableText(command, "brand", product.Brand);
            AddNullableText(command, "description", product.Description);
            command.Parameters.AddWithValue("price", product.Price);
            AddNullableText(command, "imageUrl", product.ImageUrl);
            command.Parameters.AddWithValue("status", product.IsActive ? "Active" : "Inactive");
            if (product.ProductId != 0)
                command.Parameters.AddWithValue("productId", product.ProductId);

            object? result = command.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                throw new InvalidOperationException("Không tìm thấy sản phẩm để cập nhật.");
            return Convert.ToInt32(result);
        }

        /// <summary>Ngưng bán hoặc mở bán lại; không xóa cứng dữ liệu sản phẩm.</summary>
        public bool SetProductActive(int productId, bool isActive)
        {
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                UPDATE products
                SET status = @status
                WHERE product_id = @productId", connection);
            command.Parameters.AddWithValue("status", isActive ? "Active" : "Inactive");
            command.Parameters.AddWithValue("productId", productId);
            return command.ExecuteNonQuery() > 0;
        }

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
                IsActive = string.Equals(reader.GetString(6), "Active", StringComparison.OrdinalIgnoreCase),
                ImageUrl = reader.IsDBNull(7) ? null : reader.GetString(7)
            };
        }

        private static Product MapProduct(NpgsqlDataReader reader)
        {
            return new Product
            {
                ProductId = reader.GetInt32(0),
                CategoryId = reader.GetInt32(1),
                CategoryName = reader.GetString(2),
                Name = reader.GetString(3),
                Brand = reader.IsDBNull(4) ? null : reader.GetString(4),
                Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                Price = reader.GetDecimal(6),
                ImageUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                IsActive = string.Equals(reader.GetString(8), "Active", StringComparison.OrdinalIgnoreCase)
            };
        }

        private static void AddNullableText(NpgsqlCommand command, string name, string? value)
        {
            command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);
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
