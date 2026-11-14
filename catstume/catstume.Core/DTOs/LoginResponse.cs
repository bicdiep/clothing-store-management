namespace catstume.Core.DTOs
{
    /// <summary>
    /// Phản hồi đăng nhập thành công chứa JWT Token và thông tin tài khoản.
    /// </summary>
    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Bearer";
        public int ExpiresIn { get; set; }
        public UserDto User { get; set; } = new();
    }
}
