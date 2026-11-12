namespace catstume.Core.DTOs
{
    /// <summary>
    /// Yêu cầu đổi mật khẩu tài khoản người dùng đang đăng nhập.
    /// </summary>
    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
