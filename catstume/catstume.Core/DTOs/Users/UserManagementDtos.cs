namespace catstume.Core.DTOs.Users
{
    // U13 - Quản lý người dùng (chỉ Admin). Dữ liệu trả về dùng chung UserDto (không có password_hash).
    // Các trường để nullable để mọi trường hợp null/rỗng đi qua UserValidator của server
    // (trả ProblemDetails tiếng Việt), thay vì bị ModelState chặn bằng thông báo tiếng Anh.

    /// <summary>Body của POST /api/users.</summary>
    public class CreateUserRequest
    {
        public string? Username { get; set; }
        public string? FullName { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        /// <summary>Admin | Manager | Sales | Warehouse.</summary>
        public string? Role { get; set; }
    }

    /// <summary>
    /// Body của PUT /api/users/{id}/status: false = khóa, true = mở khóa.
    /// Nullable để body thiếu trường (vd "{}") bị từ chối 400 thay vì hiểu nhầm thành "khóa".
    /// </summary>
    public class UpdateUserStatusRequest
    {
        public bool? IsActive { get; set; }
    }

    /// <summary>Body của PUT /api/users/{id}/role.</summary>
    public class UpdateUserRoleRequest
    {
        public string? Role { get; set; }
    }

    /// <summary>Body của POST /api/users/{id}/reset-password.</summary>
    public class ResetPasswordRequest
    {
        public string? NewPassword { get; set; }
    }
}
