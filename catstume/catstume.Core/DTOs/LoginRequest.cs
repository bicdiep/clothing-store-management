namespace catstume.Core.DTOs
{
    /// <summary>
    /// Yêu cầu đăng nhập tài khoản vào hệ thống.
    /// </summary>
    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
