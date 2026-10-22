using System;
using System.Collections.Generic;
using System.Text;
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
        /// <summary>Phần dùng chung của câu truy vấn lấy thông tin bán hàng và tồn của biến thể.</summary>
        private const string VariantSelect = @"
            SELECT pv.variant_id, p.name, pv.size, pv.color, p.price,
                   pv.stock_qty, p.status, p.image_url
            FROM product_variants pv
            JOIN products p ON p.product_id = pv.product_id";

        /// <summary>Lọc sản phẩm theo tên, danh mục, khoảng giá và trạng thái.</summary>
        public List<Product> SearchProducts(ProductFilter filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            var products = new List<Product>();
            var sql = new StringBuilder(@"
                SELECT p.product_id, p.category_id, c.name, p.name, p.brand,
                       p.description, p.price, p.image_url, p.status
                FROM products p
                JOIN categories c ON c.category_id = p.category_id
                WHERE 1 = 1");
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand { Connection = connection };

            string keyword = (filter.Keyword ?? string.Empty).Trim();
            if (keyword.Length > 0)
            {
                sql.Append(" AND p.name ILIKE @pattern");
                command.Parameters.AddWithValue("pattern", $"%{keyword}%");
            }
            if (filter.CategoryId.HasValue)
            {
                sql.Append(" AND p.category_id = @categoryId");
                command.Parameters.AddWithValue("categoryId", filter.CategoryId.Value);
            }
            if (filter.MinimumPrice.HasValue)
            {
                sql.Append(" AND p.price >= @minimumPrice");
                command.Parameters.AddWithValue("minimumPrice", filter.MinimumPrice.Value);
            }
            if (filter.MaximumPrice.HasValue)
            {
                sql.Append(" AND p.price <= @maximumPrice");
                command.Parameters.AddWithValue("maximumPrice", filter.MaximumPrice.Value);
            }
            if (filter.IsActive.HasValue)
            {
                sql.Append(" AND p.status = @status");
                command.Parameters.AddWithValue("status", filter.IsActive.Value ? "Active" : "Inactive");
            }
            sql.Append(" ORDER BY p.product_id DESC");
            command.CommandText = sql.ToString();

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                products.Add(MapProduct(reader));
            return products;
        }

        /// <summary>Đọc tất cả sản phẩm cùng thông tin danh mục từ cơ sở dữ liệu.</summary>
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

        /// <summary>Lấy danh sách biến thể để nhập và điều chỉnh tồn.</summary>
        public List<InventoryItem> GetInventoryItems(string keyword = "")
        {
            var items = new List<InventoryItem>();
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                SELECT pv.variant_id, pv.product_id, p.name, pv.sku,
                       pv.size, pv.color, pv.stock_qty
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE @keyword = ''
                   OR p.name ILIKE @pattern
                   OR pv.sku ILIKE @pattern
                   OR pv.size ILIKE @pattern
                   OR pv.color ILIKE @pattern
                ORDER BY p.name, pv.size, pv.color", connection);
            string term = (keyword ?? string.Empty).Trim();
            command.Parameters.AddWithValue("keyword", term);
            command.Parameters.AddWithValue("pattern", $"%{term}%");
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new InventoryItem
                {
                    VariantId = reader.GetInt32(0),
                    ProductId = reader.GetInt32(1),
                    ProductName = reader.GetString(2),
                    Sku = reader.GetString(3),
                    Size = reader.GetString(4),
                    Color = reader.GetString(5),
                    StockQuantity = reader.GetInt32(6)
                });
            }
            return items;
        }

        /// <summary>
        /// Lấy biến thể đang bán có tồn thấp hơn ngưỡng dashboard truyền vào.
        /// Ngưỡng là tham số để module Dashboard tự cấu hình mà không cần schema mới.
        /// </summary>
        public List<InventoryItem> GetLowStockItems(int threshold)
        {
            if (threshold < 0)
                throw new ArgumentOutOfRangeException(nameof(threshold));

            var items = new List<InventoryItem>();
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                SELECT pv.variant_id, pv.product_id, p.name, pv.sku,
                       pv.size, pv.color, pv.stock_qty
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE p.status = 'Active'
                  AND pv.stock_qty < @threshold
                ORDER BY pv.stock_qty, p.name, pv.size, pv.color", connection);
            command.Parameters.AddWithValue("threshold", threshold);
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new InventoryItem
                {
                    VariantId = reader.GetInt32(0),
                    ProductId = reader.GetInt32(1),
                    ProductName = reader.GetString(2),
                    Sku = reader.GetString(3),
                    Size = reader.GetString(4),
                    Color = reader.GetString(5),
                    StockQuantity = reader.GetInt32(6)
                });
            }
            return items;
        }

        /// <summary>Lấy lịch sử tồn kho mới nhất, có thể lọc theo một biến thể.</summary>
        public List<StockMovement> GetStockMovements(int? variantId = null, int limit = 100)
        {
            if (variantId.HasValue && variantId.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(variantId));
            if (limit < 1 || limit > 500)
                throw new ArgumentOutOfRangeException(nameof(limit), "Giới hạn phải từ 1 đến 500.");

            var movements = new List<StockMovement>();
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                SELECT sm.movement_id, sm.variant_id, p.name, pv.sku,
                       pv.size, pv.color, sm.change_qty, sm.reason,
                       sm.note, sm.created_at
                FROM stock_movements sm
                JOIN product_variants pv ON pv.variant_id = sm.variant_id
                JOIN products p ON p.product_id = pv.product_id
                WHERE @variantId IS NULL OR sm.variant_id = @variantId
                ORDER BY sm.created_at DESC, sm.movement_id DESC
                LIMIT @limit", connection);
            command.Parameters.Add("variantId", NpgsqlTypes.NpgsqlDbType.Integer).Value =
                (object?)variantId ?? DBNull.Value;
            command.Parameters.AddWithValue("limit", limit);
            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                movements.Add(new StockMovement
                {
                    MovementId = reader.GetInt32(0),
                    VariantId = reader.GetInt32(1),
                    ProductName = reader.GetString(2),
                    Sku = reader.GetString(3),
                    Size = reader.GetString(4),
                    Color = reader.GetString(5),
                    ChangeQuantity = reader.GetInt32(6),
                    Reason = reader.GetString(7),
                    Note = reader.IsDBNull(8) ? null : reader.GetString(8),
                    CreatedAt = reader.GetDateTime(9)
                });
            }
            return movements;
        }

        /// <summary>Tăng tồn và ghi lịch sử nhập hàng trong cùng transaction.</summary>
        public int ReceiveStock(int variantId, int quantity, string? note)
        {
            if (variantId <= 0) throw new ArgumentOutOfRangeException(nameof(variantId));
            if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Số lượng nhập phải lớn hơn 0.");

            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using NpgsqlTransaction transaction = connection.BeginTransaction();
            try
            {
                using var update = new NpgsqlCommand(@"
                    UPDATE product_variants
                    SET stock_qty = stock_qty + @quantity
                    WHERE variant_id = @variantId
                    RETURNING stock_qty", connection, transaction);
                update.Parameters.AddWithValue("quantity", quantity);
                update.Parameters.AddWithValue("variantId", variantId);
                object? result = update.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException("Không tìm thấy biến thể để nhập kho.");

                int newStock = Convert.ToInt32(result);
                InsertManualMovement(connection, transaction, variantId, quantity, "Import", note);
                transaction.Commit();
                return newStock;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>Đặt tồn về số đếm thực tế và ghi phần chênh lệch vào lịch sử.</summary>
        public int AdjustStock(int variantId, int targetStock, string? note)
        {
            if (variantId <= 0) throw new ArgumentOutOfRangeException(nameof(variantId));
            if (targetStock < 0) throw new ArgumentOutOfRangeException(nameof(targetStock), "Tồn kho không được âm.");

            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using NpgsqlTransaction transaction = connection.BeginTransaction();
            try
            {
                int currentStock;
                using (var read = new NpgsqlCommand(@"
                    SELECT stock_qty FROM product_variants
                    WHERE variant_id = @variantId FOR UPDATE", connection, transaction))
                {
                    read.Parameters.AddWithValue("variantId", variantId);
                    object? result = read.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                        throw new InvalidOperationException("Không tìm thấy biến thể để điều chỉnh tồn.");
                    currentStock = Convert.ToInt32(result);
                }

                int difference = targetStock - currentStock;
                if (difference != 0)
                {
                    using var update = new NpgsqlCommand(@"
                        UPDATE product_variants SET stock_qty = @targetStock
                        WHERE variant_id = @variantId", connection, transaction);
                    update.Parameters.AddWithValue("targetStock", targetStock);
                    update.Parameters.AddWithValue("variantId", variantId);
                    update.ExecuteNonQuery();
                    InsertManualMovement(connection, transaction, variantId, difference, "Adjustment", note);
                }

                transaction.Commit();
                return targetStock;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>Ghi một biến động nhập/kiểm kê bên trong transaction hiện hành.</summary>
        /// <param name="connection">Connection đang mở.</param>
        /// <param name="transaction">Transaction bao trùm cập nhật tồn.</param>
        /// <param name="variantId">Biến thể có tồn thay đổi.</param>
        /// <param name="changeQuantity">Chênh lệch tồn có dấu.</param>
        /// <param name="reason">Loại nghiệp vụ tạo ra biến động.</param>
        /// <param name="note">Ghi chú tùy chọn.</param>
        private static void InsertManualMovement(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int changeQuantity,
            string reason,
            string? note)
        {
            using var command = new NpgsqlCommand(@"
                INSERT INTO stock_movements (variant_id, change_qty, reason, note)
                VALUES (@variantId, @changeQuantity, @reason, @note)", connection, transaction);
            command.Parameters.AddWithValue("variantId", variantId);
            command.Parameters.AddWithValue("changeQuantity", changeQuantity);
            command.Parameters.AddWithValue("reason", reason);
            AddNullableText(command, "note", note);
            command.ExecuteNonQuery();
        }

        /// <summary>Lấy các biến thể và tồn riêng của một sản phẩm.</summary>
        public List<ProductVariant> GetVariants(int productId)
        {
            if (productId <= 0)
                throw new ArgumentOutOfRangeException(nameof(productId));

            var variants = new List<ProductVariant>();
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                SELECT variant_id, product_id, sku, size, color, stock_qty
                FROM product_variants
                WHERE product_id = @productId
                ORDER BY size, color", connection);
            command.Parameters.AddWithValue("productId", productId);

            using NpgsqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
                variants.Add(MapProductVariant(reader));
            return variants;
        }

        /// <summary>
        /// Thêm hoặc sửa biến thể. Khóa dòng sản phẩm cha để tuần tự hóa thao tác
        /// cùng sản phẩm, sau đó kiểm tra size/màu không phân biệt hoa thường.
        /// </summary>
        public int SaveVariant(ProductVariant variant, out string? validationError)
        {
            validationError = null;
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using NpgsqlTransaction transaction = connection.BeginTransaction();

            try
            {
                using (var parentLock = new NpgsqlCommand(@"
                    SELECT product_id
                    FROM products
                    WHERE product_id = @productId
                    FOR UPDATE", connection, transaction))
                {
                    parentLock.Parameters.AddWithValue("productId", variant.ProductId);
                    if (parentLock.ExecuteScalar() == null)
                        throw new InvalidOperationException("Không tìm thấy sản phẩm để gắn biến thể.");
                }

                using (var duplicateCheck = new NpgsqlCommand(@"
                    SELECT EXISTS (
                        SELECT 1
                        FROM product_variants
                        WHERE product_id = @productId
                          AND lower(trim(size)) = lower(@size)
                          AND lower(trim(color)) = lower(@color)
                          AND variant_id <> @variantId)", connection, transaction))
                {
                    duplicateCheck.Parameters.AddWithValue("productId", variant.ProductId);
                    duplicateCheck.Parameters.AddWithValue("size", variant.Size);
                    duplicateCheck.Parameters.AddWithValue("color", variant.Color);
                    duplicateCheck.Parameters.AddWithValue("variantId", variant.VariantId);
                    if (Convert.ToBoolean(duplicateCheck.ExecuteScalar()))
                    {
                        validationError = "Sản phẩm đã có biến thể với size và màu này.";
                        transaction.Rollback();
                        return 0;
                    }
                }

                using (var skuCheck = new NpgsqlCommand(@"
                    SELECT EXISTS (
                        SELECT 1
                        FROM product_variants
                        WHERE lower(trim(sku)) = lower(@sku)
                          AND variant_id <> @variantId)", connection, transaction))
                {
                    skuCheck.Parameters.AddWithValue("sku", variant.Sku);
                    skuCheck.Parameters.AddWithValue("variantId", variant.VariantId);
                    if (Convert.ToBoolean(skuCheck.ExecuteScalar()))
                    {
                        validationError = "SKU này đã được dùng cho một biến thể khác.";
                        transaction.Rollback();
                        return 0;
                    }
                }

                using var command = variant.VariantId == 0
                    ? new NpgsqlCommand(@"
                        INSERT INTO product_variants (product_id, sku, size, color)
                        VALUES (@productId, @sku, @size, @color)
                        RETURNING variant_id", connection, transaction)
                    : new NpgsqlCommand(@"
                        UPDATE product_variants
                        SET sku = @sku,
                            size = @size,
                            color = @color
                        WHERE variant_id = @variantId
                          AND product_id = @productId
                        RETURNING variant_id", connection, transaction);

                command.Parameters.AddWithValue("productId", variant.ProductId);
                command.Parameters.AddWithValue("sku", variant.Sku);
                command.Parameters.AddWithValue("size", variant.Size);
                command.Parameters.AddWithValue("color", variant.Color);
                if (variant.VariantId != 0)
                    command.Parameters.AddWithValue("variantId", variant.VariantId);

                object? result = command.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                    throw new InvalidOperationException("Không tìm thấy biến thể cần cập nhật.");

                int variantId = Convert.ToInt32(result);
                transaction.Commit();
                return variantId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Xóa cứng chỉ khi biến thể chưa được tham chiếu bởi đơn hàng hoặc lịch sử kho.
        /// Trả trạng thái thay vì để lỗi khóa ngoại thông thường thoát tới UI/debugger.
        /// </summary>
        public VariantDeleteResult DeleteVariant(int productId, int variantId)
        {
            using NpgsqlConnection connection = Database.CreateConnection();
            connection.Open();
            using var command = new NpgsqlCommand(@"
                DELETE FROM product_variants
                WHERE product_id = @productId AND variant_id = @variantId
                  AND NOT EXISTS (
                      SELECT 1 FROM order_items oi
                      WHERE oi.variant_id = product_variants.variant_id)
                  AND NOT EXISTS (
                      SELECT 1 FROM stock_movements sm
                      WHERE sm.variant_id = product_variants.variant_id)
                RETURNING variant_id", connection);
            command.Parameters.AddWithValue("productId", productId);
            command.Parameters.AddWithValue("variantId", variantId);

            try
            {
                object? deletedId = command.ExecuteScalar();
                if (deletedId != null && deletedId != DBNull.Value)
                    return VariantDeleteResult.Deleted;
            }
            catch (PostgresException ex) when (
                ex.SqlState == PostgresErrorCodes.ForeignKeyViolation &&
                ex.ConstraintName is "order_items_variant_id_fkey" or "stock_movements_variant_id_fkey")
            {
                // Bao phủ trường hợp có order/movement được ghi đồng thời sau khi kiểm tra NOT EXISTS.
                return VariantDeleteResult.InUse;
            }

            using var existsCommand = new NpgsqlCommand(@"
                SELECT EXISTS (
                    SELECT 1 FROM product_variants
                    WHERE product_id = @productId AND variant_id = @variantId)", connection);
            existsCommand.Parameters.AddWithValue("productId", productId);
            existsCommand.Parameters.AddWithValue("variantId", variantId);
            return Convert.ToBoolean(existsCommand.ExecuteScalar())
                ? VariantDeleteResult.InUse
                : VariantDeleteResult.NotFound;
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

        /// <summary>Chuyển một dòng kết quả truy vấn thành mô hình thông tin biến thể.</summary>
        /// <param name="reader">Reader đang đứng tại dòng cần chuyển đổi.</param>
        /// <returns>Thông tin biến thể gồm giá, tồn, trạng thái và ảnh sản phẩm.</returns>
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

        /// <summary>Chuyển một dòng truy vấn sản phẩm và danh mục thành mô hình Product.</summary>
        /// <param name="reader">Reader đang đứng tại dòng dữ liệu sản phẩm.</param>
        /// <returns>Đối tượng sản phẩm đã ánh xạ đầy đủ các cột truy vấn.</returns>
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

        /// <summary>Chuyển một dòng truy vấn biến thể thành mô hình ProductVariant.</summary>
        /// <param name="reader">Reader đang đứng tại dòng dữ liệu biến thể.</param>
        /// <returns>Biến thể gồm mã, SKU, size, màu và tồn hiện tại.</returns>
        private static ProductVariant MapProductVariant(NpgsqlDataReader reader)
        {
            return new ProductVariant
            {
                VariantId = reader.GetInt32(0),
                ProductId = reader.GetInt32(1),
                Sku = reader.GetString(2),
                Size = reader.GetString(3),
                Color = reader.GetString(4),
                StockQuantity = reader.GetInt32(5)
            };
        }

        /// <summary>Thêm tham số chuỗi vào câu lệnh và chuyển null thành DBNull.Value.</summary>
        /// <param name="command">Câu lệnh SQL nhận tham số.</param>
        /// <param name="name">Tên tham số, không cần ký tự @.</param>
        /// <param name="value">Giá trị chuỗi hoặc null.</param>
        private static void AddNullableText(NpgsqlCommand command, string name, string? value)
        {
            command.Parameters.AddWithValue(name, (object?)value ?? DBNull.Value);
        }

        /// <summary>Đảm bảo connection, transaction, biến thể, số lượng và đơn hàng hợp lệ trước khi ghi kho.</summary>
        /// <param name="connection">Connection phải đang mở.</param>
        /// <param name="transaction">Transaction được dùng để thực hiện câu lệnh.</param>
        /// <param name="variantId">Mã biến thể phải lớn hơn 0.</param>
        /// <param name="quantity">Số lượng thay đổi phải lớn hơn 0.</param>
        /// <param name="orderId">Mã đơn hàng phải lớn hơn 0.</param>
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

        /// <summary>Tạo thông báo lỗi cụ thể khi không thể trừ tồn, phân biệt biến thể thiếu, sản phẩm ngưng bán và thiếu hàng.</summary>
        /// <param name="connection">Connection đang mở để kiểm tra trạng thái hiện tại.</param>
        /// <param name="transaction">Transaction chứa thao tác trừ tồn.</param>
        /// <param name="variantId">Mã biến thể được yêu cầu xuất.</param>
        /// <param name="requestedQuantity">Số lượng cần xuất.</param>
        /// <returns>Exception mô tả nguyên nhân cập nhật tồn thất bại.</returns>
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

        /// <summary>Ghi lịch sử xuất hoặc hoàn kho gắn với đơn hàng trong cùng transaction.</summary>
        /// <param name="connection">Connection đang mở.</param>
        /// <param name="transaction">Transaction bao trùm thay đổi tồn và lịch sử.</param>
        /// <param name="variantId">Biến thể có tồn thay đổi.</param>
        /// <param name="orderId">Đơn hàng gây ra biến động.</param>
        /// <param name="changeQuantity">Số lượng thay đổi có dấu.</param>
        /// <param name="reason">Loại nghiệp vụ như Sale hoặc CancelOrder.</param>
        /// <param name="note">Mô tả ngắn về nguyên nhân thay đổi.</param>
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
