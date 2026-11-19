using System.Text.RegularExpressions;
using catstume.Core.Enums;

namespace catstume.Api.Services
{
    /// <summary>
    /// U13 - Kiểm tra dữ liệu tài khoản ở server. Quy tắc khớp ràng buộc CHECK của bảng users (002_final.sql)
    /// để lỗi được báo bằng tiếng Việt trước khi chạm DB.
    /// </summary>
    public static class UserValidator
    {
        public const int MinPasswordLength = 6;   // giống quy tắc đổi mật khẩu (T14)
        public const int MaxPasswordLength = 72;  // BCrypt chỉ dùng 72 byte đầu
        public const int MaxFullNameLength = 100;
        public const int MaxEmailLength = 100;

        private static readonly Regex UsernameRegex = new(@"^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled);
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        private static readonly string[] Roles = { RoleNames.Admin, RoleNames.Manager, RoleNames.Sales, RoleNames.Warehouse };

        /// <summary>Đưa tên vai trò về đúng cách viết trong DB ("sales" -> "Sales"); null nếu không hợp lệ.</summary>
        public static string? NormalizeRole(string? role)
        {
            string r = (role ?? "").Trim();
            return Roles.FirstOrDefault(x => string.Equals(x, r, StringComparison.OrdinalIgnoreCase));
        }

        public static string? ValidateUsername(string? username)
        {
            if (string.IsNullOrWhiteSpace(username)) return "Tên đăng nhập không được để trống.";
            if (!UsernameRegex.IsMatch(username))
                return "Tên đăng nhập dài 3-50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới, gạch ngang.";
            return null;
        }

        public static string? ValidateFullName(string fullName)
        {
            if (fullName.Length == 0) return "Họ tên không được để trống.";
            if (fullName.Length > MaxFullNameLength) return $"Họ tên tối đa {MaxFullNameLength} ký tự.";
            return null;
        }

        /// <summary>Email không bắt buộc; nếu có thì phải đúng định dạng.</summary>
        public static string? ValidateEmail(string? email)
        {
            if (string.IsNullOrEmpty(email)) return null;
            if (email.Length > MaxEmailLength) return $"Email tối đa {MaxEmailLength} ký tự.";
            if (!EmailRegex.IsMatch(email)) return "Email không đúng định dạng.";
            return null;
        }

        public static string? ValidatePassword(string? password)
        {
            // Giống T14 (đổi mật khẩu): chuỗi toàn khoảng trắng coi như trống
            if (string.IsNullOrWhiteSpace(password)) return "Mật khẩu không được để trống.";
            if (password.Length < MinPasswordLength) return $"Mật khẩu phải có ít nhất {MinPasswordLength} ký tự.";
            // BCrypt giới hạn theo byte UTF-8: chữ có dấu chiếm 2-3 byte nên giới hạn ký tự thực tế có thể thấp hơn 72
            if (System.Text.Encoding.UTF8.GetByteCount(password) > MaxPasswordLength)
                return $"Mật khẩu quá dài (tối đa {MaxPasswordLength} byte, khoảng {MaxPasswordLength} ký tự không dấu).";
            return null;
        }

        public static string RoleError => "Vai trò phải là một trong: Admin, Manager, Sales, Warehouse.";
    }
}
