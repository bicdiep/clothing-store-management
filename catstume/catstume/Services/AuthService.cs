using System;
using System.Threading.Tasks;
using catstume.Core.DTOs;

namespace catstume.Services
{
    /// <summary>
    /// Quản lý trạng thái phiên đăng nhập của người dùng phía Client WinUI 3.
    /// Tích hợp chặt chẽ với ApiClient và cơ chế mã hóa DPAPI để ghi nhớ mật khẩu an toàn.
    /// </summary>
    public class AuthService
    {
        private static readonly Lazy<AuthService> _lazyInstance = new(() => new AuthService());
        public static AuthService Instance => _lazyInstance.Value;

        private UserDto? _currentUser;
        private readonly object _lock = new();

        public UserDto? CurrentUser
        {
            get
            {
                lock (_lock)
                {
                    return _currentUser;
                }
            }
            private set
            {
                lock (_lock)
                {
                    _currentUser = value;
                }
                CurrentUserChanged?.Invoke(_currentUser);
            }
        }

        public bool IsAuthenticated => CurrentUser != null && ApiClient.Instance.IsAuthenticated;
        public string CurrentRole => CurrentUser?.Role ?? string.Empty;

        public event Action<UserDto?>? CurrentUserChanged;

        public AuthService()
        {
            // Lắng nghe sự kiện token hết hạn hoặc không hợp lệ từ ApiClient
            ApiClient.Instance.UnauthorizedOccurred += OnUnauthorized;
        }

        public async Task<(bool Success, string? ErrorMessage, UserDto? User)> LoginAsync(
            string username, string password, bool rememberMe = false)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                return (false, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", null);
            }

            try
            {
                var request = new LoginRequest
                {
                    Username = username.Trim(),
                    Password = password
                };

                var response = await ApiClient.Instance.PostAsync<LoginRequest, LoginResponse>("auth/login", request);

                if (response == null || string.IsNullOrWhiteSpace(response.Token))
                {
                    return (false, "Không nhận được phản hồi hợp lệ từ máy chủ.", null);
                }

                // Lưu token vào ApiClient cho các request tiếp theo
                ApiClient.Instance.SetToken(response.Token);
                AiClientService.Instance.ClearHistory();
                CurrentUser = response.User;

                // Ghi nhớ đăng nhập an toàn bằng DPAPI
                if (rememberMe)
                {
                    CredentialStorage.SaveCredentials(username.Trim(), password);
                }
                else
                {
                    CredentialStorage.ClearCredentials();
                }

                return (true, null, response.User);
            }
            catch (ApiException ex)
            {
                return (false, ex.Detail ?? ex.Message, null);
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi không mong muốn khi đăng nhập: {ex.Message}", null);
            }
        }

        public async Task LogoutAsync()
        {
            ApiClient.Instance.ClearToken();
            CredentialStorage.ClearCredentials();
            AiClientService.Instance.ClearHistory();
            CurrentUser = null;
            await Task.CompletedTask;
        }

        public async Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(
            string currentPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                return (false, "Vui lòng nhập mật khẩu hiện tại.");
            }

            if (string.IsNullOrWhiteSpace(newPassword))
            {
                return (false, "Vui lòng nhập mật khẩu mới.");
            }

            if (newPassword.Length < 6)
            {
                return (false, "Mật khẩu mới phải có ít nhất 6 ký tự.");
            }

            if (newPassword != confirmPassword)
            {
                return (false, "Xác nhận mật khẩu mới không khớp.");
            }

            try
            {
                var request = new ChangePasswordRequest
                {
                    CurrentPassword = currentPassword,
                    NewPassword = newPassword,
                    ConfirmPassword = confirmPassword
                };

                await ApiClient.Instance.PostAsync("auth/change-password", request);

                // Nếu có lưu thông tin đăng nhập trong DPAPI, cập nhật mật khẩu mới
                var (savedUsername, _) = CredentialStorage.GetSavedCredentials();
                if (!string.IsNullOrWhiteSpace(savedUsername) && CurrentUser != null &&
                    string.Equals(savedUsername, CurrentUser.Username, StringComparison.OrdinalIgnoreCase))
                {
                    CredentialStorage.SaveCredentials(savedUsername, newPassword);
                }

                return (true, null);
            }
            catch (ApiException ex)
            {
                return (false, ex.Detail ?? ex.Message);
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi khi đổi mật khẩu: {ex.Message}");
            }
        }

        public async Task<bool> TryAutoLoginAsync()
        {
            var (savedUser, savedPass) = CredentialStorage.GetSavedCredentials();
            if (string.IsNullOrWhiteSpace(savedUser) || string.IsNullOrWhiteSpace(savedPass))
            {
                return false;
            }

            var (success, _, _) = await LoginAsync(savedUser, savedPass, rememberMe: true);
            return success;
        }

        private void OnUnauthorized()
        {
            AiClientService.Instance.ClearHistory();
            CurrentUser = null;
        }
    }
}
