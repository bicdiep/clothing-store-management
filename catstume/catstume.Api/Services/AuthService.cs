using System;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Core.DTOs;

namespace catstume.Api.Services
{
    public interface IAuthService
    {
        Task<(bool Success, string? ErrorMessage, LoginResponse? Response)> LoginAsync(LoginRequest request, CancellationToken ct = default);
        Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default);
        Task<UserDto?> GetCurrentUserProfileAsync(Guid userId, CancellationToken ct = default);
    }

    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly ITokenService _tokenService;

        public AuthService(IUserRepository userRepository, ITokenService tokenService)
        {
            _userRepository = userRepository;
            _tokenService = tokenService;
        }

        public async Task<(bool Success, string? ErrorMessage, LoginResponse? Response)> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return (false, "Tên đăng nhập và mật khẩu không được để trống.", null);
            }

            var user = await _userRepository.GetByUsernameAsync(request.Username, ct);
            if (user == null)
            {
                return (false, "Tên đăng nhập hoặc mật khẩu không chính xác.", null);
            }

            // Kiểm tra mật khẩu bằng BCrypt tiêu chuẩn (khớp $2a$11$ từ seed/migration)
            // Lưu ý: ĐỪNG dùng EnhancedVerify (sẽ luôn false)
            bool isPasswordValid = false;
            try
            {
                isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
            }
            catch
            {
                isPasswordValid = false;
            }

            if (!isPasswordValid)
            {
                return (false, "Tên đăng nhập hoặc mật khẩu không chính xác.", null);
            }

            if (!user.IsActive)
            {
                return (false, "Tài khoản của bạn đã bị vô hiệu hóa hoặc khóa bởi Quản trị viên.", null);
            }

            // Cập nhật last_login_at
            try
            {
                await _userRepository.UpdateLastLoginAsync(user.Id, ct);
            }
            catch
            {
                // Không chặn đăng nhập nếu chỉ cập nhật last_login_at lỗi
            }

            var (token, expiresIn) = _tokenService.GenerateToken(user);

            var response = new LoginResponse
            {
                Token = token,
                TokenType = "Bearer",
                ExpiresIn = expiresIn,
                User = MapToDto(user)
            };

            return (true, null, response);
        }

        public async Task<(bool Success, string? ErrorMessage)> ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            {
                return (false, "Vui lòng nhập mật khẩu hiện tại.");
            }

            if (string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return (false, "Vui lòng nhập mật khẩu mới.");
            }

            if (request.NewPassword.Length < 6)
            {
                return (false, "Mật khẩu mới phải có độ dài từ 6 ký tự trở lên.");
            }

            if (request.NewPassword != request.ConfirmPassword)
            {
                return (false, "Xác nhận mật khẩu mới không khớp.");
            }

            if (request.NewPassword == request.CurrentPassword)
            {
                return (false, "Mật khẩu mới không được trùng với mật khẩu hiện tại.");
            }

            var user = await _userRepository.GetByIdAsync(userId, ct);
            if (user == null)
            {
                return (false, "Không tìm thấy thông tin tài khoản người dùng.");
            }

            if (!user.IsActive)
            {
                return (false, "Tài khoản đang bị khóa.");
            }

            bool isCurrentPasswordValid = false;
            try
            {
                isCurrentPasswordValid = BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash);
            }
            catch
            {
                isCurrentPasswordValid = false;
            }

            if (!isCurrentPasswordValid)
            {
                return (false, "Mật khẩu hiện tại không chính xác.");
            }

            // Băm mật khẩu mới bằng BCrypt chuẩn (cost 11, tạo tiền tố $2a$11$)
            string newPasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 11);

            await _userRepository.UpdatePasswordAsync(userId, newPasswordHash, ct);
            return (true, null);
        }

        public async Task<UserDto?> GetCurrentUserProfileAsync(Guid userId, CancellationToken ct = default)
        {
            var user = await _userRepository.GetByIdAsync(userId, ct);
            return user == null ? null : MapToDto(user);
        }

        /// <summary>Đổi bản ghi DB sang DTO trả cho client (bỏ password_hash). Dùng chung với UsersController (U13).</summary>
        internal static UserDto MapToDto(UserRecord user)
        {
            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLoginAt = user.LastLoginAt
            };
        }
    }
}
