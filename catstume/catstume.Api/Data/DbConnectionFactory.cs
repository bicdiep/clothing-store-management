using System;
using System.Threading.Tasks;
using Npgsql;

namespace catstume.Api.Data
{
    public class DbConnectionFactory : IDbConnectionFactory
    {
        private readonly string _connectionString;

        public DbConnectionFactory()
        {
            _connectionString = BuildConnectionString();
        }

        public DbConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(_connectionString);
        }

        public async Task<NpgsqlConnection> OpenConnectionAsync()
        {
            var conn = CreateConnection();
            await conn.OpenAsync();
            return conn;
        }

        public static string BuildConnectionString()
        {
            string? connStr = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(connStr))
            {
                return connStr;
            }

            string host = Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost";
            int port = int.TryParse(Environment.GetEnvironmentVariable("DB_PORT"), out int p) ? p : 5432;
            string db = Environment.GetEnvironmentVariable("DB_NAME") ?? "postgres";
            string user = Environment.GetEnvironmentVariable("DB_USER") ?? "postgres";
            string pass = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? string.Empty;

            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = db,
                Username = user,
                Password = pass,
                SslMode = SslMode.Prefer,
                Timeout = 15
            };

            return builder.ConnectionString;
        }
    }
}
