using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using Npgsql;

namespace catstume.Core
{
    /// <summary>
    /// Tạo kết nối PostgreSQL (Supabase) dùng chung cho cả nhóm.
    /// Mọi module (Sản phẩm, Khách hàng, Đơn hàng...) lấy kết nối qua Database.CreateConnection().
    /// </summary>
    public static class Database
    {
        /// <summary>Ghép chuỗi kết nối từ cấu hình (không ghi cứng mật khẩu trong code).</summary>
        public static string BuildConnectionString()
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host     = AppConfig.GetRequired("DB_HOST"),
                Port     = int.TryParse(AppConfig.Get("DB_PORT"), out int port) ? port : 5432,
                Database = AppConfig.GetRequired("DB_NAME"),
                Username = AppConfig.GetRequired("DB_USER"),
                Password = AppConfig.GetRequired("DB_PASSWORD"),
                Timeout  = int.TryParse(AppConfig.Get("DB_TIMEOUT"), out int timeout) ? timeout : 5,

                // Supabase yêu cầu SSL
                SslMode = SslMode.Require
            };

            return builder.ConnectionString;
        }

        /// <summary>Tạo một kết nối mới (chưa mở). Nhớ dùng "using" và gọi Open/OpenAsync.</summary>
        public static NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(BuildConnectionString());
        }

        /// <summary>
        /// Thử kết nối tới database.
        /// Trả về (true, thông báo) nếu thành công, (false, thông báo lỗi tiếng Việt) nếu thất bại.
        /// </summary>
        public static async Task<(bool Ok, string Message)> TestConnectionAsync()
        {
            try
            {
                using NpgsqlConnection connection = CreateConnection();
                await connection.OpenAsync();
                return (true, "Kết nối cơ sở dữ liệu thành công.");
            }
            catch (InvalidOperationException ex)
            {
                // Thiếu cấu hình trong .env
                return (false, ex.Message);
            }
            catch (PostgresException ex)
            {
                // Lỗi do PostgreSQL server trả về (sai mật khẩu, sai tên database...)
                return (false, ToUserMessage(ex));
            }
            catch (NpgsqlException ex)
            {
                // Lỗi kết nối mạng, timeout, DNS...
                return (false, ToUserMessage(ex));
            }
            catch (Exception ex)
            {
                return (false, "Đã xảy ra lỗi không mong muốn khi kết nối cơ sở dữ liệu: " + ex.Message);
            }
        }

        /// <summary>
        /// Đổi lỗi PostgreSQL server thành thông báo dễ hiểu cho người dùng.
        /// Các module khác cũng có thể dùng hàm này khi bắt PostgresException.
        /// Lưu ý: không đưa chuỗi kết nối hay mật khẩu vào thông báo.
        /// </summary>
        public static string ToUserMessage(PostgresException ex)
        {
            // SqlState theo chuẩn PostgreSQL:
            // https://www.postgresql.org/docs/current/errcodes-appendix.html
            switch (ex.SqlState)
            {
                case "28P01": // invalid_password
                case "28000": // invalid_authorization_specification
                    return "Sai tên đăng nhập hoặc mật khẩu. Hãy kiểm tra DB_USER và DB_PASSWORD trong file .env.";
                case "3D000": // invalid_catalog_name (database không tồn tại)
                    return "Không tìm thấy database. Hãy kiểm tra DB_NAME trong file .env.";
                case "3F000": // invalid_schema_name
                    return "Schema không tồn tại trên database. Hãy kiểm tra cấu hình Supabase.";
                case "42501": // insufficient_privilege
                    return "Tài khoản không có quyền truy cập. Hãy kiểm tra phân quyền trên Supabase.";
                case "42P01": // undefined_table
                    return "Bảng chưa được tạo. Hãy chạy file database/schema.sql trên Supabase SQL Editor.";
                case "53300": // too_many_connections
                    return "Database đã đạt giới hạn kết nối. Hãy thử lại sau hoặc đóng các kết nối cũ.";
                default:
                    return $"Lỗi cơ sở dữ liệu (mã {ex.SqlState}): {ex.MessageText}";
            }
        }

        /// <summary>
        /// Đổi lỗi kết nối mạng / timeout thành thông báo dễ hiểu.
        /// Các module khác cũng có thể dùng hàm này khi bắt NpgsqlException.
        /// </summary>
        public static string ToUserMessage(NpgsqlException ex)
        {
            // Nếu lỗi gốc là PostgresException, dùng hàm phía trên
            if (ex is PostgresException pgEx)
                return ToUserMessage(pgEx);

            // Lỗi kết nối mạng
            if (ex.InnerException is SocketException socketEx)
            {
                return socketEx.SocketErrorCode switch
                {
                    SocketError.HostNotFound =>
                        "Không tìm thấy máy chủ database. Hãy kiểm tra DB_HOST trong file .env.",
                    SocketError.ConnectionRefused =>
                        "Máy chủ từ chối kết nối. Hãy kiểm tra DB_HOST và DB_PORT trong file .env.",
                    SocketError.TimedOut =>
                        "Hết thời gian chờ kết nối. Hãy kiểm tra mạng Internet hoặc tăng DB_TIMEOUT.",
                    _ =>
                        $"Lỗi mạng ({socketEx.SocketErrorCode}): {socketEx.Message}"
                };
            }

            // Lỗi timeout chung của Npgsql
            if (ex.InnerException is TimeoutException)
                return "Hết thời gian chờ kết nối. Hãy kiểm tra mạng Internet hoặc tăng DB_TIMEOUT.";

            return "Không kết nối được cơ sở dữ liệu: " + ex.Message;
        }
    }
}
