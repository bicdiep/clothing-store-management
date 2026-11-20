using System;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace catstume.Api.Data
{
    public interface IUserRepository
    {
        Task<UserRecord?> GetByUsernameAsync(string username, CancellationToken ct = default);
        Task<UserRecord?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task UpdateLastLoginAsync(Guid id, CancellationToken ct = default);
        Task UpdatePasswordAsync(Guid id, string newPasswordHash, CancellationToken ct = default);

        // U13 - Quản lý người dùng (chỉ Admin)
        Task<List<UserRecord>> SearchAsync(string? keyword, string? role, bool? isActive, CancellationToken ct = default);
        Task<UserRecord> InsertAsync(UserRecord user, CancellationToken ct = default);
        /// <summary>Trả về bản ghi sau khi cập nhật; null nếu không tồn tại.</summary>
        Task<UserRecord?> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default);
        /// <summary>Trả về bản ghi sau khi cập nhật; null nếu không tồn tại.</summary>
        Task<UserRecord?> SetRoleAsync(Guid id, string role, CancellationToken ct = default);
    }

    public class UserRepository : IUserRepository
    {
        private readonly IDatabaseConnectionFactory _connectionFactory;

        public UserRepository(IDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<UserRecord?> GetByUsernameAsync(string username, CancellationToken ct = default)
        {
            const string sql = @"
                SELECT id, username, full_name, email, password_hash, role, is_active, created_at, updated_at, last_login_at
                FROM users
                WHERE LOWER(username) = LOWER(@username)
                LIMIT 1;";

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("username", username.Trim());

            using var reader = await command.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                return MapUser(reader);
            }

            return null;
        }

        public async Task<UserRecord?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            const string sql = @"
                SELECT id, username, full_name, email, password_hash, role, is_active, created_at, updated_at, last_login_at
                FROM users
                WHERE id = @id
                LIMIT 1;";

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);

            using var reader = await command.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                return MapUser(reader);
            }

            return null;
        }

        public async Task UpdateLastLoginAsync(Guid id, CancellationToken ct = default)
        {
            const string sql = @"
                UPDATE users
                SET last_login_at = (NOW() AT TIME ZONE 'Asia/Ho_Chi_Minh')
                WHERE id = @id;";

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);

            await command.ExecuteNonQueryAsync(ct);
        }

        public async Task UpdatePasswordAsync(Guid id, string newPasswordHash, CancellationToken ct = default)
        {
            const string sql = @"
                UPDATE users
                SET password_hash = @password_hash,
                    updated_at = (NOW() AT TIME ZONE 'Asia/Ho_Chi_Minh')
                WHERE id = @id;";

            using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("password_hash", newPasswordHash);

            await command.ExecuteNonQueryAsync(ct);
        }

        private const string SelectColumns =
            "id, username, full_name, email, password_hash, role, is_active, created_at, updated_at, last_login_at";

        public async Task<List<UserRecord>> SearchAsync(string? keyword, string? role, bool? isActive, CancellationToken ct = default)
        {
            keyword = (keyword ?? "").Trim();
            var where = new List<string>();
            await using var command = new NpgsqlCommand();

            if (keyword.Length > 0)
            {
                // Escape ký tự đặc biệt của LIKE để "%" hay "_" không bị hiểu sai
                string pattern = "%" + keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
                command.Parameters.AddWithValue("kw", pattern);
                where.Add("(username ILIKE @kw OR full_name ILIKE @kw OR email ILIKE @kw)");
            }
            if (!string.IsNullOrEmpty(role))
            {
                where.Add("role = @role");
                command.Parameters.AddWithValue("role", role);
            }
            if (isActive.HasValue)
            {
                where.Add("is_active = @active");
                command.Parameters.AddWithValue("active", isActive.Value);
            }

            string sql = $"SELECT {SelectColumns} FROM users";
            if (where.Count > 0) sql += " WHERE " + string.Join(" AND ", where);
            sql += " ORDER BY created_at, username";

            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);
            command.Connection = connection;
            command.CommandText = sql;

            var list = new List<UserRecord>();
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) list.Add(MapUser(reader));
            return list;
        }

        public async Task<UserRecord> InsertAsync(UserRecord user, CancellationToken ct = default)
        {
            string sql = $@"
                INSERT INTO users (username, full_name, email, password_hash, role, is_active)
                VALUES (@username, @full_name, @email, @password_hash, @role, TRUE)
                RETURNING {SelectColumns};";

            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);

            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("username", user.Username);
            command.Parameters.AddWithValue("full_name", user.FullName);
            command.Parameters.AddWithValue("email", (object?)user.Email ?? DBNull.Value);
            command.Parameters.AddWithValue("password_hash", user.PasswordHash);
            command.Parameters.AddWithValue("role", user.Role);

            await using var reader = await command.ExecuteReaderAsync(ct);
            await reader.ReadAsync(ct);
            return MapUser(reader);
        }

        public Task<UserRecord?> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
            => UpdateReturningAsync("is_active = @value", id, isActive, ct);

        public Task<UserRecord?> SetRoleAsync(Guid id, string role, CancellationToken ct = default)
            => UpdateReturningAsync("role = @value", id, role, ct);

        /// <summary>UPDATE một cột rồi trả lại bản ghi mới (updated_at do trigger tự cập nhật).</summary>
        private async Task<UserRecord?> UpdateReturningAsync(string setClause, Guid id, object value, CancellationToken ct)
        {
            string sql = $"UPDATE users SET {setClause} WHERE id = @id RETURNING {SelectColumns};";

            await using var connection = _connectionFactory.CreateConnection();
            await connection.OpenAsync(ct);

            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("value", value);

            await using var reader = await command.ExecuteReaderAsync(ct);
            return await reader.ReadAsync(ct) ? MapUser(reader) : null;
        }

        private static UserRecord MapUser(NpgsqlDataReader reader)
        {
            return new UserRecord
            {
                Id = reader.GetGuid(reader.GetOrdinal("id")),
                Username = reader.GetString(reader.GetOrdinal("username")),
                FullName = reader.GetString(reader.GetOrdinal("full_name")),
                Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
                Role = reader.GetString(reader.GetOrdinal("role")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("is_active")),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at")),
                UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at")),
                LastLoginAt = reader.IsDBNull(reader.GetOrdinal("last_login_at")) ? null : reader.GetDateTime(reader.GetOrdinal("last_login_at"))
            };
        }
    }
}
