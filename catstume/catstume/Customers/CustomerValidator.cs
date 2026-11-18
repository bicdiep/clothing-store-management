using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace catstume.Customers
{
    public static class CustomerValidator
    {
        // SĐT Việt Nam: 10 số, bắt đầu bằng 0 (ví dụ 0912345678)
        // Chỉ chữ số ASCII (khớp CHECK của DB); \d sẽ nhận cả chữ số Unicode
        private static readonly Regex PhoneRegex = new Regex(@"^0[0-9]{9}$");
        // Bỏ mọi khoảng trắng (cả tab/xuống dòng), dấu chấm, dấu gạch ngang trong SĐT
        private static readonly Regex PhoneSeparators = new Regex(@"[\s.\-]+");
        private static readonly Regex EmailRegex =
            new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        // Chuẩn hóa dữ liệu trước khi kiểm tra / lưu
        public static void Normalize(Customer c)
        {
            c.FullName = (c.FullName ?? "").Trim();
            c.Phone = PhoneSeparators.Replace(c.Phone ?? "", "");
            c.Email = (c.Email ?? "").Trim();
            c.Address = (c.Address ?? "").Trim();
        }

        // Trả về danh sách lỗi; rỗng = hợp lệ
        public static List<string> Validate(Customer c)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(c.FullName))
                errors.Add("Họ tên không được để trống.");
            else if (c.FullName.Length > 100)
                errors.Add("Họ tên tối đa 100 ký tự.");

            if (string.IsNullOrWhiteSpace(c.Phone))
                errors.Add("Số điện thoại không được để trống.");
            else if (!PhoneRegex.IsMatch(c.Phone))
                errors.Add("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.");

            // Email không bắt buộc, nhưng nếu nhập thì phải đúng dạng
            if (!string.IsNullOrEmpty(c.Email))
            {
                if (c.Email.Length > 100)
                    errors.Add("Email tối đa 100 ký tự.");
                else if (!EmailRegex.IsMatch(c.Email))
                    errors.Add("Email không hợp lệ (ví dụ: ten@gmail.com).");
            }

            if (c.Address.Length > 300)
                errors.Add("Địa chỉ tối đa 300 ký tự.");

            return errors;
        }
    }
}