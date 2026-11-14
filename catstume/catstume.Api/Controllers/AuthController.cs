using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Services;
using catstume.Core.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Đăng nhập tài khoản bằng Username và Mật khẩu, nhận mã JWT Bearer Token.
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Yêu cầu không hợp lệ",
                    detail: "Tên đăng nhập và mật khẩu không được để trống.",
                    instance: HttpContext.Request.Path);
            }

            var (success, errorMessage, response) = await _authService.LoginAsync(request, ct);
            if (!success)
            {
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Xác thực thất bại",
                    detail: errorMessage ?? "Tên đăng nhập hoặc mật khẩu không chính xác.",
                    instance: HttpContext.Request.Path);
            }

            return Ok(response);
        }

        /// <summary>
        /// Đổi mật khẩu cho người dùng hiện đang đăng nhập (yêu cầu JWT).
        /// </summary>
        [HttpPost("change-password")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Chưa xác thực",
                    detail: "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.",
                    instance: HttpContext.Request.Path);
            }

            var (success, errorMessage) = await _authService.ChangePasswordAsync(userId, request, ct);
            if (!success)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Đổi mật khẩu thất bại",
                    detail: errorMessage ?? "Không thể thực hiện đổi mật khẩu.",
                    instance: HttpContext.Request.Path);
            }

            return Ok(new { message = "Đổi mật khẩu thành công." });
        }

        /// <summary>
        /// Lấy thông tin tài khoản của người dùng hiện đang đăng nhập (yêu cầu JWT).
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetCurrentUserProfile(CancellationToken ct)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            {
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Chưa xác thực",
                    detail: "Phiên đăng nhập không hợp lệ hoặc đã hết hạn.",
                    instance: HttpContext.Request.Path);
            }

            var profile = await _authService.GetCurrentUserProfileAsync(userId, ct);
            if (profile == null)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Không tìm thấy",
                    detail: "Không tìm thấy tài khoản người dùng tương ứng.",
                    instance: HttpContext.Request.Path);
            }

            return Ok(profile);
        }
    }
}
