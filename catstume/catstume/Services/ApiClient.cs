using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using catstume.Core;
using catstume.Core.DTOs;

namespace catstume.Services
{
    /// <summary>
    /// Thể hiện trung tâm chịu trách nhiệm kết nối và giao tiếp giữa WinUI Client và Web API.
    /// Tự động nạp Base URL, gắn JWT Token, chuyển đổi JSON và chuẩn hóa xử lý lỗi (RFC 7807 & Mất mạng).
    /// </summary>
    public class ApiClient : IApiClient
    {
        private static readonly Lazy<ApiClient> _lazyInstance = new(() => new ApiClient());
        public static ApiClient Instance => _lazyInstance.Value;

        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly object _tokenLock = new();

        private string _baseUrl;
        private string? _currentToken;

        public string BaseUrl
        {
            get => _baseUrl;
            set => _baseUrl = NormalizeBaseUrl(value);
        }

        public string? CurrentToken
        {
            get
            {
                lock (_tokenLock)
                {
                    return _currentToken;
                }
            }
        }

        public bool IsAuthenticated => !string.IsNullOrWhiteSpace(CurrentToken);

        public event Action? UnauthorizedOccurred;
        public event Action<string?>? ForbiddenOccurred;

        public ApiClient(HttpClient? httpClient = null, string? baseUrl = null)
        {
            _httpClient = httpClient ?? new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            string configUrl = baseUrl ?? AppConfig.Get("API_BASE_URL") ?? "http://localhost:5000/api";
            _baseUrl = NormalizeBaseUrl(configUrl);

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };
            _jsonOptions.Converters.Add(new JsonStringEnumConverter());
        }

        public void SetToken(string? token)
        {
            lock (_tokenLock)
            {
                _currentToken = string.IsNullOrWhiteSpace(token) ? null : token.Trim();
            }
        }

        public void ClearToken()
        {
            lock (_tokenLock)
            {
                _currentToken = null;
            }
        }

        public async Task<T?> GetAsync<T>(string endpoint, CancellationToken ct = default)
        {
            using var request = CreateRequest(HttpMethod.Get, endpoint);
            using var response = await SendRequestAsync(request, ct);
            return await ReadContentAsync<T>(response, ct);
        }

