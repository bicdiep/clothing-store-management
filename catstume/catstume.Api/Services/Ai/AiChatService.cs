using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Services.Ai.Audit;
using catstume.Api.Services.Ai.Llm;
using catstume.Api.Services.Ai.Tools;
using catstume.Core.DTOs.Ai;
using Microsoft.Extensions.Logging;

namespace catstume.Api.Services.Ai
{
    public interface IAiChatService
    {
        Task<AiChatResponse> ChatAsync(AiChatRequest request, AiUserContext user, CancellationToken ct = default);
        List<AiToolInfoDto> GetAvailableTools(AiUserContext user);
    }

    /// <summary>
    /// Điều phối hội thoại AI: nạp System Prompt theo vai trò, thực thi vòng lặp gọi tool,
    /// áp dụng Server RBAC Gate trước khi chạy tool và ghi nhật ký qua IAiAuditLogger.
    /// </summary>
    public sealed class AiChatService : IAiChatService
    {
        public const int MaxMessageLength = 2000;
        public const int MaxHistoryMessages = 10;

        private readonly ILlmClient _llmClient;
        private readonly AiToolRegistry _toolRegistry;
        private readonly IAiAuditLogger _auditLogger;
        private readonly LlmOptions _options;
        private readonly ILogger<AiChatService> _logger;

        public AiChatService(
            ILlmClient llmClient,
            AiToolRegistry toolRegistry,
            IAiAuditLogger auditLogger,
            LlmOptions options,
            ILogger<AiChatService> logger)
        {
            _llmClient = llmClient;
            _toolRegistry = toolRegistry;
            _auditLogger = auditLogger;
            _options = options;
            _logger = logger;
        }

        public List<AiToolInfoDto> GetAvailableTools(AiUserContext user) =>
            _toolRegistry.GetToolInfosForRole(user.Role);

        public async Task<AiChatResponse> ChatAsync(AiChatRequest request, AiUserContext user, CancellationToken ct = default)
        {
            string message = (request.Message ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(message))
            {
                throw new ArgumentException("Nội dung câu hỏi không được để trống.");
            }
            if (message.Length > MaxMessageLength)
            {
                throw new ArgumentException($"Nội dung câu hỏi tối đa {MaxMessageLength} ký tự.");
            }

            var messages = BuildInitialMessages(message, request.History, user);
            var toolDefs = _toolRegistry.GetLlmDefinitions();
            var toolTraces = new List<AiToolTraceDto>();
            AiPendingActionDto? pendingAction = null;
            bool hasDeniedTools = false;
            string modelUsed = _options.IsMockProvider ? MockLlmClient.MockModelName : _options.Model;

            int maxIterations = Math.Clamp(_options.MaxToolIterations, 1, 10);
            bool toolsLockedDueToDenial = false;

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                var activeTools = toolsLockedDueToDenial
                    ? Array.Empty<LlmToolDefinition>()
                    : toolDefs;

                var completion = await _llmClient.CompleteAsync(messages, activeTools, ct);
                if (!string.IsNullOrWhiteSpace(completion.Model))
                {
                    modelUsed = completion.Model;
                }

                if (!completion.HasToolCalls)
                {
                    return new AiChatResponse
                    {
                        Reply = string.IsNullOrWhiteSpace(completion.Content)
                            ? "Tôi chưa thể tạo câu trả lời phù hợp. Vui lòng thử đặt câu hỏi cụ thể hơn."
                            : completion.Content,
                        ToolCalls = toolTraces,
                        HasDeniedTools = hasDeniedTools,
                        PendingAction = pendingAction,
                        Model = modelUsed
                    };
                }

                messages.Add(new LlmMessage
                {
                    Role = "assistant",
                    Content = string.IsNullOrWhiteSpace(completion.Content) ? null : completion.Content,
                    ToolCalls = completion.ToolCalls
                });

                foreach (var call in completion.ToolCalls)
                {
                    var (toolResultJson, trace, action, wasDenied) = await ExecuteSingleToolCallAsync(call, user, ct);
                    toolTraces.Add(trace);

                    if (wasDenied)
                    {
                        hasDeniedTools = true;
                        toolsLockedDueToDenial = true;
                    }

                    if (action != null)
                    {
                        pendingAction = action;
                    }

                    messages.Add(new LlmMessage
                    {
                        Role = "tool",
                        ToolCallId = call.Id,
                        Name = call.Name,
                        Content = toolResultJson
                    });
                }
            }

