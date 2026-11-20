using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace catstume.Api.Services.Ai.Llm
{
    public sealed class LlmMessage
    {
        public string Role { get; set; } = string.Empty; // "system" | "user" | "assistant" | "tool"
        public string? Content { get; set; }
        public string? Name { get; set; }
        public string? ToolCallId { get; set; }
        public List<LlmToolCall>? ToolCalls { get; set; }
    }

    public sealed class LlmToolDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public object ParametersSchema { get; set; } = new { type = "object", properties = new { } };
    }

    public sealed class LlmToolCall
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ArgumentsJson { get; set; } = "{}";

        /// <summary>Giữ lại extra_content (vd thought_signature của Gemini 3.x) khi gửi ngược tool_calls ở lượt kế tiếp.</summary>
        public JsonElement? ExtraContent { get; set; }
    }

    public sealed class LlmCompletionResult
    {
        public string Content { get; set; } = string.Empty;
        public List<LlmToolCall> ToolCalls { get; set; } = new();
        public string Model { get; set; } = string.Empty;
        public bool HasToolCalls => ToolCalls.Count > 0;
    }

    /// <summary>Ngoại lệ khi gọi nhà cung cấp LLM gặp lỗi cấu hình, giới hạn hạn mức hoặc sự cố mạng.</summary>
    public sealed class LlmServiceException : Exception
    {
        public int StatusCode { get; }

        public LlmServiceException(string message, int statusCode = 503, Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
        }
    }

    public interface ILlmClient
    {
        Task<LlmCompletionResult> CompleteAsync(
            IReadOnlyList<LlmMessage> messages,
            IReadOnlyList<LlmToolDefinition> tools,
            CancellationToken ct = default);
    }
}
