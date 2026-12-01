using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Core.DTOs.Products;
using catstume.Core.Enums;
using Npgsql;

namespace catstume.Api.Repositories
{
    public class VariantRepository : IVariantRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public VariantRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<ProductVariantDto>> GetByProductIdAsync(int productId)
        {
            var list = new List<ProductVariantDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sql = @"
                SELECT pv.variant_id, pv.product_id, pv.sku, pv.size, pv.color, pv.stock_qty,
                       p.name AS product_name, p.price
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE pv.product_id = @productId
                ORDER BY pv.variant_id ASC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", productId);
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapVariant(reader));
            }
            return list;
        }

        public async Task<ProductVariantDto?> GetByIdAsync(int variantId)
        {
            await using var conn = await _connectionFactory.OpenConnectionAsync();
            const string sql = @"
                SELECT pv.variant_id, pv.product_id, pv.sku, pv.size, pv.color, pv.stock_qty,
                       p.name AS product_name, p.price
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE pv.variant_id = @variantId";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("variantId", variantId);
            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapVariant(reader);
            }
            return null;
        }

        public async Task<ProductVariantDto> CreateAsync(int productId, CreateVariantRequest request)
        {
            ValidateVariant(request.Sku, request.Size, request.Color);

            await using var conn = await _connectionFactory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            const string productSql = "SELECT 1 FROM products WHERE product_id = @productId FOR KEY SHARE";
            await using (var cmdProduct = new NpgsqlCommand(productSql, conn, tx))
            {
                cmdProduct.Parameters.AddWithValue("productId", productId);
                if (await cmdProduct.ExecuteScalarAsync() is null)
                    throw new KeyNotFoundException($"Không tìm thấy sản phẩm mã {productId} để thêm biến thể.");
            }

            // 1. Check duplicate SKU
            const string checkSkuSql = "SELECT COUNT(*) FROM product_variants WHERE UPPER(sku) = UPPER(@sku)";
            await using (var cmdSku = new NpgsqlCommand(checkSkuSql, conn, tx))
            {
                cmdSku.Parameters.AddWithValue("sku", request.Sku.Trim());
                long count = Convert.ToInt64(await cmdSku.ExecuteScalarAsync());
                if (count > 0)
                    throw new InvalidOperationException($"Mã SKU '{request.Sku.Trim()}' đã tồn tại trong hệ thống.");
            }

            // 2. Check duplicate (product_id, size, color)
            const string checkComboSql = @"
                SELECT COUNT(*) FROM product_variants
                WHERE product_id = @productId AND UPPER(size) = UPPER(@size) AND UPPER(color) = UPPER(@color)";
            await using (var cmdCombo = new NpgsqlCommand(checkComboSql, conn, tx))
            {
                cmdCombo.Parameters.AddWithValue("productId", productId);
                cmdCombo.Parameters.AddWithValue("size", request.Size.Trim());
                cmdCombo.Parameters.AddWithValue("color", request.Color.Trim());
                long count = Convert.ToInt64(await cmdCombo.ExecuteScalarAsync());
                if (count > 0)
                    throw new InvalidOperationException($"Biến thể size '{request.Size.Trim()}', màu '{request.Color.Trim()}' đã tồn tại cho sản phẩm này.");
            }

            // 3. Insert variant with stock_qty = 0
            const string insertSql = @"
                INSERT INTO product_variants (product_id, sku, size, color, stock_qty)
                VALUES (@productId, @sku, @size, @color, 0)
                RETURNING variant_id, (SELECT name FROM products WHERE product_id = @productId),
                                      (SELECT price FROM products WHERE product_id = @productId)";

            await using var cmdInsert = new NpgsqlCommand(insertSql, conn, tx);
            cmdInsert.Parameters.AddWithValue("productId", productId);
            cmdInsert.Parameters.AddWithValue("sku", request.Sku.Trim());
            cmdInsert.Parameters.AddWithValue("size", request.Size.Trim());
            cmdInsert.Parameters.AddWithValue("color", request.Color.Trim());

            ProductVariantDto created;
            await using (var reader = await cmdInsert.ExecuteReaderAsync())
            {
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("Không thể tạo biến thể.");

                created = new ProductVariantDto
                {
                    VariantId = reader.GetInt32(0),
                    ProductId = productId,
                    Sku = request.Sku.Trim(),
                    Size = request.Size.Trim(),
                    Color = request.Color.Trim(),
                    StockQuantity = 0,
                    ProductName = reader.IsDBNull(1) ? null : reader.GetString(1),
                    Price = reader.IsDBNull(2) ? null : reader.GetDecimal(2)
                };
            }

            await tx.CommitAsync();
            return created;
        }

        public async Task<ProductVariantDto?> UpdateAsync(int productId, int variantId, UpdateVariantRequest request)
        {
            ValidateVariant(request.Sku, request.Size, request.Color);

            await using var conn = await _connectionFactory.OpenConnectionAsync();

            // 1. Check duplicate SKU on other variants
            const string checkSkuSql = "SELECT COUNT(*) FROM product_variants WHERE UPPER(sku) = UPPER(@sku) AND variant_id <> @variantId";
            await using (var cmdSku = new NpgsqlCommand(checkSkuSql, conn))
            {
                cmdSku.Parameters.AddWithValue("sku", request.Sku.Trim());
                cmdSku.Parameters.AddWithValue("variantId", variantId);
                long count = Convert.ToInt64(await cmdSku.ExecuteScalarAsync());
                if (count > 0)
                    throw new InvalidOperationException($"Mã SKU '{request.Sku.Trim()}' đã được dùng cho biến thể khác.");
            }

            // 2. Check duplicate (size, color) on same product
            const string checkComboSql = @"
                SELECT COUNT(*) FROM product_variants
                WHERE product_id = @productId AND UPPER(size) = UPPER(@size) AND UPPER(color) = UPPER(@color) AND variant_id <> @variantId";
            await using (var cmdCombo = new NpgsqlCommand(checkComboSql, conn))
            {
                cmdCombo.Parameters.AddWithValue("productId", productId);
                cmdCombo.Parameters.AddWithValue("size", request.Size.Trim());
                cmdCombo.Parameters.AddWithValue("color", request.Color.Trim());
                cmdCombo.Parameters.AddWithValue("variantId", variantId);
                long count = Convert.ToInt64(await cmdCombo.ExecuteScalarAsync());
                if (count > 0)
                    throw new InvalidOperationException($"Biến thể size '{request.Size.Trim()}', màu '{request.Color.Trim()}' đã tồn tại cho sản phẩm này.");
            }

            // 3. Update variant (stock is not modified here)
            const string updateSql = @"
                UPDATE product_variants
                SET sku = @sku, size = @size, color = @color
                WHERE variant_id = @variantId AND product_id = @productId
                RETURNING stock_qty, (SELECT name FROM products WHERE product_id = @productId),
                                     (SELECT price FROM products WHERE product_id = @productId)";

            await using var cmdUpdate = new NpgsqlCommand(updateSql, conn);
            cmdUpdate.Parameters.AddWithValue("productId", productId);
            cmdUpdate.Parameters.AddWithValue("variantId", variantId);
            cmdUpdate.Parameters.AddWithValue("sku", request.Sku.Trim());
            cmdUpdate.Parameters.AddWithValue("size", request.Size.Trim());
            cmdUpdate.Parameters.AddWithValue("color", request.Color.Trim());

            await using var reader = await cmdUpdate.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new ProductVariantDto
                {
                    VariantId = variantId,
                    ProductId = productId,
                    Sku = request.Sku.Trim(),
                    Size = request.Size.Trim(),
                    Color = request.Color.Trim(),
                    StockQuantity = reader.GetInt32(0),
                    ProductName = reader.IsDBNull(1) ? null : reader.GetString(1),
                    Price = reader.IsDBNull(2) ? null : reader.GetDecimal(2)
                };
            }

            return null;
        }

        public async Task<VariantDeleteResult> DeleteAsync(int productId, int variantId)
        {
            await using var conn = await _connectionFactory.OpenConnectionAsync();

            // Check if variant exists
            const string checkSql = "SELECT COUNT(*) FROM product_variants WHERE variant_id = @variantId AND product_id = @productId";
            await using (var cmdCheck = new NpgsqlCommand(checkSql, conn))
            {
                cmdCheck.Parameters.AddWithValue("variantId", variantId);
                cmdCheck.Parameters.AddWithValue("productId", productId);
                long exists = Convert.ToInt64(await cmdCheck.ExecuteScalarAsync());
                if (exists == 0) return VariantDeleteResult.NotFound;
            }

            // Check if in use in order_items or stock_movements
            const string inUseSql = @"
                SELECT (SELECT COUNT(*) FROM order_items WHERE variant_id = @variantId) +
                       (SELECT COUNT(*) FROM stock_movements WHERE variant_id = @variantId)";
            await using (var cmdInUse = new NpgsqlCommand(inUseSql, conn))
            {
                cmdInUse.Parameters.AddWithValue("variantId", variantId);
                long refCount = Convert.ToInt64(await cmdInUse.ExecuteScalarAsync());
                if (refCount > 0) return VariantDeleteResult.InUse;
            }

            // Safe to delete
            const string deleteSql = "DELETE FROM product_variants WHERE variant_id = @variantId AND product_id = @productId";
            await using (var cmdDelete = new NpgsqlCommand(deleteSql, conn))
            {
                cmdDelete.Parameters.AddWithValue("variantId", variantId);
                cmdDelete.Parameters.AddWithValue("productId", productId);
                int rows = await cmdDelete.ExecuteNonQueryAsync();
                return rows > 0 ? VariantDeleteResult.Deleted : VariantDeleteResult.NotFound;
            }
        }

        private static void ValidateVariant(string sku, string size, string color)
        {
            if (string.IsNullOrWhiteSpace(sku))
                throw new ArgumentException("Mã SKU không được để trống.", nameof(sku));
            if (sku.Trim().Length > 40)
                throw new ArgumentException("Mã SKU không được vượt quá 40 ký tự.", nameof(sku));
            if (string.IsNullOrWhiteSpace(size))
                throw new ArgumentException("Kích cỡ không được để trống.", nameof(size));
            if (size.Trim().Length > 10)
                throw new ArgumentException("Kích cỡ không được vượt quá 10 ký tự.", nameof(size));
            if (string.IsNullOrWhiteSpace(color))
                throw new ArgumentException("Màu sắc không được để trống.", nameof(color));
            if (color.Trim().Length > 30)
                throw new ArgumentException("Màu sắc không được vượt quá 30 ký tự.", nameof(color));
        }

        private static ProductVariantDto MapVariant(NpgsqlDataReader reader)
        {
            return new ProductVariantDto
            {
                VariantId = reader.GetInt32(0),
                ProductId = reader.GetInt32(1),
                Sku = reader.GetString(2),
                Size = reader.GetString(3),
                Color = reader.GetString(4),
                StockQuantity = reader.GetInt32(5),
                ProductName = reader.IsDBNull(6) ? null : reader.GetString(6),
                Price = reader.IsDBNull(7) ? null : reader.GetDecimal(7)
            };
        }
    }
}
