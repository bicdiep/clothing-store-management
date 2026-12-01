using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Api.Services;
using catstume.Core.DTOs.Inventory;
using Npgsql;

namespace catstume.Api.Repositories
{
    public class InventoryRepository : IInventoryRepository, IInventoryTransactionService
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public InventoryRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<InventoryItemDto>> GetItemsAsync(string? keyword = null)
        {
            var list = new List<InventoryItemDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();

            var sql = new StringBuilder(@"
                SELECT pv.variant_id, pv.product_id, p.name AS product_name, pv.sku,
                       pv.size, pv.color, p.price, pv.stock_qty, p.status, p.image_url
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE 1 = 1");

            await using var cmd = new NpgsqlCommand { Connection = conn };
            string trimmed = (keyword ?? string.Empty).Trim();
            if (trimmed.Length > 0)
            {
                sql.Append(" AND (p.name ILIKE @pattern OR pv.sku ILIKE @pattern OR pv.size ILIKE @pattern OR pv.color ILIKE @pattern)");
                cmd.Parameters.AddWithValue("pattern", $"%{trimmed}%");
            }

            sql.Append(" ORDER BY p.product_id DESC, pv.variant_id ASC");
            cmd.CommandText = sql.ToString();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapInventoryItem(reader));
            }
            return list;
        }

        public async Task<List<InventoryItemDto>> GetLowStockAsync(int threshold = 10)
        {
            if (threshold < 0)
                throw new ArgumentOutOfRangeException(nameof(threshold), "Ngưỡng tồn không được âm.");

            var list = new List<InventoryItemDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();

            const string sql = @"
                SELECT pv.variant_id, pv.product_id, p.name AS product_name, pv.sku,
                       pv.size, pv.color, p.price, pv.stock_qty, p.status, p.image_url
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE p.status = 'Active' AND pv.stock_qty <= @threshold
                ORDER BY pv.stock_qty ASC, pv.variant_id ASC";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("threshold", threshold);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapInventoryItem(reader));
            }
            return list;
        }

        public async Task<int> ReceiveStockAsync(int variantId, int quantity, string? note)
        {
            if (variantId <= 0)
                throw new ArgumentOutOfRangeException(nameof(variantId), "Mã biến thể không hợp lệ.");
            if (quantity <= 0)
                throw new ArgumentException("Số lượng nhập phải lớn hơn 0.", nameof(quantity));
            note = NormalizeMovementNote(note);

            await using var conn = await _connectionFactory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            int currentStock = await GetStockForUpdateAsync(conn, tx, variantId);
            if (quantity > int.MaxValue - currentStock)
                throw new ArgumentException("Tồn kho sau khi nhập không được vượt quá 2.147.483.647.", nameof(quantity));

            const string updateSql = @"
                UPDATE product_variants
                SET stock_qty = @newStock
                WHERE variant_id = @variantId";

            int newStock = currentStock + quantity;
            await using var cmdUpdate = new NpgsqlCommand(updateSql, conn, tx);
            cmdUpdate.Parameters.AddWithValue("variantId", variantId);
            cmdUpdate.Parameters.AddWithValue("newStock", newStock);
            await cmdUpdate.ExecuteNonQueryAsync();

            const string movementSql = @"
                INSERT INTO stock_movements (variant_id, change_qty, reason, note)
                VALUES (@variantId, @quantity, 'Import', @note)";

            await using var cmdMovement = new NpgsqlCommand(movementSql, conn, tx);
            cmdMovement.Parameters.AddWithValue("variantId", variantId);
            cmdMovement.Parameters.AddWithValue("quantity", quantity);
            cmdMovement.Parameters.AddWithValue("note", (object?)note ?? DBNull.Value);
            await cmdMovement.ExecuteNonQueryAsync();

            await tx.CommitAsync();
            return newStock;
        }

        public async Task<int> AdjustStockAsync(int variantId, int targetStock, string? note)
        {
            if (variantId <= 0)
                throw new ArgumentOutOfRangeException(nameof(variantId), "Mã biến thể không hợp lệ.");
            if (targetStock < 0)
                throw new ArgumentException("Số lượng tồn kho thực tế không được âm.", nameof(targetStock));
            note = NormalizeMovementNote(note);

            await using var conn = await _connectionFactory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync();

            int currentStock = await GetStockForUpdateAsync(conn, tx, variantId);
            int diff = targetStock - currentStock;

            if (diff != 0)
            {
                const string updateSql = "UPDATE product_variants SET stock_qty = @targetStock WHERE variant_id = @variantId";
                await using var cmdUpdate = new NpgsqlCommand(updateSql, conn, tx);
                cmdUpdate.Parameters.AddWithValue("variantId", variantId);
                cmdUpdate.Parameters.AddWithValue("targetStock", targetStock);
                await cmdUpdate.ExecuteNonQueryAsync();

                const string movementSql = @"
                    INSERT INTO stock_movements (variant_id, change_qty, reason, note)
                    VALUES (@variantId, @diff, 'Adjustment', @note)";
                await using var cmdMovement = new NpgsqlCommand(movementSql, conn, tx);
                cmdMovement.Parameters.AddWithValue("variantId", variantId);
                cmdMovement.Parameters.AddWithValue("diff", diff);
                cmdMovement.Parameters.AddWithValue("note", (object?)note ?? DBNull.Value);
                await cmdMovement.ExecuteNonQueryAsync();
            }

            await tx.CommitAsync();
            return targetStock;
        }

        private static async Task<int> GetStockForUpdateAsync(NpgsqlConnection conn, NpgsqlTransaction tx, int variantId)
        {
            const string sql = "SELECT stock_qty FROM product_variants WHERE variant_id = @variantId FOR UPDATE";
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("variantId", variantId);

            return await cmd.ExecuteScalarAsync() is int stock
                ? stock
                : throw new KeyNotFoundException($"Không tìm thấy biến thể mã {variantId}.");
        }

        private static string? NormalizeMovementNote(string? note)
        {
            string? trimmed = note?.Trim();
            if (trimmed is not null && trimmed.EnumerateRunes().Count() > 300)
                throw new ArgumentException("Ghi chú tồn kho không được vượt quá 300 ký tự.", nameof(note));

            return trimmed;
        }

        public async Task<List<StockMovementDto>> GetMovementsAsync(int? variantId = null, int limit = 100)
        {
            if (limit <= 0) limit = 100;
            if (limit > 500) limit = 500;

            var list = new List<StockMovementDto>();
            await using var conn = await _connectionFactory.OpenConnectionAsync();

            var sql = new StringBuilder(@"
                SELECT sm.movement_id, sm.variant_id, p.name AS product_name, pv.sku,
                       pv.size, pv.color, sm.order_id, sm.change_qty, sm.reason, sm.note, sm.created_at
                FROM stock_movements sm
                JOIN product_variants pv ON pv.variant_id = sm.variant_id
                JOIN products p ON p.product_id = pv.product_id
                WHERE 1 = 1");

            await using var cmd = new NpgsqlCommand { Connection = conn };
            if (variantId.HasValue && variantId.Value > 0)
            {
                sql.Append(" AND sm.variant_id = @variantId");
                cmd.Parameters.AddWithValue("variantId", variantId.Value);
            }

            sql.Append(" ORDER BY sm.movement_id DESC LIMIT @limit");
            cmd.Parameters.AddWithValue("limit", limit);
            cmd.CommandText = sql.ToString();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new StockMovementDto
                {
                    MovementId = reader.GetInt32(0),
                    VariantId = reader.GetInt32(1),
                    ProductName = reader.GetString(2),
                    Sku = reader.GetString(3),
                    Size = reader.GetString(4),
                    Color = reader.GetString(5),
                    OrderId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                    ChangeQuantity = reader.GetInt32(7),
                    Reason = reader.GetString(8),
                    Note = reader.IsDBNull(9) ? null : reader.GetString(9),
                    CreatedAt = reader.GetDateTime(10)
                });
            }
            return list;
        }

        #region Transaction-sharing methods for Orders (Thư - T16, T17)

        public async Task<int> DeductStockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId)
        {
            return await DeductStockInTransactionAsync(connection, transaction, variantId, quantity, orderId);
        }

        public async Task<int> RestoreStockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId)
        {
            return await RestoreStockInTransactionAsync(connection, transaction, variantId, quantity, orderId);
        }

        public async Task<int> DeductStockInTransactionAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId)
        {
            ValidateTransactionArgs(connection, transaction, variantId, quantity, orderId);

            const string updateSql = @"
                UPDATE product_variants pv
                SET stock_qty = pv.stock_qty - @quantity
                FROM products p
                WHERE pv.variant_id = @variantId
                  AND pv.product_id = p.product_id
                  AND p.status = 'Active'
                  AND pv.stock_qty >= @quantity
                RETURNING pv.stock_qty";

            await using var cmd = new NpgsqlCommand(updateSql, connection, transaction);
            cmd.Parameters.AddWithValue("variantId", variantId);
            cmd.Parameters.AddWithValue("quantity", quantity);

            object? result = await cmd.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
            {
                throw await BuildStockDeductExceptionAsync(connection, transaction, variantId, quantity);
            }

            int remainingStock = Convert.ToInt32(result);

            const string movementSql = @"
                INSERT INTO stock_movements (variant_id, order_id, change_qty, reason, note)
                VALUES (@variantId, @orderId, -@quantity, 'Sale', 'Xuất kho khi tạo đơn hàng')";

            await using var cmdMovement = new NpgsqlCommand(movementSql, connection, transaction);
            cmdMovement.Parameters.AddWithValue("variantId", variantId);
            cmdMovement.Parameters.AddWithValue("orderId", orderId);
            cmdMovement.Parameters.AddWithValue("quantity", quantity);
            await cmdMovement.ExecuteNonQueryAsync();

            return remainingStock;
        }

        public async Task<int> RestoreStockInTransactionAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId)
        {
            ValidateTransactionArgs(connection, transaction, variantId, quantity, orderId);

            const string updateSql = @"
                UPDATE product_variants
                SET stock_qty = stock_qty + @quantity
                WHERE variant_id = @variantId
                RETURNING stock_qty";

            await using var cmd = new NpgsqlCommand(updateSql, connection, transaction);
            cmd.Parameters.AddWithValue("variantId", variantId);
            cmd.Parameters.AddWithValue("quantity", quantity);

            object? result = await cmd.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
            {
                throw new InvalidOperationException($"Không tìm thấy biến thể mã {variantId} để hoàn kho.");
            }

            int remainingStock = Convert.ToInt32(result);

            const string movementSql = @"
                INSERT INTO stock_movements (variant_id, order_id, change_qty, reason, note)
                VALUES (@variantId, @orderId, @quantity, 'CancelOrder', 'Hoàn kho khi hủy đơn hàng')";

            await using var cmdMovement = new NpgsqlCommand(movementSql, connection, transaction);
            cmdMovement.Parameters.AddWithValue("variantId", variantId);
            cmdMovement.Parameters.AddWithValue("orderId", orderId);
            cmdMovement.Parameters.AddWithValue("quantity", quantity);
            await cmdMovement.ExecuteNonQueryAsync();

            return remainingStock;
        }

        private static void ValidateTransactionArgs(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(transaction);
            if (connection.State != System.Data.ConnectionState.Open)
                throw new InvalidOperationException("Connection phải được mở trước khi cập nhật tồn kho.");
            if (variantId <= 0)
                throw new ArgumentOutOfRangeException(nameof(variantId), "Mã biến thể phải lớn hơn 0.");
            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(nameof(quantity), "Số lượng thay đổi phải lớn hơn 0.");
            if (orderId <= 0)
                throw new ArgumentOutOfRangeException(nameof(orderId), "Mã đơn hàng phải lớn hơn 0.");
        }

        private static async Task<Exception> BuildStockDeductExceptionAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int requestedQuantity)
        {
            const string checkSql = @"
                SELECT pv.stock_qty, p.status
                FROM product_variants pv
                JOIN products p ON p.product_id = pv.product_id
                WHERE pv.variant_id = @variantId";

            await using var cmd = new NpgsqlCommand(checkSql, connection, transaction);
            cmd.Parameters.AddWithValue("variantId", variantId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return new InvalidOperationException($"Không tìm thấy biến thể mã {variantId}.");

            int available = reader.GetInt32(0);
            string status = reader.GetString(1);
            if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                return new InvalidOperationException("Sản phẩm đã ngưng bán, không thể tạo đơn hàng.");

            return new InvalidOperationException($"Số lượng sản phẩm trong kho không đủ (chỉ còn {available} sản phẩm, yêu cầu {requestedQuantity}).");
        }

        #endregion

        private static InventoryItemDto MapInventoryItem(NpgsqlDataReader reader)
        {
            return new InventoryItemDto
            {
                VariantId = reader.GetInt32(0),
                ProductId = reader.GetInt32(1),
                ProductName = reader.GetString(2),
                Sku = reader.GetString(3),
                Size = reader.GetString(4),
                Color = reader.GetString(5),
                Price = reader.GetDecimal(6),
                StockQuantity = reader.GetInt32(7),
                IsActive = string.Equals(reader.GetString(8), "Active", StringComparison.OrdinalIgnoreCase),
                ImageUrl = reader.IsDBNull(9) ? null : reader.GetString(9)
            };
        }
    }
}
