using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Services.Ai.Llm;
using catstume.Core.DTOs.Ai;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// Kết quả thực thi một công cụ (tool) AI ở tầng server.
    /// </summary>
    public sealed class AiToolExecutionResult
    {
        public string PayloadJson { get; init; } = "{}";
        public string Summary { get; init; } = string.Empty;
        public AiPendingActionDto? PendingAction { get; init; }
        public string Status { get; init; } = "allowed";
        public string? DenyReason { get; init; }

        public static AiToolExecutionResult Ok(object payload, string summary, AiPendingActionDto? pendingAction = null) =>
            new()
            {
                PayloadJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }),
                Summary = summary,
                PendingAction = pendingAction,
                Status = "allowed"
            };

        public static AiToolExecutionResult Denied(string reason, object? payload = null) =>
            new()
            {
                PayloadJson = payload != null
                    ? JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
                    : JsonSerializer.Serialize(new { status = "denied", error = "FORBIDDEN", message = reason }),
                Summary = reason,
                Status = "denied",
                DenyReason = reason
            };
    }

    /// <summary>
    /// Giao diện chuẩn cho mọi AI Tool trong Catstume (K14, K15, U16, D13).
    /// Để mở rộng tool mới: tạo class implement IAiTool và đăng ký AddScoped&lt;IAiTool, YourTool&gt;() trong Program.cs.
    /// </summary>
    public interface IAiTool
    {
        /// <summary>Tên tool định dạng snake_case (vd: get_products, get_low_stock, search_orders).</summary>
        string Name { get; }

        /// <summary>Mô tả rõ công dụng và phạm vi để LLM chọn đúng tool.</summary>
        string Description { get; }

        /// <summary>JSON Schema của tham số đầu vào (type = "object", properties = ...).</summary>
        object ParametersSchema { get; }

        /// <summary>Danh sách vai trò được phép chạy tool này (kiểm tra cưỡng chế tại Server RBAC Gate).</summary>
        IReadOnlyCollection<UserRole> AllowedRoles { get; }

        /// <summary>true nếu tool chỉ trả về đề xuất hành động cần người dùng xác nhận (dành cho K15 create_order).</summary>
        bool IsProposalOnly { get; }

        Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default);
    }

    /// <summary>
    /// Sổ đăng ký trung tâm cho toàn bộ AI Tool đã khai báo qua Dependency Injection.
    /// </summary>
    public sealed class AiToolRegistry
    {
        private readonly Dictionary<string, IAiTool> _tools;

        public AiToolRegistry(IEnumerable<IAiTool> tools)
        {
            _tools = new Dictionary<string, IAiTool>(StringComparer.OrdinalIgnoreCase);
            foreach (var tool in tools)
            {
                if (!string.IsNullOrWhiteSpace(tool.Name))
                {
                    _tools[tool.Name.Trim()] = tool;
                }
            }
        }

        public bool TryGetTool(string name, out IAiTool tool)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                tool = null!;
                return false;
            }
            return _tools.TryGetValue(name.Trim(), out tool!);
        }

        public bool IsAllowed(IAiTool tool, UserRole role) => tool.AllowedRoles.Contains(role);

        /// <summary>
        /// Trả toàn bộ định nghĩa tool cho LLM để khi người dùng hỏi vượt quyền,
        /// Server RBAC Gate chặn trực tiếp và ghi nhận dấu vết denied (cho UI D13 và ai_audit_logs U16).
        /// </summary>
        public IReadOnlyList<LlmToolDefinition> GetLlmDefinitions() =>
            _tools.Values
                .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .Select(t => new LlmToolDefinition
                {
                    Name = t.Name,
                    Description = t.Description,
                    ParametersSchema = t.ParametersSchema
                })
                .ToList();

        /// <summary>Danh sách metadata tool kèm cờ isAllowed cho vai trò hiện tại (GET /api/ai/tools).</summary>
        public List<AiToolInfoDto> GetToolInfosForRole(UserRole role) =>
            _tools.Values
                .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .Select(t => new AiToolInfoDto
                {
                    Name = t.Name,
                    Description = t.Description,
                    AllowedRoles = t.AllowedRoles.Select(r => r.ToString()).ToList(),
                    IsAllowed = t.AllowedRoles.Contains(role),
                    IsProposalOnly = t.IsProposalOnly
                })
                .ToList();
    }
}
