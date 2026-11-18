using System.Security.Claims;
using catstume.Api.Data;
using Microsoft.Extensions.Caching.Memory;

namespace catstume.Api.Authorization
{
    /// <summary>Lý do token hợp lệ về chữ ký nhưng phiên không còn dùng được (tài khoản bị khóa / đổi vai trò).</summary>
    public class SessionRevokedException : Exception
    {
        public SessionRevokedException(string message) : base(message) { }
    }

    /// <summary>
    /// U13 - Kiểm tra lại tài khoản ở mỗi request có JWT.
    /// JWT sống 8 giờ, nên nếu chỉ chặn ở bước đăng nhập thì tài khoản vừa bị khóa vẫn dùng token cũ được.
    /// Ở đây: tài khoản không còn / bị khóa / vai trò trong token khác vai trò hiện tại trong DB => 401, buộc đăng nhập lại.
    /// Kết quả tra DB được cache ngắn để không tốn 1 truy vấn cho mọi request;
    /// UsersController gọi Invalidate ngay khi khóa/đổi vai trò nên thay đổi có hiệu lực tức thì.
    /// </summary>
    public class UserSessionValidator
    {
        private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

        private readonly IMemoryCache _cache;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<UserSessionValidator> _logger;

        public UserSessionValidator(IMemoryCache cache, IServiceScopeFactory scopeFactory, ILogger<UserSessionValidator> logger)
        {
            _cache = cache;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        private static string CacheKey(Guid userId) => "user-session:" + userId;

        /// <summary>Xóa cache của một tài khoản (gọi sau khi khóa/mở khóa/đổi vai trò).</summary>
        public void Invalidate(Guid userId) => _cache.Remove(CacheKey(userId));

        /// <summary>Trả về null nếu phiên còn hợp lệ, ngược lại là thông báo lỗi.</summary>
        public async Task<string?> ValidateAsync(ClaimsPrincipal principal, CancellationToken ct)
        {
            var userId = principal.GetUserId();
            if (userId == null) return "Phiên đăng nhập không hợp lệ.";

            SessionState? state;
            try
            {
                state = await _cache.GetOrCreateAsync(CacheKey(userId.Value), async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = CacheDuration;
                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                    var user = await repo.GetByIdAsync(userId.Value, ct);
                    return user == null ? null : new SessionState(user.IsActive, user.Role);
                });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Lỗi DB tạm thời: không đá người dùng ra (401) chỉ vì mất kết nối.
                // Controller phía sau cũng cần DB nên sẽ tự trả 500, không lộ dữ liệu.
                _logger.LogWarning(ex, "Không kiểm tra được trạng thái tài khoản {UserId}", userId);
                return null;
            }

            if (state == null) return "Tài khoản không còn tồn tại trong hệ thống.";
            if (!state.IsActive) return "Tài khoản của bạn đã bị khóa bởi Quản trị viên.";
            if (!string.Equals(state.Role, principal.GetRoleName(), StringComparison.Ordinal))
                return "Vai trò của bạn vừa được thay đổi. Vui lòng đăng nhập lại.";
            return null;
        }

        private sealed record SessionState(bool IsActive, string Role);
    }
}
