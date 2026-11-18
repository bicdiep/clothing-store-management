using catstume.Core.DTOs;
using Microsoft.UI.Xaml;

namespace catstume.Users
{
    /// <summary>Dòng hiển thị trong danh sách tài khoản (chỉ dùng cho UI).</summary>
    public class UserRow
    {
        public UserRow(UserDto user, int stt, bool isSelf)
        {
            User = user;
            Stt = stt;
            IsSelf = isSelf;
        }

        public UserDto User { get; }
        public int Stt { get; }
        public bool IsSelf { get; }

        public string UsernameText => "@" + User.Username;
        public string EmailText => string.IsNullOrEmpty(User.Email) ? "—" : User.Email;
        public string RoleText => UserService.RoleDisplayName(User.Role);
        public bool IsActive => User.IsActive;
        public string StatusText => User.IsActive ? "Hoạt động" : "Đã khóa";
        public string LastLoginText => User.LastLoginAt?.ToString("dd/MM/yyyy HH:mm") ?? "Chưa đăng nhập";
        public Visibility SelfVisibility => IsSelf ? Visibility.Visible : Visibility.Collapsed;
    }
}
