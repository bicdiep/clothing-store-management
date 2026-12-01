using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Core.DTOs.Products;
using Npgsql;

namespace catstume.Api.Repositories
{
    public class ProductRepository : IProductRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public ProductRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<ProductDto>> GetAllAsync()
        {
            var list = new List<ProductDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sql = @"
                SELECT p.product_id, p.category_id, c.name AS category_name, p.name,
                       p.brand, p.description, p.price, p.image_url, p.status, p.created_at
                FROM products p
                JOIN categories c ON c.category_id = p.category_id
                ORDER BY p.product_id DESC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapProductDto(reader));
            }
            return list;
        }

        public async Task<List<ProductDto>> SearchAsync(ProductFilterQuery filter)
        {
            var list = new List<ProductDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();

            var sql = new StringBuilder(@"
                SELECT DISTINCT p.product_id, p.category_id, c.name AS category_name, p.name,
                       p.brand, p.description, p.price, p.image_url, p.status, p.created_at
                FROM products p
                JOIN categories c ON c.category_id = p.category_id
                LEFT JOIN product_variants pv ON pv.product_id = p.product_id
                WHERE 1 = 1");

            await using var cmd = new NpgsqlCommand { Connection = conn };

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                sql.Append(" AND (p.name ILIKE @keyword OR p.brand ILIKE @keyword OR pv.sku ILIKE @keyword)");
                cmd.Parameters.AddWithValue("keyword", $"%{filter.Keyword.Trim()}%");
            }

            if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
            {
                sql.Append(" AND p.category_id = @categoryId");
                cmd.Parameters.AddWithValue("categoryId", filter.CategoryId.Value);
            }

            if (filter.MinPrice.HasValue)
            {
                sql.Append(" AND p.price >= @minPrice");
                cmd.Parameters.AddWithValue("minPrice", filter.MinPrice.Value);
            }

            if (filter.MaxPrice.HasValue)
            {
                sql.Append(" AND p.price <= @maxPrice");
                cmd.Parameters.AddWithValue("maxPrice", filter.MaxPrice.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Size))
            {
                sql.Append(" AND pv.size = @size");
                cmd.Parameters.AddWithValue("size", filter.Size.Trim());
            }

            if (!string.IsNullOrWhiteSpace(filter.Color))
            {
                sql.Append(" AND pv.color ILIKE @color");
                cmd.Parameters.AddWithValue("color", filter.Color.Trim());
            }

            if (filter.IsActive.HasValue)
            {
                sql.Append(" AND p.status = @status");
                cmd.Parameters.AddWithValue("status", filter.IsActive.Value ? "Active" : "Inactive");
            }

            sql.Append(" ORDER BY p.product_id DESC");
            cmd.CommandText = sql.ToString();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapProductDto(reader));
            }
            return list;
        }

        public async Task<ProductDetailDto?> GetByIdAsync(int id)
        {
            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sqlProduct = @"
                SELECT p.product_id, p.category_id, c.name AS category_name, p.name,
                       p.brand, p.description, p.price, p.image_url, p.status, p.created_at
                FROM products p
                JOIN categories c ON c.category_id = p.category_id
                WHERE p.product_id = @id";

            await using var cmd = new NpgsqlCommand(sqlProduct, conn);
            cmd.Parameters.AddWithValue("id", id);

            ProductDetailDto? product = null;
            await using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    product = new ProductDetailDto
                    {
                        ProductId = reader.GetInt32(0),
                        CategoryId = reader.GetInt32(1),
                        CategoryName = reader.GetString(2),
                        Name = reader.GetString(3),
                        Brand = reader.IsDBNull(4) ? null : reader.GetString(4),
                        Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                        Price = reader.GetDecimal(6),
                        ImageUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                        IsActive = string.Equals(reader.GetString(8), "Active", StringComparison.OrdinalIgnoreCase),
                        CreatedAt = reader.GetDateTime(9)
                    };
                }
            }

            if (product == null) return null;

            const string sqlVariants = @"
                SELECT pv.variant_id, pv.product_id, pv.sku, pv.size, pv.color, pv.stock_qty,
                       p.name AS product_name, p.price
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE pv.product_id = @id
                ORDER BY pv.variant_id ASC";

            await using var cmdVariants = new NpgsqlCommand(sqlVariants, conn);
            cmdVariants.Parameters.AddWithValue("id", id);
            await using var vReader = await cmdVariants.ExecuteReaderAsync();
            while (await vReader.ReadAsync())
            {
                product.Variants.Add(new ProductVariantDto
                {
                    VariantId = vReader.GetInt32(0),
                    ProductId = vReader.GetInt32(1),
                    Sku = vReader.GetString(2),
                    Size = vReader.GetString(3),
                    Color = vReader.GetString(4),
                    StockQuantity = vReader.GetInt32(5),
                    ProductName = vReader.IsDBNull(6) ? null : vReader.GetString(6),
                    Price = vReader.IsDBNull(7) ? null : vReader.GetDecimal(7)
                });
            }

            return product;
        }

        public async Task<ProductDto> CreateAsync(CreateProductRequest request)
        {
            ValidateProductRequest(request.Name, request.Price, request.CategoryId, request.ImageUrl);

            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sql = @"
                INSERT INTO products (category_id, name, brand, description, price, image_url, status)
                VALUES (@categoryId, @name, @brand, @description, @price, @imageUrl, @status)
                RETURNING product_id, created_at, (SELECT name FROM categories WHERE category_id = @categoryId) AS category_name";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("categoryId", request.CategoryId);
            cmd.Parameters.AddWithValue("name", request.Name.Trim());
            cmd.Parameters.AddWithValue("brand", (object?)request.Brand?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("description", (object?)request.Description?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("price", request.Price);
            cmd.Parameters.AddWithValue("imageUrl", (object?)request.ImageUrl?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("status", request.IsActive ? "Active" : "Inactive");

            await using var reader = await ExecuteProductWriteAsync(cmd);
            if (await reader.ReadAsync())
            {
                return new ProductDto
                {
                    ProductId = reader.GetInt32(0),
                    CategoryId = request.CategoryId,
                    CategoryName = reader.GetString(2),
                    Name = request.Name.Trim(),
                    Brand = request.Brand?.Trim(),
                    Description = request.Description?.Trim(),
                    Price = request.Price,
                    ImageUrl = request.ImageUrl?.Trim(),
                    IsActive = request.IsActive,
                    CreatedAt = reader.GetDateTime(1)
                };
            }

            throw new InvalidOperationException("Không thể tạo sản phẩm.");
        }

        public async Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request)
        {
            ValidateProductRequest(request.Name, request.Price, request.CategoryId, request.ImageUrl);

            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sql = @"
                UPDATE products
                SET category_id = @categoryId,
                    name = @name,
                    brand = @brand,
                    description = @description,
                    price = @price,
                    image_url = @imageUrl,
                    status = @status
                WHERE product_id = @id
                RETURNING created_at, (SELECT name FROM categories WHERE category_id = @categoryId) AS category_name";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("categoryId", request.CategoryId);
            cmd.Parameters.AddWithValue("name", request.Name.Trim());
            cmd.Parameters.AddWithValue("brand", (object?)request.Brand?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("description", (object?)request.Description?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("price", request.Price);
            cmd.Parameters.AddWithValue("imageUrl", (object?)request.ImageUrl?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("status", request.IsActive ? "Active" : "Inactive");

            await using var reader = await ExecuteProductWriteAsync(cmd);
            if (await reader.ReadAsync())
            {
                return new ProductDto
                {
                    ProductId = id,
                    CategoryId = request.CategoryId,
                    CategoryName = reader.GetString(1),
                    Name = request.Name.Trim(),
                    Brand = request.Brand?.Trim(),
                    Description = request.Description?.Trim(),
                    Price = request.Price,
                    ImageUrl = request.ImageUrl?.Trim(),
                    IsActive = request.IsActive,
                    CreatedAt = reader.GetDateTime(0)
                };
            }

            return null;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            return await SetActiveAsync(id, false);
        }

        public async Task<bool> SetActiveAsync(int id, bool isActive)
        {
            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sql = "UPDATE products SET status = @status WHERE product_id = @id";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.Parameters.AddWithValue("status", isActive ? "Active" : "Inactive");

            int rows = await cmd.ExecuteNonQueryAsync();
            return rows > 0;
        }

        public async Task<List<CategoryOptionDto>> GetCategoriesAsync(int? includeCategoryId = null)
        {
            var list = new List<CategoryOptionDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();

            string sql = includeCategoryId.HasValue
                ? @"SELECT category_id, name, is_active
                    FROM categories
                    WHERE is_active = TRUE OR category_id = @includeCategoryId
                    ORDER BY name"
                : @"SELECT category_id, name, is_active
                    FROM categories
                    WHERE is_active = TRUE
                    ORDER BY name";

            await using var cmd = new NpgsqlCommand(sql, conn);
            if (includeCategoryId.HasValue)
                cmd.Parameters.AddWithValue("includeCategoryId", includeCategoryId.Value);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new CategoryOptionDto
                {
                    CategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    IsActive = reader.GetBoolean(2)
                });
            }
            return list;
        }

        private static async Task<NpgsqlDataReader> ExecuteProductWriteAsync(NpgsqlCommand command)
        {
            try
            {
                return await command.ExecuteReaderAsync();
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation &&
                                               ex.ConstraintName == "products_category_id_fkey")
            {
                throw new ArgumentException("Danh mục sản phẩm không tồn tại.", "categoryId", ex);
            }
        }

        private static void ValidateProductRequest(string name, decimal price, int categoryId, string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tên sản phẩm không được để trống.", nameof(name));
            if (name.Trim().Length > 200)
                throw new ArgumentException("Tên sản phẩm không được vượt quá 200 ký tự.", nameof(name));
            if (price <= 0)
                throw new ArgumentException("Giá bán phải lớn hơn 0.", nameof(price));
            if (price > 999_999_999_999m) // NUMERIC(12,0)
                throw new ArgumentException("Giá bán không được vượt quá 999.999.999.999 VND.", nameof(price));
            if (decimal.Truncate(price) != price)
                throw new ArgumentException("Giá bán phải là số nguyên VND.", nameof(price));
            if (categoryId <= 0)
                throw new ArgumentException("Danh mục sản phẩm không hợp lệ.", nameof(categoryId));
            if (!string.IsNullOrWhiteSpace(imageUrl) &&
                (!Uri.TryCreate(imageUrl.Trim(), UriKind.Absolute, out Uri? imageUri) ||
                 (imageUri.Scheme != Uri.UriSchemeHttp && imageUri.Scheme != Uri.UriSchemeHttps)))
                throw new ArgumentException("Đường dẫn ảnh phải là URL bắt đầu bằng http:// hoặc https://.", nameof(imageUrl));
        }

        private static ProductDto MapProductDto(NpgsqlDataReader reader)
        {
            return new ProductDto
            {
                ProductId = reader.GetInt32(0),
                CategoryId = reader.GetInt32(1),
                CategoryName = reader.GetString(2),
                Name = reader.GetString(3),
                Brand = reader.IsDBNull(4) ? null : reader.GetString(4),
                Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                Price = reader.GetDecimal(6),
                ImageUrl = reader.IsDBNull(7) ? null : reader.GetString(7),
                IsActive = string.Equals(reader.GetString(8), "Active", StringComparison.OrdinalIgnoreCase),
                CreatedAt = reader.GetDateTime(9)
            };
        }
    }
}
