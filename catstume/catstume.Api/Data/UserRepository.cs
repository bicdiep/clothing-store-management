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
