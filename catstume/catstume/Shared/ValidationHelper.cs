using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace catstume.Shared
{
    /// <summary>
    /// Kết quả kiểm tra tính hợp lệ của dữ liệu nhập.
    /// </summary>
    public readonly struct ValidationResult
    {
        public bool IsValid { get; }
        public string? ErrorMessage { get; }

        private ValidationResult(bool isValid, string? errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static ValidationResult Success() => new(true, null);

        public static ValidationResult Fail(string errorMessage) => new(false, errorMessage);
    }

    /// <summary>
    /// Tiện ích kiểm tra tính hợp lệ dữ liệu nhập (Validation) dùng chung cho cả nhóm (Diệp phụ trách - Mã D2).
    /// Áp dụng cho form Khách hàng (Uyên), Sản phẩm (Kiên), Đơn hàng (Thư), Danh mục (Diệp).
    /// </summary>
    public static class ValidationHelper
    {
        // Regex kiểm tra số điện thoại: 9 đến 11 chữ số (khớp ràng buộc CHECK trong schema.sql)
        private static readonly Regex PhoneRegex = new(@"^[0-9]{9,11}$", RegexOptions.Compiled);

        // Regex kiểm tra email chuẩn cơ bản
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Kiểm tra trường bắt buộc không được để trống hoặc chỉ có khoảng trắng.
        /// </summary>
        public static ValidationResult CheckRequired(string? value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return ValidationResult.Fail($"{fieldName} không được để trống.");
            }
            return ValidationResult.Success();
        }

        /// <summary>
        /// Kiểm tra độ dài chuỗi ký tự trong khoảng [minLength, maxLength].
        /// </summary>
        public static ValidationResult CheckLength(string? value, string fieldName, int minLength, int maxLength)
        {
            string str = value?.Trim() ?? string.Empty;
            if (str.Length < minLength)
            {
                return ValidationResult.Fail($"{fieldName} phải có ít nhất {minLength} ký tự.");
            }
            if (str.Length > maxLength)
            {
                return ValidationResult.Fail($"{fieldName} không được vượt quá {maxLength} ký tự.");
            }
            return ValidationResult.Success();
        }

        /// <summary>
        /// Kiểm tra số điện thoại hợp lệ (9 đến 11 chữ số, không chứa chữ cái hoặc ký tự đặc biệt).
        /// </summary>
        public static ValidationResult CheckPhone(string? phone, string fieldName = "Số điện thoại")
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return ValidationResult.Fail($"{fieldName} không được để trống.");
            }

            string cleanPhone = phone.Trim().Replace(" ", "").Replace(".", "").Replace("-", "");
            if (!PhoneRegex.IsMatch(cleanPhone))
            {
                return ValidationResult.Fail($"{fieldName} phải là dãy số gồm từ 9 đến 11 chữ số.");
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Kiểm tra định dạng Email.
        /// </summary>
        /// <param name="email">Chuỗi email cần kiểm tra</param>
        /// <param name="fieldName">Tên trường hiển thị</param>
        /// <param name="isRequired">Nếu false, bỏ trống sẽ được tính là hợp lệ</param>
        public static ValidationResult CheckEmail(string? email, string fieldName = "Email", bool isRequired = false)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                if (isRequired)
                {
                    return ValidationResult.Fail($"{fieldName} không được để trống.");
                }
                return ValidationResult.Success();
            }

            if (!EmailRegex.IsMatch(email.Trim()))
            {
                return ValidationResult.Fail($"{fieldName} không đúng định dạng (ví dụ: ten@domain.com).");
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Kiểm tra số nguyên hợp lệ và nằm trong khoảng giá trị cho phép.
        /// </summary>
        public static ValidationResult CheckInteger(
            string? value,
            string fieldName,
            out int result,
            int? min = null,
            int? max = null)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(value))
            {
                return ValidationResult.Fail($"{fieldName} không được để trống.");
            }

            string clean = value.Trim().Replace(",", "").Replace(".", "");
            if (!int.TryParse(clean, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
            {
                return ValidationResult.Fail($"{fieldName} phải là số nguyên hợp lệ.");
            }

            if (min.HasValue && result < min.Value)
            {
                return ValidationResult.Fail($"{fieldName} phải lớn hơn hoặc bằng {min.Value}.");
            }

            if (max.HasValue && result > max.Value)
            {
                return ValidationResult.Fail($"{fieldName} không được vượt quá {max.Value}.");
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Kiểm tra số thập phân (decimal) hoặc giá trị tiền tệ.
        /// </summary>
        public static ValidationResult CheckDecimal(
            string? value,
            string fieldName,
            out decimal result,
            decimal? min = null,
            decimal? max = null)
        {
            result = 0m;
            if (string.IsNullOrWhiteSpace(value))
            {
                return ValidationResult.Fail($"{fieldName} không được để trống.");
            }

            string clean = value.Trim().Replace("đ", "").Replace("VND", "").Replace("vnd", "").Trim();
            clean = clean.Replace(".", "").Replace(" ", ""); // Loại bỏ dấu phân tách hàng nghìn

            if (!decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out result))
            {
                return ValidationResult.Fail($"{fieldName} phải là số hợp lệ.");
            }

            if (min.HasValue && result < min.Value)
            {
                return ValidationResult.Fail($"{fieldName} phải lớn hơn hoặc bằng {min.Value:N0}đ.");
            }

            if (max.HasValue && result > max.Value)
            {
                return ValidationResult.Fail($"{fieldName} không được vượt quá {max.Value:N0}đ.");
            }

            return ValidationResult.Success();
        }

        /// <summary>
        /// Kiểm tra giá bán sản phẩm (phải > 0).
        /// </summary>
        public static ValidationResult CheckPrice(string? value, string fieldName = "Giá bán", decimal min = 1m)
        {
            return CheckDecimal(value, fieldName, out _, min: min);
        }

        /// <summary>
        /// Kiểm tra số lượng tồn kho (phải >= 0).
        /// </summary>
        public static ValidationResult CheckStock(string? value, string fieldName = "Số lượng tồn kho", int min = 0)
        {
            return CheckInteger(value, fieldName, out _, min: min);
        }

        /// <summary>
        /// Gom nhiều kết quả kiểm tra. Trả về lỗi đầu tiên tìm thấy, hoặc Success nếu tất cả đều hợp lệ.
        /// </summary>
        public static ValidationResult Combine(params ValidationResult[] results)
        {
            foreach (var res in results)
            {
                if (!res.IsValid)
                {
                    return res;
                }
            }
            return ValidationResult.Success();
        }
    }
}
