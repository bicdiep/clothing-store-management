using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Authorization;
using catstume.Api.Services.Ai;
using catstume.Api.Services.Ai.Llm;
using catstume.Core.DTOs.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    /// <summary>
    /// K14 – Trợ lý AI sử dụng dữ liệu thật và kiểm quyền RBAC theo vai trò ở tầng server.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.AllRoles)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public class AiController : ControllerBase
    {
        private readonly IAiChatService _aiChatService;

        public AiController(IAiChatService aiChatService)
        {
            _aiChatService = aiChatService;
        }

        /// <summary>
        /// Gửi câu hỏi tới Trợ lý AI. Máy chủ xác định vai trò từ JWT, chạy vòng lặp tool-calling và kiểm quyền trước khi chạy tool.
        /// </summary>
        [HttpPost("chat")]
        [ProducesResponseType(typeof(AiChatResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> Chat([FromBody] AiChatRequest? request, CancellationToken ct)
        {
            var userContext = AiUserContext.FromPrincipal(User);
            if (userContext == null)
            {
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Chưa xác thực",
                    detail: "Token không chứa đầy đủ thông tin người dùng hoặc vai trò hợp lệ.",
                    instance: HttpContext.Request.Path);
            }

            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Yêu cầu không hợp lệ",
                    detail: "Nội dung câu hỏi (message) không được để trống.",
                    instance: HttpContext.Request.Path);
            }

            try
            {
                var response = await _aiChatService.ChatAsync(request, userContext, ct);
                return Ok(response);
            }
            catch (LlmServiceException ex)
            {
                return Problem(
                    statusCode: ex.StatusCode,
                    title: "Dịch vụ AI tạm thời gián đoạn",
                    detail: ex.Message,
                    instance: HttpContext.Request.Path);
            }
        }

        /// <summary>
        /// Danh sách công cụ AI đã đăng ký trên máy chủ kèm trạng thái được phép dùng của vai trò hiện tại.
        /// </summary>
        [HttpGet("tools")]
        [ProducesResponseType(typeof(List<AiToolInfoDto>), StatusCodes.Status200OK)]
        public IActionResult GetTools()
        {
            var userContext = AiUserContext.FromPrincipal(User);
            if (userContext == null)
            {
                return Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Chưa xác thực",
                    detail: "Token không chứa đầy đủ thông tin người dùng hoặc vai trò hợp lệ.",
                    instance: HttpContext.Request.Path);
            }

            return Ok(_aiChatService.GetAvailableTools(userContext));
        }
    }
}
