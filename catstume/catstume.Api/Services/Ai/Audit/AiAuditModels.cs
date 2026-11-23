using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace catstume.Api.Services.Ai.Audit
{
    /// <summary>
    /// Bản ghi nhật ký gọi tool AI, khớp 100% cột và ràng buộc CHECK của bảng ai_audit_logs (002_final.sql).
    /// </summary>
    public sealed class AiAuditEntry
    {
        public const string StatusAllowed = "allowed";
        public const string StatusDenied = "denied";

        public Guid UserId { get; }
        public string UserRole { get; }
        public string ToolName { get; }

        /// <summary>Luôn là chuỗi JSON object hợp lệ (khớp CHECK jsonb_typeof(parameters) = 'object').</summary>
        public string ParametersJson { get; }

        /// <summary>"allowed" hoặc "denied" (khớp CHECK status IN ('allowed', 'denied')).</summary>
        public string Status { get; }

        /// <summary>Bắt buộc khác rỗng (<= 500 ký tự) khi denied; bắt buộc null khi allowed.</summary>
        public string? DenyReason { get; }

        private AiAuditEntry(Guid userId, string userRole, string toolName, string parametersJson, string status, string? denyReason)
        {
            UserId = userId;
            UserRole = userRole;
            ToolName = toolName;
            ParametersJson = NormalizeParametersObject(parametersJson);
            Status = status;
            DenyReason = denyReason;
        }

        public static AiAuditEntry Allowed(AiUserContext user, string toolName, string? parametersJson) =>
            new(user.UserId, user.RoleName, SanitizeToolName(toolName), parametersJson ?? "{}", StatusAllowed, null);

        public static AiAuditEntry Denied(AiUserContext user, string toolName, string? parametersJson, string denyReason)
        {
            string reason = string.IsNullOrWhiteSpace(denyReason)
                ? "Không đủ quyền thực thi công cụ này."
                : denyReason.Trim();
            if (reason.Length > 500) reason = reason.Substring(0, 500);

            return new(user.UserId, user.RoleName, SanitizeToolName(toolName), parametersJson ?? "{}", StatusDenied, reason);
        }

        private static string SanitizeToolName(string toolName)
        {
            string clean = string.IsNullOrWhiteSpace(toolName) ? "unknown_tool" : toolName.Trim();
            return clean.Length > 100 ? clean.Substring(0, 100) : clean;
        }

        private static string NormalizeParametersObject(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "{}";
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    return doc.RootElement.GetRawText();
                }
            }
            catch (JsonException)
            {
                // Rơi về object rỗng nếu tham số không phải JSON object hợp lệ
            }
            return "{}";
        }
    }

    /// <summary>
    /// Hook ghi nhật ký gọi tool AI.
    /// Mặc định dùng PgAiAuditLogger (U16) ghi xuống bảng ai_audit_logs;
    /// LoggingAiAuditLogger (K14) chỉ ghi ra log console, giữ lại để chạy thử khi không có DB.
    /// </summary>
    public interface IAiAuditLogger
    {
        Task LogAsync(AiAuditEntry entry, CancellationToken ct = default);
    }

    public sealed class LoggingAiAuditLogger : IAiAuditLogger
    {
        private readonly ILogger<LoggingAiAuditLogger> _logger;

        public LoggingAiAuditLogger(ILogger<LoggingAiAuditLogger> logger)
        {
            _logger = logger;
        }

        public Task LogAsync(AiAuditEntry entry, CancellationToken ct = default)
        {
            if (entry.Status == AiAuditEntry.StatusDenied)
            {
                _logger.LogWarning(
                    "AI tool DENIED | UserId={UserId} Role={Role} Tool={Tool} Params={Params} Reason={Reason}",
                    entry.UserId, entry.UserRole, entry.ToolName, entry.ParametersJson, entry.DenyReason);
            }
            else
            {
                _logger.LogInformation(
                    "AI tool ALLOWED | UserId={UserId} Role={Role} Tool={Tool} Params={Params}",
                    entry.UserId, entry.UserRole, entry.ToolName, entry.ParametersJson);
            }
            return Task.CompletedTask;
        }
    }
}
