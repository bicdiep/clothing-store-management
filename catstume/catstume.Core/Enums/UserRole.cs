namespace catstume.Core.Enums
{
    /// <summary>
    /// 4 vai trò người dùng trong hệ thống (RBAC - Role-Based Access Control)
    /// </summary>
    public enum UserRole
    {
        Admin = 1,
        Manager = 2,
        Sales = 3,
        Warehouse = 4
    }

    /// <summary>
    /// Định nghĩa hằng chuỗi vai trò đồng nhất với CSDL và thuộc tính [Authorize(Roles = ...)]
    /// </summary>
    public static class RoleNames
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string Sales = "Sales";
        public const string Warehouse = "Warehouse";

        public const string All = "Admin,Manager,Sales,Warehouse";
        public const string AdminOrManager = "Admin,Manager";
        public const string OrderStaff = "Admin,Manager,Sales";
        public const string InventoryStaff = "Admin,Manager,Warehouse";
    }
}
