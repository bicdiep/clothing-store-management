using System;

namespace catstume.Api.Services.Ai
{
    /// <summary>
    /// Cấu hình kết nối LLM đọc từ biến môi trường / file .env (không hardcode API key trong mã nguồn).
    /// Mặc định trỏ tới Google Gemini OpenAI-compatible endpoint (gemini-2.5-flash).
    /// </summary>
    public class LlmOptions
    {
        public const string ProviderOpenAiCompatible = "openai-compatible";
        public const string ProviderMock = "mock";

        public const string DefaultGeminiBaseUrl =
            "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
        public const string DefaultGeminiModel = "gemini-2.5-flash-lite";

        public string Provider { get; set; } = ProviderOpenAiCompatible;
        public string BaseUrl { get; set; } = DefaultGeminiBaseUrl;
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = DefaultGeminiModel;
        public int TimeoutSeconds { get; set; } = 30;
        public int MaxToolIterations { get; set; } = 5;

        public bool IsMockProvider =>
            string.Equals(Provider, ProviderMock, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(ApiKey) ||
            ApiKey.Equals("your_llm_api_key_here", StringComparison.OrdinalIgnoreCase);

        public static LlmOptions FromEnvironment()
        {
            string provider = ReadEnv("LLM_PROVIDER", ProviderOpenAiCompatible).ToLowerInvariant();
            string baseUrl = ReadEnv("LLM_BASE_URL", DefaultGeminiBaseUrl);
            string apiKey = ReadEnv("LLM_API_KEY", string.Empty);
            string model = ReadEnv("LLM_MODEL", DefaultGeminiModel);

            int timeoutSeconds = ReadIntEnv("LLM_TIMEOUT_SECONDS", 30, min: 5, max: 120);
            int maxIterations = ReadIntEnv("LLM_MAX_TOOL_ITERATIONS", 5, min: 1, max: 10);

            return new LlmOptions
            {
                Provider = provider,
                BaseUrl = baseUrl,
                ApiKey = apiKey,
                Model = model,
                TimeoutSeconds = timeoutSeconds,
                MaxToolIterations = maxIterations
            };
        }

        private static string ReadEnv(string key, string fallback)
        {
            string? val = Environment.GetEnvironmentVariable(key);
            return string.IsNullOrWhiteSpace(val) ? fallback : val.Trim();
        }

        private static int ReadIntEnv(string key, int fallback, int min, int max)
        {
            string? raw = Environment.GetEnvironmentVariable(key);
            if (!int.TryParse(raw, out int parsed)) return fallback;
            return Math.Clamp(parsed, min, max);
        }
    }
}
