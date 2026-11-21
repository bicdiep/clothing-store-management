using System;
using catstume.Core.Enums;

namespace catstume.Orders.Models
{
    /// <summary>
    /// Quy tắc đơn hàng theo vai trò (T17), khớp ma trận quyền trong docs/role-matrix-and-api-contract.md.
    /// CHỈ dùng để ẩn/khóa nút cho đúng trải nghiệm (UX). Bảo mật thật nằm ở server (OrdersController trả 403/404):
    /// dù nút bị ẩn hay bị bỏ qua, gọi API trái quyền vẫn bị từ chối.
    /// </summary>
    public static class OrderPermissions
    {
        /// <summary>Tạo đơn: Admin, Manager, Sales. Warehouse chỉ xem.</summary>
        public static bool CanCreate(string? role) =>
            Is(role, RoleNames.Admin) || Is(role, RoleNames.Manager) || Is(role, RoleNames.Sales);

        /// <summary>Đổi trạng thái (xác nhận, giao, hoàn tất): Admin, Manager, Sales.</summary>
        public static bool CanChangeStatus(string? role) => CanCreate(role);

        /// <summary>Hủy đơn và hoàn kho: chỉ Admin, Manager.</summary>
        public static bool CanCancel(string? role) =>
            Is(role, RoleNames.Admin) || Is(role, RoleNames.Manager);

        /// <summary>Sales chỉ thấy đơn do mình lập (server tự lọc); các vai trò còn lại thấy tất cả.</summary>
        public static bool SeesOnlyOwnOrders(string? role) => Is(role, RoleNames.Sales);

        private static bool Is(string? role, string expected) =>
            string.Equals(role, expected, StringComparison.OrdinalIgnoreCase);
    }
}