            // Nếu đã chạm trần số vòng gọi tool mà LLM vẫn yêu cầu thêm tool -> gọi lượt tổng hợp cuối không kèm tools
            var finalCompletion = await _llmClient.CompleteAsync(messages, Array.Empty<LlmToolDefinition>(), ct);
            if (!string.IsNullOrWhiteSpace(finalCompletion.Model))
            {
                modelUsed = finalCompletion.Model;
            }

            return new AiChatResponse
            {
                Reply = string.IsNullOrWhiteSpace(finalCompletion.Content)
                    ? "Tôi đã thu thập dữ liệu nhưng vượt quá số lượt gọi công cụ cho phép. Vui lòng thu hẹp câu hỏi của bạn."
                    : finalCompletion.Content,
                ToolCalls = toolTraces,
                HasDeniedTools = hasDeniedTools,
                PendingAction = pendingAction,
                Model = modelUsed
            };
        }

        private async Task<(string ResultJson, AiToolTraceDto Trace, AiPendingActionDto? PendingAction, bool WasDenied)>
            ExecuteSingleToolCallAsync(LlmToolCall call, AiUserContext user, CancellationToken ct)
        {
            string toolName = call.Name?.Trim() ?? string.Empty;
            var (parsedArgs, normalizedArgsJson, argsValid, parseError) = ParseArgumentsObject(call.ArgumentsJson);

            if (!_toolRegistry.TryGetTool(toolName, out var tool))
            {
                string unknownMsg = $"Công cụ '{toolName}' không tồn tại trong hệ thống.";
                await SafeAuditAsync(AiAuditEntry.Denied(user, toolName, normalizedArgsJson, unknownMsg), ct);

                var trace = new AiToolTraceDto
                {
                    ToolName = toolName,
                    Arguments = parsedArgs,
                    Status = "error",
                    DenyReason = unknownMsg,
                    Summary = unknownMsg
                };
                string payload = JsonSerializer.Serialize(new { status = "error", error = "UNKNOWN_TOOL", message = unknownMsg });
                return (payload, trace, null, false);
            }

            // === SERVER RBAC GATE: Kiểm quyền vai trò TRƯỚC KHI thực thi tool ===
            if (!_toolRegistry.IsAllowed(tool, user.Role))
            {
                string allowedList = string.Join(", ", tool.AllowedRoles.Select(r => r.ToString()));
                string denyReason = $"Vai trò {user.RoleName} không có quyền sử dụng công cụ '{tool.Name}' (chỉ dành cho: {allowedList}).";

                await SafeAuditAsync(AiAuditEntry.Denied(user, tool.Name, normalizedArgsJson, denyReason), ct);

                var deniedTrace = new AiToolTraceDto
                {
                    ToolName = tool.Name,
                    Arguments = parsedArgs,
                    Status = AiAuditEntry.StatusDenied,
                    DenyReason = denyReason,
                    Summary = "Bị từ chối do không đủ quyền."
                };

                string deniedPayload = JsonSerializer.Serialize(new
                {
                    status = AiAuditEntry.StatusDenied,
                    error = "FORBIDDEN",
                    tool = tool.Name,
                    role = user.RoleName,
                    message = denyReason
                });

                return (deniedPayload, deniedTrace, null, true);
            }

            if (!argsValid)
            {
                string invalidMsg = $"Tham số gọi công cụ '{tool.Name}' không hợp lệ: {parseError}";
                // U16: tool không được chạy vì tham số sai -> vẫn ghi nhật ký (denied kèm lý do)
                await SafeAuditAsync(AiAuditEntry.Denied(user, tool.Name, normalizedArgsJson, invalidMsg), ct);
                var invalidTrace = new AiToolTraceDto
                {
                    ToolName = tool.Name,
                    Arguments = parsedArgs,
                    Status = "error",
                    Summary = invalidMsg
                };
                string invalidPayload = JsonSerializer.Serialize(new { status = "error", error = "INVALID_ARGUMENTS", message = invalidMsg });
                return (invalidPayload, invalidTrace, null, false);
            }

            // Đủ quyền -> ghi audit "allowed" và thực thi qua tầng Repository/Service
            await SafeAuditAsync(AiAuditEntry.Allowed(user, tool.Name, normalizedArgsJson), ct);

            try
            {
                var result = await tool.ExecuteAsync(parsedArgs!.Value, user, ct);
                bool wasDenied = string.Equals(result.Status, AiAuditEntry.StatusDenied, StringComparison.OrdinalIgnoreCase);
                if (wasDenied)
                {
                    await SafeAuditAsync(AiAuditEntry.Denied(user, tool.Name, normalizedArgsJson, result.DenyReason ?? result.Summary), ct);
                }

                var trace = new AiToolTraceDto
                {
                    ToolName = tool.Name,
                    Arguments = parsedArgs,
                    Status = result.Status,
                    DenyReason = result.DenyReason,
                    Summary = result.Summary
                };
                return (result.PayloadJson, trace, result.PendingAction, wasDenied);
            }
            catch (ArgumentException ex)
            {
                var errTrace = new AiToolTraceDto
                {
                    ToolName = tool.Name,
                    Arguments = parsedArgs,
                    Status = "error",
                    Summary = ex.Message
                };
                string errPayload = JsonSerializer.Serialize(new { status = "error", error = "INVALID_ARGUMENTS", message = ex.Message });
                return (errPayload, errTrace, null, false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI tool '{ToolName}' execution failed for user {UserId}.", tool.Name, user.UserId);
                string safeMsg = $"Không thể thực thi công cụ '{tool.Name}' lúc này.";
                var errTrace = new AiToolTraceDto
                {
                    ToolName = tool.Name,
                    Arguments = parsedArgs,
                    Status = "error",
                    Summary = safeMsg
                };
                string errPayload = JsonSerializer.Serialize(new { status = "error", error = "TOOL_EXECUTION_FAILED", message = safeMsg });
                return (errPayload, errTrace, null, false);
            }
        }

        private async Task SafeAuditAsync(AiAuditEntry entry, CancellationToken ct)
        {
            try
            {
                await _auditLogger.LogAsync(entry, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to write AI audit log for tool '{ToolName}'.", entry.ToolName);
            }
        }

        private static List<LlmMessage> BuildInitialMessages(
            string currentMessage,
            List<AiChatMessageDto>? history,
            AiUserContext user)
        {
            var list = new List<LlmMessage>
            {
                new() { Role = "system", Content = AiPromptBuilder.BuildSystemPrompt(user) }
            };

            if (history is { Count: > 0 })
            {
                // Chỉ giữ tin nhắn user/assistant, loại bỏ mọi role "system"/"tool" gửi từ client (chống prompt injection)
                var validHistory = history
                    .Where(h => h != null && !string.IsNullOrWhiteSpace(h.Content))
                    .Where(h => string.Equals(h.Role, "user", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(h.Role, "assistant", StringComparison.OrdinalIgnoreCase))
                    .TakeLast(MaxHistoryMessages);

                foreach (var item in validHistory)
                {
                    string text = item.Content.Trim();
                    if (text.Length > MaxMessageLength) text = text.Substring(0, MaxMessageLength);

                    list.Add(new LlmMessage
                    {
                        Role = item.Role.Trim().ToLowerInvariant(),
                        Content = text
                    });
                }
            }

            list.Add(new LlmMessage
            {
                Role = "user",
                Content = currentMessage
            });

            return list;
        }

        private static (JsonElement? Element, string NormalizedJson, bool IsValid, string? Error) ParseArgumentsObject(string? rawJson)
        {
            string text = string.IsNullOrWhiteSpace(rawJson) ? "{}" : rawJson.Trim();
            try
            {
                using var doc = JsonDocument.Parse(text);
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    using var emptyDoc = JsonDocument.Parse("{}");
                    return (emptyDoc.RootElement.Clone(), "{}", false, "Tham số phải là JSON object.");
                }
                var clone = doc.RootElement.Clone();
                return (clone, clone.GetRawText(), true, null);
            }
            catch (JsonException ex)
            {
                using var emptyDoc = JsonDocument.Parse("{}");
                return (emptyDoc.RootElement.Clone(), "{}", false, ex.Message);
            }
        }
    }
}
