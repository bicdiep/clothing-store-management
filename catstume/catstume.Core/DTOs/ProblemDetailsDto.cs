using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace catstume.Core.DTOs
{
    /// <summary>
    /// Model chuẩn RFC 7807 (ProblemDetails) phản hồi từ Web API khi có lỗi xảy ra.
    /// Giúp Client bóc tách mã lỗi, tiêu đề lỗi, chi tiết nghiệp vụ và traceId để gỡ lỗi.
    /// </summary>
    public class ProblemDetailsDto
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("status")]
        public int? Status { get; set; }

        [JsonPropertyName("detail")]
        public string? Detail { get; set; }

        [JsonPropertyName("instance")]
        public string? Instance { get; set; }

        [JsonPropertyName("traceId")]
        public string? TraceId { get; set; }

        [JsonExtensionData]
        public Dictionary<string, object>? Extensions { get; set; }
    }
}
