using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Core.DTOs.Customers;
using Npgsql;

namespace catstume.Api.Repositories
{
    /// <summary>Truy cập bảng customers (và đọc orders cho lịch sử mua) ở phía server. Chỉ làm việc với DB.</summary>
    public class CustomerRepository : ICustomerRepository
    {
        private readonly IDbConnectionFactory _factory;

        public CustomerRepository(IDbConnectionFactory factory) => _factory = factory;

        private const string SelectColumns =
            "customer_id, full_name, phone, email, address, created_at, is_active";

        private static CustomerDto Map(NpgsqlDataReader r) => new CustomerDto
        {
            CustomerId = r.GetInt32(0),
            FullName = r.GetString(1),
            Phone = r.GetString(2),
            Email = r.IsDBNull(3) ? "" : r.GetString(3),
            Address = r.IsDBNull(4) ? "" : r.GetString(4),
            CreatedAt = r.GetDateTime(5),
            IsActive = r.GetBoolean(6)
        };

        public async Task<List<CustomerDto>> SearchAsync(string? keyword, bool? isActive, int? limit, CancellationToken ct = default)
        {
            keyword = (keyword ?? "").Trim();
            var where = new List<string>();
            await using var cmd = new NpgsqlCommand();

            if (keyword.Length > 0)
            {
                // Escape ký tự đặc biệt của LIKE để "%" hay "_" không bị hiểu sai
                string pattern = "%" + keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                cmd.Parameters.AddWithValue("kw", pattern);

                string cond = "full_name ILIKE @kw OR phone LIKE @kw";
                if (int.TryParse(keyword, out int id))
                {
                    cond += " OR customer_id = @id";
                    cmd.Parameters.AddWithValue("id", id);
                }
                where.Add("(" + cond + ")");
            }

            if (isActive.HasValue)
            {
                where.Add("is_active = @active");
                cmd.Parameters.AddWithValue("active", isActive.Value);
            }

            string sql = $"SELECT {SelectColumns} FROM customers";
            if (where.Count > 0) sql += " WHERE " + string.Join(" AND ", where);
            sql += " ORDER BY customer_id DESC";
            if (limit.HasValue)
            {
                sql += " LIMIT @limit";
                cmd.Parameters.AddWithValue("limit", limit.Value);
            }

            var list = new List<CustomerDto>();
            await using var conn = await _factory.OpenConnectionAsync();
            cmd.Connection = conn;
            cmd.CommandText = sql;
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct)) list.Add(Map(r));
            return list;
        }

        public async Task<CustomerDto?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                $"SELECT {SelectColumns} FROM customers WHERE customer_id = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? Map(r) : null;
        }

        public async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM customers WHERE customer_id = @id)", conn);
            cmd.Parameters.AddWithValue("id", id);
            return (bool)(await cmd.ExecuteScalarAsync(ct))!;
        }

        /// <summary>Thêm khách và trả về dòng vừa tạo trong cùng 1 câu lệnh (INSERT ... RETURNING).</summary>
        public async Task<CustomerDto> InsertAsync(CustomerDto c, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                $@"INSERT INTO customers (full_name, phone, email, address, is_active)
                   VALUES (@name, @phone, @email, @address, @active)
                   RETURNING {SelectColumns}", conn);
            AddFields(cmd, c);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            return Map(r);
        }

        /// <summary>Sửa khách và trả về dòng sau khi sửa (UPDATE ... RETURNING); null nếu không có khách này.</summary>
        public async Task<CustomerDto?> UpdateAsync(CustomerDto c, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                $@"UPDATE customers
                   SET full_name = @name, phone = @phone, email = @email,
                       address = @address, is_active = @active
                   WHERE customer_id = @id
                   RETURNING {SelectColumns}", conn);
            AddFields(cmd, c);
            cmd.Parameters.AddWithValue("id", c.CustomerId);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            return await r.ReadAsync(ct) ? Map(r) : null;
        }

        public async Task<bool?> DeleteOrDeactivateAsync(int id, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var tx = await conn.BeginTransactionAsync(ct);

            // Khóa dòng khách để "kiểm tra đơn + xóa/ngưng" là một bước nguyên tử
            await using (var lockCmd = new NpgsqlCommand(
                "SELECT 1 FROM customers WHERE customer_id = @id FOR UPDATE", conn, tx))
            {
                lockCmd.Parameters.AddWithValue("id", id);
                if (await lockCmd.ExecuteScalarAsync(ct) == null) return null;
            }

            bool hasOrders;
            await using (var chk = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM orders WHERE customer_id = @id)", conn, tx))
            {
                chk.Parameters.AddWithValue("id", id);
                hasOrders = (bool)(await chk.ExecuteScalarAsync(ct))!;
            }

            string sql = hasOrders
                ? "UPDATE customers SET is_active = FALSE WHERE customer_id = @id"
                : "DELETE FROM customers WHERE customer_id = @id";
            await using (var cmd = new NpgsqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("id", id);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            await tx.CommitAsync(ct);
            return !hasOrders; // true = đã xóa hẳn
        }

        public async Task<List<CustomerOrderDto>> GetOrdersAsync(int customerId, Guid? createdBy, CancellationToken ct = default)
        {
            var list = new List<CustomerOrderDto>();
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                $@"SELECT o.order_id, o.order_date, o.status, o.payment_method, o.total_amount, o.note,
                          COALESCE((SELECT SUM(i.quantity) FROM order_items i WHERE i.order_id = o.order_id), 0)
                   FROM orders o
                   WHERE o.customer_id = @id{CreatedByFilter("o.", createdBy)}
                   ORDER BY o.order_date DESC, o.order_id DESC", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            AddCreatedBy(cmd, createdBy);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                list.Add(new CustomerOrderDto
                {
                    OrderId = r.GetInt32(0),
                    OrderDate = r.GetDateTime(1),
                    Status = r.GetString(2),
                    PaymentMethod = r.GetString(3),
                    TotalAmount = r.GetDecimal(4),
                    Note = r.IsDBNull(5) ? "" : r.GetString(5),
                    ItemCount = Convert.ToInt32(r.GetValue(6))
                });
            }
            return list;
        }

        public async Task<CustomerSpendingDto> GetSpendingAsync(int customerId, Guid? createdBy, CancellationToken ct = default)
        {
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(
                $@"SELECT COALESCE(SUM(total_amount) FILTER (WHERE status <> 'Cancelled'), 0),
                          COUNT(*) FILTER (WHERE status <> 'Cancelled'),
                          COUNT(*) FILTER (WHERE status = 'Cancelled'),
                          MAX(order_date) FILTER (WHERE status <> 'Cancelled')
                   FROM orders WHERE customer_id = @id{CreatedByFilter("", createdBy)}", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            AddCreatedBy(cmd, createdBy);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            await r.ReadAsync(ct);
            return new CustomerSpendingDto
            {
                TotalSpent = r.GetDecimal(0),
                ValidOrderCount = Convert.ToInt32(r.GetValue(1)),
                CancelledOrderCount = Convert.ToInt32(r.GetValue(2)),
                LastOrderDate = r.IsDBNull(3) ? null : r.GetDateTime(3)
            };
        }

        /// <summary>Sales chỉ thấy đơn do mình lập: thêm điều kiện created_by khi có bộ lọc (giá trị vẫn truyền qua tham số).</summary>
        private static string CreatedByFilter(string alias, Guid? createdBy)
            => createdBy.HasValue ? $" AND {alias}created_by = @createdBy" : "";

        private static void AddCreatedBy(NpgsqlCommand cmd, Guid? createdBy)
        {
            if (createdBy.HasValue) cmd.Parameters.AddWithValue("createdBy", createdBy.Value);
        }

        private static void AddFields(NpgsqlCommand cmd, CustomerDto c)
        {
            cmd.Parameters.AddWithValue("name", c.FullName);
            cmd.Parameters.AddWithValue("phone", c.Phone);
            cmd.Parameters.AddWithValue("email", string.IsNullOrEmpty(c.Email) ? DBNull.Value : c.Email);
            cmd.Parameters.AddWithValue("address", string.IsNullOrEmpty(c.Address) ? DBNull.Value : c.Address);
            cmd.Parameters.AddWithValue("active", c.IsActive);
        }
    }
}
