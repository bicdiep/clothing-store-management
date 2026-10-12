using System;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

// Đổi "ClothingStore" cho khớp với namespace gốc của project nhóm bạn.
namespace catstume.Core
{
    /// <summary>
    /// Tạo kết nối SQL Server dùng chung cho cả nhóm.
    /// Mọi module (Sản phẩm, Khách hàng, Đơn hàng...) lấy kết nối qua Database.CreateConnection().
    /// </summary>
    public static class Database
    {
        /// <summary>Ghép chuỗi kết nối từ cấu hình (không ghi cứng mật khẩu trong code).</summary>
        public static string BuildConnectionString()
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource = AppConfig.GetRequired("DB_SERVER"),
                InitialCatalog = AppConfig.GetRequired("DB_NAME"),
                ConnectTimeout = int.TryParse(AppConfig.Get("DB_TIMEOUT"), out int timeout) ? timeout : 5,
                TrustServerCertificate = true
            };

            string auth = (AppConfig.Get("DB_AUTH") ?? "windows").ToLowerInvariant();
            if (auth == "sql")
            {
                builder.UserID = AppConfig.GetRequired("DB_USER");
                builder.Password = AppConfig.GetRequired("DB_PASSWORD");
            }
            else
            {
                builder.IntegratedSecurity = true;
            }

            return builder.ConnectionString;
        }

        /// <summary>Tạo một kết nối mới (chưa mở). Nhớ dùng "using" và gọi Open/OpenAsync.</summary>
        public static SqlConnection CreateConnection()
        {
            return new SqlConnection(BuildConnectionString());
        }

        /// <summary>
        /// Thử kết nối tới database.
        /// Trả về (true, thông báo) nếu thành công, (false, thông báo lỗi tiếng Việt) nếu thất bại.
        /// </summary>
        public static async Task<(bool Ok, string Message)> TestConnectionAsync()
        {
            try
            {
                using SqlConnection connection = CreateConnection();
                await connection.OpenAsync();
                return (true, "Kết nối cơ sở dữ liệu thành công.");
            }
            catch (InvalidOperationException ex)
            {
                // Thiếu cấu hình trong .env
                return (false, ex.Message);
            }
            catch (SqlException ex)
            {
                return (false, ToUserMessage(ex));
            }
            catch (Exception ex)
            {
                return (false, "Đã xảy ra lỗi không mong muốn khi kết nối cơ sở dữ liệu: " + ex.Message);
            }
        }

        /// <summary>
        /// Đổi lỗi kỹ thuật của SQL Server thành thông báo dễ hiểu cho người dùng.
        /// Các module khác cũng có thể dùng hàm này khi bắt SqlException.
        /// Lưu ý: không đưa chuỗi kết nối hay mật khẩu vào thông báo.
        /// </summary>
        public static string ToUserMessage(SqlException ex)
        {
            switch (ex.Number)
            {
                case 18456:
                    return "Sai tên đăng nhập hoặc mật khẩu SQL Server. Hãy kiểm tra DB_USER và DB_PASSWORD trong file .env.";
                case 4060:
                    return "Không mở được database. Database chưa được tạo hoặc DB_NAME trong file .env bị sai.";
                case -2:
                    return "Hết thời gian chờ khi kết nối. Hãy kiểm tra SQL Server đang chạy.";
                case 2:
                case 53:
                case -1:
                case 10060:
                case 10061:
                    return "Không kết nối được tới SQL Server. Hãy kiểm tra SQL Server đang chạy và DB_SERVER trong file .env đúng tên.";
                default:
                    return "Lỗi cơ sở dữ liệu (mã " + ex.Number + "): " + ex.Message;
            }
        }
    }
}
