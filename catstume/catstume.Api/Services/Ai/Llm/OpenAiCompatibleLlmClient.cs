using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace catstume.Api.Services.Ai.Llm
{
    /// <summary>
    /// Client gọi LLM theo chuẩn OpenAI Chat Completions + Tool Calling.
    /// Tương thích trực tiếp Google Gemini OpenAI-compatible endpoint (mặc định), Groq, OpenRouter, OpenAI, Ollama.
    /// </summary>
    public sealed class OpenAiCompatibleLlmClient : ILlmClient
    {
        public const string HttpClientName = "LlmClient";

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly LlmOptions _options;
        private readonly ILogger<OpenAiCompatibleLlmClient> _logger;

        public OpenAiCompatibleLlmClient(
            IHttpClientFactory httpClientFactory,
            LlmOptions options,
            ILogger<OpenAiCompatibleLlmClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
            _logger = logger;
        }

        public async Task<LlmCompletionResult> CompleteAsync(
            IReadOnlyList<LlmMessage> messages,
            IReadOnlyList<LlmToolDefinition> tools,
            CancellationToken ct = default)
        {
            ValidateConfiguration();

            var payload = BuildPayload(messages, tools);
            string requestJson = JsonSerializer.Serialize(payload, SerializerOptions);

            using var request = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl)
            {
                Content = new StringContent(requestJson, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);

            var client = _httpClientFactory.CreateClient(HttpClientName);

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, ct);
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "LLM request timed out after {Seconds}s.", _options.TimeoutSeconds);
                throw new LlmServiceException(
                    "Dịch vụ AI phản hồi quá thời gian quy định. Vui lòng thử lại sau.", 503, ex);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Failed to reach LLM endpoint {BaseUrl}.", _options.BaseUrl);
                throw new LlmServiceException(
                    "Không thể kết nối tới dịch vụ AI. Vui lòng kiểm tra kết nối mạng và cấu hình LLM_BASE_URL.", 503, ex);
            }

            using (response)
            {
                string responseBody = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    ThrowMappedUpstreamError(response.StatusCode, responseBody);
                }

                return ParseResponse(responseBody);
            }
        }

        private void ValidateConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_options.BaseUrl))
            {
                throw new LlmServiceException(
                    "Trợ lý AI chưa được cấu hình địa chỉ dịch vụ (LLM_BASE_URL) trong .env.");
            }

            if (string.IsNullOrWhiteSpace(_options.ApiKey) ||
                _options.ApiKey.Equals("your_llm_api_key_here", StringComparison.OrdinalIgnoreCase))
            {
                throw new LlmServiceException(
                    "Trợ lý AI chưa được cấu hình khóa API (LLM_API_KEY) trong file .env trên máy chủ.");
            }
        }

        private Dictionary<string, object?> BuildPayload(
            IReadOnlyList<LlmMessage> messages,
            IReadOnlyList<LlmToolDefinition> tools)
        {
            var wireMessages = new List<Dictionary<string, object?>>(messages.Count);
            foreach (var msg in messages)
            {
                var item = new Dictionary<string, object?>
                {
                    ["role"] = msg.Role,
                    ["content"] = msg.Content
                };

                if (!string.IsNullOrWhiteSpace(msg.ToolCallId))
                {
                    item["tool_call_id"] = msg.ToolCallId;
                }

                if (!string.IsNullOrWhiteSpace(msg.Name))
                {
                    item["name"] = msg.Name;
                }

                if (msg.ToolCalls is { Count: > 0 })
                {
                    var calls = new List<Dictionary<string, object?>>(msg.ToolCalls.Count);
                    foreach (var tc in msg.ToolCalls)
                    {
                        var callObj = new Dictionary<string, object?>
                        {
                            ["id"] = tc.Id,
                            ["type"] = "function",
                            ["function"] = new
                            {
                                name = tc.Name,
                                arguments = string.IsNullOrWhiteSpace(tc.ArgumentsJson) ? "{}" : tc.ArgumentsJson
                            }
                        };

                        if (tc.ExtraContent.HasValue)
                        {
                            callObj["extra_content"] = tc.ExtraContent.Value;
                        }

                        calls.Add(callObj);
                    }
                    item["tool_calls"] = calls;
                }

                wireMessages.Add(item);
            }

            var payload = new Dictionary<string, object?>
            {
                ["model"] = _options.Model,
                ["messages"] = wireMessages,
                ["temperature"] = 0.2
            };

            if (tools.Count > 0)
            {
                var wireTools = new List<object>(tools.Count);
                foreach (var tool in tools)
                {
                    wireTools.Add(new
                    {
                        type = "function",
                        function = new
                        {
                            name = tool.Name,
                            description = tool.Description,
                            parameters = tool.ParametersSchema
                        }
                    });
                }
                payload["tools"] = wireTools;
                payload["tool_choice"] = "auto";
            }

            return payload;
        }

        private LlmCompletionResult ParseResponse(string responseBody)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;

                string model = root.TryGetProperty("model", out var modelEl) && modelEl.ValueKind == JsonValueKind.String
                    ? modelEl.GetString() ?? _options.Model
                    : _options.Model;

                if (!root.TryGetProperty("choices", out var choices) ||
                    choices.ValueKind != JsonValueKind.Array ||
                    choices.GetArrayLength() == 0)
                {
                    throw new LlmServiceException("Dịch vụ AI trả về phản hồi rỗng.");
                }

                var message = choices[0].GetProperty("message");
                string content = message.TryGetProperty("content", out var contentEl) && contentEl.ValueKind == JsonValueKind.String
                    ? contentEl.GetString() ?? string.Empty
                    : string.Empty;

                var toolCalls = new List<LlmToolCall>();
                if (message.TryGetProperty("tool_calls", out var callsEl) && callsEl.ValueKind == JsonValueKind.Array)
                {
                    int idx = 0;
                    foreach (var call in callsEl.EnumerateArray())
                    {
                        idx++;
                        string id = call.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String
                            ? idEl.GetString() ?? $"call_{idx}"
                            : $"call_{idx}";

                        if (!call.TryGetProperty("function", out var fnEl)) continue;

                        string name = fnEl.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String
                            ? nameEl.GetString() ?? string.Empty
                            : string.Empty;

                        string argsJson = "{}";
                        if (fnEl.TryGetProperty("arguments", out var argsEl))
                        {
                            argsJson = argsEl.ValueKind == JsonValueKind.String
                                ? (argsEl.GetString() ?? "{}")
                                : argsEl.GetRawText();
                        }

                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            JsonElement? extraContent = call.TryGetProperty("extra_content", out var extraEl)
                                ? extraEl.Clone()
                                : null;

                            toolCalls.Add(new LlmToolCall
                            {
                                Id = id,
                                Name = name.Trim(),
                                ArgumentsJson = string.IsNullOrWhiteSpace(argsJson) ? "{}" : argsJson,
                                ExtraContent = extraContent
                            });
                        }
                    }
                }

                return new LlmCompletionResult
                {
                    Content = content.Trim(),
                    ToolCalls = toolCalls,
                    Model = model
                };
            }
            catch (LlmServiceException)
            {
                throw;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Invalid JSON received from LLM provider.");
                throw new LlmServiceException("Không đọc được phản hồi từ dịch vụ AI.", 503, ex);
            }
        }

        private void ThrowMappedUpstreamError(HttpStatusCode statusCode, string body)
        {
            string snippet = body.Length > 300 ? body.Substring(0, 300) : body;
            _logger.LogWarning("LLM upstream error HTTP {StatusCode}: {Snippet}", (int)statusCode, snippet);

            string message = statusCode switch
            {
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                    "Khóa API của dịch vụ AI (LLM_API_KEY) không hợp lệ hoặc bị từ chối truy cập.",
                HttpStatusCode.TooManyRequests =>
                    "Dịch vụ AI đang quá tải hoặc tạm hết hạn mức miễn phí. Vui lòng thử lại sau ít phút.",
                HttpStatusCode.BadRequest =>
                    "Yêu cầu gửi tới dịch vụ AI không hợp lệ (kiểm tra lại LLM_MODEL và LLM_BASE_URL trong .env).",
                _ =>
                    $"Dịch vụ AI tạm thời không phản hồi (HTTP {(int)statusCode}). Vui lòng thử lại sau."
            };

            throw new LlmServiceException(message, 503);
        }
    }
}
