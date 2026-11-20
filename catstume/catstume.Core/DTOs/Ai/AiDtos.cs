using System.Collections.Generic;
using System.Text.Json;

namespace catstume.Core.DTOs.Ai
{
    /// <summary>Yêu cầu gửi câu hỏi tới Trợ lý AI (POST /api/ai/chat).</summary>
    public class AiChatRequest
    {
        /// <summary>Câu hỏi hiện tại của người dùng (bắt buộc, tối đa 2000 ký tự).</summary>
        public string? Message { get; set; }

        /// <summary>Lịch sử hội thoại gần nhất (chỉ chấp nhận role "user" hoặc "assistant").</summary>
        public List<AiChatMessageDto>? History { get; set; }
    }

    /// <summary>Một tin nhắn trong lịch sử hội thoại giữa người dùng và Trợ lý AI.</summary>
    public class AiChatMessageDto
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

    /// <summary>Phản hồi chuẩn từ POST /api/ai/chat cho WinUI Client (D13) và K15.</summary>
    public class AiChatResponse
    {
        public string Reply { get; set; } = string.Empty;
        public List<AiToolTraceDto> ToolCalls { get; set; } = new();
        public bool HasDeniedTools { get; set; }
        public AiPendingActionDto? PendingAction { get; set; }
        public string Model { get; set; } = string.Empty;
    }

    /// <summary>Thông tin dấu vết từng lần AI gọi tool (hiển thị trên UI chat D13 và đối chiếu kiểm quyền).</summary>
    public class AiToolTraceDto
    {
        public string ToolName { get; set; } = string.Empty;
        public JsonElement? Arguments { get; set; }

        /// <summary>"allowed" | "denied" | "error" (khớp quy ước bảng ai_audit_logs).</summary>
        public string Status { get; set; } = string.Empty;

        public string? DenyReason { get; set; }
        public string? Summary { get; set; }
    }

    /// <summary>
    /// Đề xuất hành động cần người dùng xác nhận trước khi thực thi (hợp đồng dự phòng cho K15 - create_order và D13).
    /// </summary>
    public class AiPendingActionDto
    {
        public string ActionType { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public JsonElement? Payload { get; set; }
    }

    /// <summary>Mô tả một tool AI và trạng thái được phép dùng của vai trò đang đăng nhập (GET /api/ai/tools).</summary>
    public class AiToolInfoDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> AllowedRoles { get; set; } = new();
        public bool IsAllowed { get; set; }
        public bool IsProposalOnly { get; set; }
    }
}
