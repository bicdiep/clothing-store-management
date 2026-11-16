using System;
using System.Security.Claims;
using catstume.Core.Enums;

namespace catstume.Api.Authorization
{
    /// <summary>
    /// Hàm tiện ích lấy thông tin "người đang gọi API" từ JWT (User trong controller).
    /// Ví dụ: Sales chỉ xem đơn do mình tạo => lọc theo User.GetUserId().
    /// </summary>
    public static class ClaimsPrincipalExtensions
    {
        /// <summary>Id người dùng hiện tại; null nếu token không có hoặc sai định dạng.</summary>
        public static Guid? GetUserId(this ClaimsPrincipal user)
        {
            var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return Guid.TryParse(value, out var id) ? id : null;
        }

        /// <summary>Tên vai trò (chuỗi) của người dùng hiện tại; null nếu không có.</summary>
        public static string? GetRoleName(this ClaimsPrincipal user)
            => user.FindFirst(ClaimTypes.Role)?.Value;

        /// <summary>Vai trò dạng enum; null nếu không có hoặc không hợp lệ.</summary>
        public static UserRole? GetRole(this ClaimsPrincipal user)
            => Enum.TryParse<UserRole>(user.GetRoleName(), ignoreCase: true, out var role) ? role : null;

        /// <summary>Admin/Manager được xem toàn bộ dữ liệu; Sales chỉ xem dữ liệu của chính mình.</summary>
        public static bool CanViewAllData(this ClaimsPrincipal user)
            => user.IsInRole(RoleNames.Admin) || user.IsInRole(RoleNames.Manager);
    }
}
