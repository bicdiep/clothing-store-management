using catstume.Core.Enums;
using Microsoft.AspNetCore.Authorization;

namespace catstume.Api.Authorization
{
    /// <summary>
    /// Tên các policy phân quyền (RBAC) dùng chung cho mọi controller.
    /// Cách dùng: [Authorize(Policy = AuthPolicies.OrderStaff)]
    /// Mỗi policy tương ứng một nhóm vai trò trong ma trận quyền (docs/role-matrix-and-api-contract.md).
    /// </summary>
    public static class AuthPolicies
    {
        /// <summary>Chỉ Admin (vd: quản lý người dùng).</summary>
        public const string AdminOnly = "AdminOnly";

        /// <summary>Admin + Manager (vd: thêm/sửa/xóa sản phẩm, hủy đơn, báo cáo toàn hệ thống).</summary>
        public const string AdminOrManager = "AdminOrManager";

        /// <summary>Admin + Manager + Sales (vd: khách hàng, tạo đơn, đổi trạng thái đơn).</summary>
        public const string OrderStaff = "OrderStaff";

        /// <summary>Admin + Manager + Warehouse (vd: nhập/điều chỉnh tồn kho).</summary>
        public const string InventoryStaff = "InventoryStaff";

        /// <summary>Mọi vai trò đã đăng nhập (vd: xem sản phẩm, danh mục, danh sách đơn).</summary>
        public const string AllRoles = "AllRoles";

        /// <summary>Đăng ký toàn bộ policy vào hệ thống Authorization.</summary>
        public static void AddCatstumePolicies(this AuthorizationOptions options)
        {
            options.AddPolicy(AdminOnly, p => p.RequireRole(RoleNames.Admin));
            options.AddPolicy(AdminOrManager, p => p.RequireRole(RoleNames.Admin, RoleNames.Manager));
            options.AddPolicy(OrderStaff, p => p.RequireRole(RoleNames.Admin, RoleNames.Manager, RoleNames.Sales));
            options.AddPolicy(InventoryStaff, p => p.RequireRole(RoleNames.Admin, RoleNames.Manager, RoleNames.Warehouse));
            options.AddPolicy(AllRoles, p => p.RequireRole(RoleNames.Admin, RoleNames.Manager, RoleNames.Sales, RoleNames.Warehouse));

            // "Mặc định an toàn": endpoint nào quên gắn [Authorize] vẫn bắt buộc đăng nhập.
            // Endpoint công khai (login, health) phải khai báo rõ [AllowAnonymous].
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        }
    }
}
