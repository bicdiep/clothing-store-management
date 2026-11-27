using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using catstume.Core.DTOs.Ai;

namespace catstume.Services
{
    /// <summary>
    /// D13 - Service giao tiếp với Web API AI (/api/ai/chat) cho WinUI Client.
    /// Quản lý lịch sử hội thoại cục bộ và gửi câu hỏi tới AI Core.
    /// </summary>
    public class AiClientService
    {
        private static AiClientService? _instance;
        public static AiClientService Instance => _instance ??= new AiClientService();

        private readonly IApiClient _apiClient;
        private readonly List<AiChatMessageDto> _history = new();

        public IReadOnlyList<AiChatMessageDto> History => _history;

        public AiClientService(IApiClient? apiClient = null)
        {
            _apiClient = apiClient ?? ApiClient.Instance;
        }

        /// <summary>
        /// Xóa sạch lịch sử hội thoại hiện tại.
        /// </summary>
        public void ClearHistory()
        {
            _history.Clear();
        }

        /// <summary>
        /// Gửi câu hỏi của người dùng tới AI và cập nhật lịch sử.
        /// </summary>
        public async Task<AiChatResponse?> SendMessageAsync(string message, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                throw new ArgumentException("Nội dung tin nhắn không được để trống.", nameof(message));
            }

            var req = new AiChatRequest
            {
                Message = message.Trim(),
                History = new List<AiChatMessageDto>(_history)
            };

            var res = await _apiClient.PostAsync<AiChatRequest, AiChatResponse>("ai/chat", req, ct);
            if (res != null)
            {
                _history.Add(new AiChatMessageDto { Role = "user", Content = message.Trim() });
                _history.Add(new AiChatMessageDto { Role = "assistant", Content = res.Reply });

                // Backend chỉ chấp nhận tối đa 10 tin nhắn gần nhất trong history
                while (_history.Count > 10)
                {
                    _history.RemoveAt(0);
                }
            }

            return res;
        }
    }
}
