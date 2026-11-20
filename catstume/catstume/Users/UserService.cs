using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using catstume.Core.DTOs;
using catstume.Core.DTOs.Users;
using catstume.Services;

namespace catstume.Users
{
    /// <summary>
    /// U13 - Quản lý người dùng phía client: gọi Web API /api/users (chỉ Admin).
    /// Kiểm tra dữ liệu ở client chỉ để báo lỗi sớm; server vẫn kiểm tra lại và chặn 403 nếu không phải Admin.
    /// Các hàm thao tác trả về thông báo lỗi (400/404/409) dạng chuỗi; null = thành công.
    /// Lỗi 401/403/mạng/500 ném ApiException để trang xử lý.
    /// </summary>
    public class UserService
    {
        public static readonly string[] Roles = { "Admin", "Manager", "Sales", "Warehouse" };

        private static readonly Regex UsernameRegex = new(@"^[A-Za-z0-9._-]{3,50}$");
        private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        private readonly IApiClient _api;

        public UserService(IApiClient? api = null)
        {
            _api = api ?? ApiClient.Instance;
        }

        public static string RoleDisplayName(string role) => role switch
        {
            "Admin" => "Quản trị viên",
            "Manager" => "Quản lý cửa hàng",
            "Sales" => "Nhân viên bán hàng",
            "Warehouse" => "Nhân viên kho",
            _ => role
        };

        /// <summary>Danh sách tài khoản. role/isActive = null: không lọc.</summary>
        public async Task<List<UserDto>> SearchAsync(string? keyword, string? role, bool? isActive)
        {
            var query = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword)) query.Add("keyword=" + Uri.EscapeDataString(keyword.Trim()));
            if (!string.IsNullOrEmpty(role)) query.Add("role=" + Uri.EscapeDataString(role));
            if (isActive.HasValue) query.Add("isActive=" + (isActive.Value ? "true" : "false"));

            string url = query.Count == 0 ? "users" : "users?" + string.Join("&", query);
            return await _api.GetAsync<List<UserDto>>(url) ?? new List<UserDto>();
        }

        /// <summary>Kiểm tra form thêm tài khoản; trả về danh sách lỗi (rỗng = hợp lệ).</summary>
        public static List<string> ValidateNew(string username, string fullName, string email, string password, string confirm, string? role)
        {
            var errors = new List<string>();
            if (!UsernameRegex.IsMatch(username))
                errors.Add("Tên đăng nhập dài 3-50 ký tự, chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới, gạch ngang.");
            if (fullName.Length == 0) errors.Add("Họ tên không được để trống.");
            else if (fullName.Length > 100) errors.Add("Họ tên tối đa 100 ký tự.");
            if (email.Length > 0 && (email.Length > 100 || !EmailRegex.IsMatch(email)))
                errors.Add("Email không đúng định dạng.");
            errors.AddRange(ValidatePassword(password, confirm));
            if (string.IsNullOrEmpty(role)) errors.Add("Hãy chọn vai trò.");
            return errors;
        }

        public static List<string> ValidatePassword(string password, string confirm)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(password)) errors.Add("Mật khẩu không được để trống.");
            else if (password.Length < 6) errors.Add("Mật khẩu phải có ít nhất 6 ký tự.");
            else if (System.Text.Encoding.UTF8.GetByteCount(password) > 72)
                errors.Add("Mật khẩu quá dài (tối đa 72 byte, khoảng 72 ký tự không dấu).");
            if (password != confirm) errors.Add("Xác nhận mật khẩu không khớp.");
            return errors;
        }

        /// <summary>Thêm tài khoản; trả về (tài khoản mới, null) hoặc (null, lỗi).</summary>
        public async Task<(UserDto? User, string? Error)> CreateAsync(string username, string fullName, string email, string password, string role)
        {
            try
            {
                var req = new CreateUserRequest
                {
                    Username = username.Trim(),
                    FullName = fullName.Trim(),
                    Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                    Password = password,
                    Role = role
                };
                return (await _api.PostAsync<CreateUserRequest, UserDto>("users", req), null);
            }
            catch (ApiException ex) when (IsBusinessError(ex))
            {
                return (null, ex.Detail);
            }
        }

        public async Task<(UserDto? User, string? Error)> SetActiveAsync(Guid id, bool isActive)
        {
            try
            {
                var req = new UpdateUserStatusRequest { IsActive = isActive };
                return (await _api.PutAsync<UpdateUserStatusRequest, UserDto>($"users/{id}/status", req), null);
            }
            catch (ApiException ex) when (IsBusinessError(ex))
            {
                return (null, ex.Detail);
            }
        }

        public async Task<(UserDto? User, string? Error)> SetRoleAsync(Guid id, string role)
        {
            try
            {
                var req = new UpdateUserRoleRequest { Role = role };
                return (await _api.PutAsync<UpdateUserRoleRequest, UserDto>($"users/{id}/role", req), null);
            }
            catch (ApiException ex) when (IsBusinessError(ex))
            {
                return (null, ex.Detail);
            }
        }

        public async Task<string?> ResetPasswordAsync(Guid id, string newPassword)
        {
            try
            {
                await _api.PostAsync($"users/{id}/reset-password", new ResetPasswordRequest { NewPassword = newPassword });
                return null;
            }
            catch (ApiException ex) when (IsBusinessError(ex))
            {
                return ex.Detail;
            }
        }

        private static bool IsBusinessError(ApiException ex) =>
            ex.StatusCode == 400 || ex.StatusCode == 404 || ex.StatusCode == 409;
    }
}
