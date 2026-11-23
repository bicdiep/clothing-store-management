using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Data;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;

namespace catstume.Api.Services.Ai.Audit
{
    /// <summary>
    /// U16 - Ghi nhật ký mỗi lần Trợ lý AI gọi tool xuống bảng ai_audit_logs (002_final.sql):
    /// người dùng, vai trò lúc gọi, tên tool, tham số (jsonb), allowed/denied và lý do từ chối.
    /// AiAuditEntry đã chuẩn hóa dữ liệu khớp các ràng buộc CHECK của bảng.
    /// </summary>
    public sealed class PgAiAuditLogger : IAiAuditLogger
    {
        private const string InsertSql = @"
            INSERT INTO ai_audit_logs (user_id, user_role, tool_name, parameters, status, deny_reason)
            VALUES (@userId, @role, @tool, CAST(@params AS JSONB), @status, @denyReason)";

        private readonly IDbConnectionFactory _factory;
        private readonly ILogger<PgAiAuditLogger> _logger;

        public PgAiAuditLogger(IDbConnectionFactory factory, ILogger<PgAiAuditLogger> logger)
        {
            _factory = factory;
            _logger = logger;
        }

        public async Task LogAsync(AiAuditEntry entry, CancellationToken ct = default)
        {
            // Không dùng token của request: người dùng hủy request giữa chừng thì nhật ký vẫn phải được ghi.
            await using var conn = await _factory.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(InsertSql, conn);
            cmd.Parameters.Add("userId", NpgsqlDbType.Uuid).Value = entry.UserId;
            cmd.Parameters.AddWithValue("role", entry.UserRole);
            cmd.Parameters.AddWithValue("tool", entry.ToolName);
            cmd.Parameters.AddWithValue("params", entry.ParametersJson);
            cmd.Parameters.AddWithValue("status", entry.Status);
            cmd.Parameters.Add("denyReason", NpgsqlDbType.Varchar).Value = (object?)entry.DenyReason ?? System.DBNull.Value;
            await cmd.ExecuteNonQueryAsync(CancellationToken.None);

            _logger.LogInformation(
                "AI audit saved | UserId={UserId} Role={Role} Tool={Tool} Status={Status}",
                entry.UserId, entry.UserRole, entry.ToolName, entry.Status);
        }
    }
}