        public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest data, CancellationToken ct = default)
        {
            using var request = CreateRequestWithBody(HttpMethod.Post, endpoint, data);
            using var response = await SendRequestAsync(request, ct);
            return await ReadContentAsync<TResponse>(response, ct);
        }

        public async Task PostAsync<TRequest>(string endpoint, TRequest data, CancellationToken ct = default)
        {
            using var request = CreateRequestWithBody(HttpMethod.Post, endpoint, data);
            using var response = await SendRequestAsync(request, ct);
            await EnsureSuccessAsync(response, ct);
        }

        public async Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest data, CancellationToken ct = default)
        {
            using var request = CreateRequestWithBody(HttpMethod.Put, endpoint, data);
            using var response = await SendRequestAsync(request, ct);
            return await ReadContentAsync<TResponse>(response, ct);
        }

        public async Task PutAsync<TRequest>(string endpoint, TRequest data, CancellationToken ct = default)
        {
            using var request = CreateRequestWithBody(HttpMethod.Put, endpoint, data);
            using var response = await SendRequestAsync(request, ct);
            await EnsureSuccessAsync(response, ct);
        }

        public async Task<TResponse?> DeleteAsync<TResponse>(string endpoint, CancellationToken ct = default)
        {
            using var request = CreateRequest(HttpMethod.Delete, endpoint);
            using var response = await SendRequestAsync(request, ct);
            return await ReadContentAsync<TResponse>(response, ct);
        }

        public async Task DeleteAsync(string endpoint, CancellationToken ct = default)
        {
            using var request = CreateRequest(HttpMethod.Delete, endpoint);
            using var response = await SendRequestAsync(request, ct);
            await EnsureSuccessAsync(response, ct);
        }

        public async Task<bool> PingAsync(CancellationToken ct = default)
        {
            try
            {
                using var request = CreateRequest(HttpMethod.Get, "health");
                using var response = await _httpClient.SendAsync(request, ct);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private HttpRequestMessage CreateRequest(HttpMethod method, string endpoint)
        {
            var uri = BuildUri(endpoint);
            var request = new HttpRequestMessage(method, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            string? token = CurrentToken;
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return request;
        }

        private HttpRequestMessage CreateRequestWithBody<T>(HttpMethod method, string endpoint, T bodyData)
        {
            var request = CreateRequest(method, endpoint);
            string json = JsonSerializer.Serialize(bodyData, _jsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return request;
        }

        private async Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request, CancellationToken ct)
        {
            try
            {
                var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                await EnsureSuccessAsync(response, ct);
                return response;
            }
            catch (ApiException)
            {
                throw;
            }
            catch (HttpRequestException ex)
            {
                throw ApiException.FromNetworkError(_baseUrl, ex);
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {
                throw new ApiException(
                    $"Yêu cầu đến máy chủ API ({_baseUrl}) quá thời gian chờ (Timeout). Vui lòng thử lại sau.",
                    statusCode: 408,
                    title: "Hết thời gian chờ",
                    detail: "Máy chủ phản hồi quá lâu hoặc đường truyền bị gián đoạn.",
                    isNetworkError: true,
                    innerException: ex);
            }
            catch (Exception ex)
            {
                throw new ApiException(
                    $"Lỗi không xác định khi giao tiếp với API: {ex.Message}",
                    statusCode: 0,
                    title: "Lỗi kết nối",
                    detail: ex.Message,
                    isNetworkError: true,
                    innerException: ex);
            }
        }

        private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            int statusCode = (int)response.StatusCode;
            string rawBody = string.Empty;

            if (response.Content != null)
            {
                try
                {
                    rawBody = await response.Content.ReadAsStringAsync(ct);
                }
                catch
                {
                    // Bỏ qua nếu không đọc được body
                }
            }

            ProblemDetailsDto? problem = null;
            if (!string.IsNullOrWhiteSpace(rawBody))
            {
                try
                {
                    problem = JsonSerializer.Deserialize<ProblemDetailsDto>(rawBody, _jsonOptions);
                }
                catch
                {
                    // Body không phải ProblemDetails JSON
                }
            }

            // Kích hoạt sự kiện 401: phiên làm việc hết hạn hoặc token sai
            if (statusCode == 401)
            {
                ClearToken();
                UnauthorizedOccurred?.Invoke();
            }
            // Kích hoạt sự kiện 403: người dùng không đủ quyền hạn vai trò
            else if (statusCode == 403)
            {
                ForbiddenOccurred?.Invoke(problem?.Detail);
            }

            throw ApiException.FromProblemDetails(statusCode, problem, rawBody);
        }

        private async Task<T?> ReadContentAsync<T>(HttpResponseMessage response, CancellationToken ct)
        {
            if (response.Content == null)
            {
                return default;
            }

            string json = await response.Content.ReadAsStringAsync(ct);
            if (string.IsNullOrWhiteSpace(json))
            {
                return default;
            }

            try
            {
                return JsonSerializer.Deserialize<T>(json, _jsonOptions);
            }
            catch (JsonException ex)
            {
                throw new ApiException(
                    $"Lỗi chuyển đổi dữ liệu phản hồi từ máy chủ: {ex.Message}",
                    statusCode: (int)response.StatusCode,
                    title: "Lỗi định dạng dữ liệu",
                    detail: "Máy chủ trả về dữ liệu không đúng định dạng mong đợi.",
                    innerException: ex);
            }
        }

        private Uri BuildUri(string endpoint)
        {
            if (Uri.TryCreate(endpoint, UriKind.Absolute, out var absoluteUri))
            {
                return absoluteUri;
            }

            string cleanEndpoint = endpoint.TrimStart('/');
            return new Uri($"{_baseUrl}/{cleanEndpoint}");
        }

        private static string NormalizeBaseUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return "http://localhost:5000/api";
            }
            return url.Trim().TrimEnd('/');
        }
    }
}
