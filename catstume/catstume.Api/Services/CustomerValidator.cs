using System.Text.RegularExpressions;
using catstume.Core.DTOs.Customers;

namespace catstume.Api.Services
{
    /// <summary>Chuẩn hóa và kiểm tra dữ liệu khách hàng ở server (không tin dữ liệu client).</summary>
    public static class CustomerValidator
    {
        // Chỉ chữ số ASCII (khớp CHECK phone ~ '^[0-9]{9,11}$' trong DB); \d sẽ nhận cả chữ số Unicode
        private static readonly Regex PhoneRegex = new(@"^0[0-9]{9}$");
        // Bỏ mọi khoảng trắng (cả tab/xuống dòng), dấu chấm, dấu gạch ngang trong SĐT
        private static readonly Regex PhoneSeparators = new(@"[\s.\-]+");
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        public static CustomerDto Normalize(string? fullName, string? phone, string? email, string? address, bool isActive, int id = 0)
            => new()
            {
                CustomerId = id,
                FullName = (fullName ?? "").Trim(),
                Phone = PhoneSeparators.Replace(phone ?? "", ""),
                Email = (email ?? "").Trim(),
                Address = (address ?? "").Trim(),
                IsActive = isActive
            };

        /// <summary>Trả danh sách lỗi; rỗng = hợp lệ.</summary>
        public static List<string> Validate(CustomerDto c)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(c.FullName)) errors.Add("Họ tên không được để trống.");
            else if (c.FullName.Length > 100) errors.Add("Họ tên tối đa 100 ký tự.");

            if (string.IsNullOrWhiteSpace(c.Phone)) errors.Add("Số điện thoại không được để trống.");
            else if (!PhoneRegex.IsMatch(c.Phone)) errors.Add("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.");

            if (c.Email.Length > 0)
            {
                if (c.Email.Length > 100) errors.Add("Email tối đa 100 ký tự.");
                else if (!EmailRegex.IsMatch(c.Email)) errors.Add("Email không hợp lệ (ví dụ: ten@gmail.com).");
            }

            if (c.Address.Length > 300) errors.Add("Địa chỉ tối đa 300 ký tự.");
            return errors;
        }
    }
}
