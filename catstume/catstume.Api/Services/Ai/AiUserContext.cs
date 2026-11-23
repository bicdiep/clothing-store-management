using System;
using System.Security.Claims;
using catstume.Api.Authorization;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai
{
    /// <summary>
    /// Ngữ cảnh người dùng đã xác thực từ JWT (ClaimsPrincipal).
    /// Tuyệt đối không nhận userId hay role từ body request của client.
    /// </summary>
    public sealed class AiUserContext
    {
        public Guid UserId { get; }
        public UserRole Role { get; }
        public string RoleName { get; }
        public string Username { get; }

        public AiUserContext(Guid userId, UserRole role, string username)
        {
            UserId = userId;
            Role = role;
            RoleName = role switch
            {
                UserRole.Admin => RoleNames.Admin,
                UserRole.Manager => RoleNames.Manager,
                UserRole.Sales => RoleNames.Sales,
                UserRole.Warehouse => RoleNames.Warehouse,
                _ => role.ToString()
            };
            Username = string.IsNullOrWhiteSpace(username) ? "unknown" : username;
        }

        public bool CanViewAllData => Role is UserRole.Admin or UserRole.Manager;

        /// <summary>
        /// Phạm vi xem đơn hàng (khớp OrdersController/CustomersController): Sales chỉ đơn do mình lập (trả UserId),
        /// Admin/Manager/Warehouse không lọc (null). Warehouse không có quyền khách hàng nên bị chặn ở RBAC Gate trước đó.
        /// </summary>
        public Guid? OrderScopeUserId => Role == UserRole.Sales ? UserId : null;

        public static AiUserContext? FromPrincipal(ClaimsPrincipal user)
        {
            Guid? userId = user.GetUserId();
            UserRole? role = user.GetRole();
            if (!userId.HasValue || !role.HasValue)
            {
                return null;
            }

            string username = user.FindFirst(ClaimTypes.Name)?.Value
                ?? user.FindFirst("unique_name")?.Value
                ?? userId.Value.ToString();

            return new AiUserContext(userId.Value, role.Value, username);
        }
    }
}
