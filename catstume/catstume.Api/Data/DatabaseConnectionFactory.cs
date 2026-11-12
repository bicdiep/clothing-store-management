using System;
using System.Data.Common;
using catstume.Api.Configuration;
using Npgsql;

namespace catstume.Api.Data
{
    public interface IDatabaseConnectionFactory
    {
        NpgsqlConnection CreateConnection();
        string ConnectionString { get; }
    }

    public class DatabaseConnectionFactory : IDatabaseConnectionFactory
    {
        private readonly string _connectionString;

        public string ConnectionString => _connectionString;

        public DatabaseConnectionFactory()
        {
            EnvLoader.Load();
            _connectionString = ResolveConnectionString();
        }

        public DatabaseConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(_connectionString);
        }

        private static string ResolveConnectionString()
        {
            // 1. Ưu tiên biến DB_CONNECTION_STRING nếu có
            string? connStr = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(connStr))
            {
                return connStr.Trim();
            }

            // 2. Tự động ghép từ các biến DB_HOST, DB_USER, DB_PASSWORD, DB_NAME...
            string host = Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost";
            string portStr = Environment.GetEnvironmentVariable("DB_PORT") ?? "5432";
            int port = int.TryParse(portStr, out int p) ? p : 5432;
            string dbName = Environment.GetEnvironmentVariable("DB_NAME") ?? "postgres";
            string user = Environment.GetEnvironmentVariable("DB_USER") ?? "postgres";
            string password = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? "";
            string timeoutStr = Environment.GetEnvironmentVariable("DB_TIMEOUT") ?? "10";
            int timeout = int.TryParse(timeoutStr, out int t) ? t : 10;

            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = dbName,
                Username = user,
                Password = password,
                Timeout = timeout,
                SslMode = SslMode.Require
            };

            return builder.ConnectionString;
        }
    }
}
