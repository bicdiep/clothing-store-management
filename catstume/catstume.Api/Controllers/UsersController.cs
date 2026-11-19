using catstume.Api.Authorization;
using catstume.Api.Data;
using catstume.Api.Services;
using catstume.Core.DTOs;
using catstume.Core.DTOs.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace catstume.Api.Controllers
{
    /// <summary>
    /// U13 - Quản lý người dùng. Chỉ Admin (ma trận quyền); vai trò khác nhận 403.
    /// Admin không được tự khóa, tự đổi vai trò, hay tự đặt lại mật khẩu của chính mình
    /// (dùng /api/auth/change-password, cần mật khẩu hiện tại).
    /// Khóa / đổi vai trò có hiệu lực ngay: token cũ của tài khoản đó bị từ chối (xem UserSessionValidator).
    /// </summary>
    [ApiController]
    [Route("api/users")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public class UsersController : ControllerBase
    {
        private readonly IUserRepository _repo;
        private readonly UserSessionValidator _sessions;

        public UsersController(IUserRepository repo, UserSessionValidator sessions)
        {
            _repo = repo;
            _sessions = sessions;
        }

        /// <summary>Danh sách tài khoản; tìm theo tên đăng nhập / họ tên / email, lọc vai trò và trạng thái.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<UserDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetAll([FromQuery] string? keyword, [FromQuery] string? role, [FromQuery] bool? isActive, CancellationToken ct)
        {
            string? roleFilter = null;
            if (!string.IsNullOrWhiteSpace(role))
            {
                roleFilter = UserValidator.NormalizeRole(role);
                if (roleFilter == null) return Problem400(UserValidator.RoleError);
            }

            var users = await _repo.SearchAsync(keyword, roleFilter, isActive, ct);
            return Ok(users.Select(ToDto).ToList());
        }

        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            var user = await _repo.GetByIdAsync(id, ct);
            return user == null ? NotFound404() : Ok(ToDto(user));
        }

        /// <summary>Thêm tài khoản nhân viên. Mật khẩu được băm BCrypt (cost 11) như T14.</summary>
        [HttpPost]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Create([FromBody] CreateUserRequest request, CancellationToken ct)
        {
            string username = (request.Username ?? "").Trim();
            string fullName = (request.FullName ?? "").Trim();
            string? email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
            string? role = UserValidator.NormalizeRole(request.Role);

            var errors = new List<string?>
            {
                UserValidator.ValidateUsername(username),
                UserValidator.ValidateFullName(fullName),
                UserValidator.ValidateEmail(email),
                UserValidator.ValidatePassword(request.Password),
                role == null ? UserValidator.RoleError : null
            }.OfType<string>().ToList();
            if (errors.Count > 0) return Problem400(string.Join(" ", errors));

            UserRecord created;
            try
            {
                created = await _repo.InsertAsync(new UserRecord
                {
                    Username = username,
                    FullName = fullName,
                    Email = email,
                    Role = role!,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, workFactor: 11)
                }, ct);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return ex.ConstraintName == "ux_users_email_lower"
                    ? Conflict409("Trùng email", "Email này đã được dùng cho một tài khoản khác.")
                    : Conflict409("Trùng tên đăng nhập", $"Tên đăng nhập \"{username}\" đã tồn tại.");
            }

            return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
        }

        /// <summary>Khóa (isActive = false) hoặc mở khóa tài khoản. Admin không tự khóa mình.</summary>
        [HttpPut("{id:guid}/status")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateUserStatusRequest request, CancellationToken ct)
        {
            if (request.IsActive is not bool isActive)
                return Problem400("Thiếu trường isActive (true = mở khóa, false = khóa).");
            if (IsSelf(id) && !isActive)
                return Problem400("Bạn không thể tự khóa tài khoản của chính mình.");

            var user = await _repo.SetActiveAsync(id, isActive, ct);
            if (user == null) return NotFound404();

            _sessions.Invalidate(id);
            return Ok(ToDto(user));
        }

        /// <summary>Gán vai trò. Admin không tự đổi vai trò của mình (tránh mất quyền quản trị).</summary>
        [HttpPut("{id:guid}/role")]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateUserRoleRequest request, CancellationToken ct)
        {
            string? role = UserValidator.NormalizeRole(request.Role);
            if (role == null) return Problem400(UserValidator.RoleError);
            if (IsSelf(id) && role != User.GetRoleName())
                return Problem400("Bạn không thể tự đổi vai trò của chính mình.");

            var user = await _repo.SetRoleAsync(id, role, ct);
            if (user == null) return NotFound404();

            _sessions.Invalidate(id);
            return Ok(ToDto(user));
        }

        /// <summary>Đặt lại mật khẩu cho nhân viên quên mật khẩu (không cần mật khẩu cũ).</summary>
        [HttpPost("{id:guid}/reset-password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetPasswordRequest request, CancellationToken ct)
        {
            if (IsSelf(id))
                return Problem400("Hãy dùng chức năng Đổi mật khẩu cho tài khoản của chính bạn.");

            string? error = UserValidator.ValidatePassword(request.NewPassword);
            if (error != null) return Problem400(error);

            if (await _repo.GetByIdAsync(id, ct) == null) return NotFound404();

            string hash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 11);
            await _repo.UpdatePasswordAsync(id, hash, ct);

            _sessions.Invalidate(id);
            return Ok(new { message = "Đã đặt lại mật khẩu." });
        }

        private bool IsSelf(Guid id) => User.GetUserId() == id;

        private static UserDto ToDto(UserRecord u) => AuthService.MapToDto(u);

        private ObjectResult Problem400(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest,
                    title: "Dữ liệu không hợp lệ", instance: HttpContext.Request.Path);

        private ObjectResult Conflict409(string title, string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status409Conflict,
                    title: title, instance: HttpContext.Request.Path);

        private ObjectResult NotFound404() =>
            Problem(detail: "Không tìm thấy tài khoản người dùng.", statusCode: StatusCodes.Status404NotFound,
                    title: "Không tìm thấy tài khoản", instance: HttpContext.Request.Path);
    }
}
