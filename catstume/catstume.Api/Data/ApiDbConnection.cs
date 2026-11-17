using System;
using Npgsql;

namespace catstume.Api.Data
{
    /// <summary>
    /// Helper khởi tạo kết nối PostgreSQL riêng cho Backend Web API.
    /// Không phụ thuộc vào tầng UI hay Repository của WinUI client.
    /// </summary>
    public static class ApiDbConnection
    {
        public static string BuildConnectionString()
        {
            var host = Environment.GetEnvironmentVariable("DB_HOST") ?? "localhost";
            var portStr = Environment.GetEnvironmentVariable("DB_PORT");
            int port = int.TryParse(portStr, out int p) ? p : 5432;
            var db = Environment.GetEnvironmentVariable("DB_NAME") ?? "postgres";
            var user = Environment.GetEnvironmentVariable("DB_USER") ?? "postgres";
            var pass = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? "";
            var timeoutStr = Environment.GetEnvironmentVariable("DB_TIMEOUT");
            int timeout = int.TryParse(timeoutStr, out int t) ? Math.Max(t, 20) : 20;

            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = db,
                Username = user,
                Password = pass,
                Timeout = timeout,
                CommandTimeout = Math.Max(timeout, 30),
                SslMode = SslMode.Require
            };

            return builder.ConnectionString;
        }

        public static NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(BuildConnectionString());
        }
    }
}
