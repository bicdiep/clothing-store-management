using System;
using System.Globalization;
using System.Text.Json;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// Hàm hỗ trợ đọc tham số JSON từ LLM linh hoạt (chấp nhận cả số nguyên/thập phân dạng number lẫn string).
    /// </summary>
    internal static class AiToolArgumentParser
    {
        public static string? GetString(JsonElement args, string propertyName)
        {
            if (!TryGetPropertyIgnoreCase(args, propertyName, out var el)) return null;
            return el.ValueKind switch
            {
                JsonValueKind.String => string.IsNullOrWhiteSpace(el.GetString()) ? null : el.GetString()!.Trim(),
                JsonValueKind.Number => el.GetRawText(),
                _ => null
            };
        }

        public static int? GetInt(JsonElement args, string propertyName)
        {
            if (!TryGetPropertyIgnoreCase(args, propertyName, out var el)) return null;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetInt32(out int num)) return num;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out decimal dec)) return (int)Math.Truncate(dec);
            if (el.ValueKind == JsonValueKind.String &&
                int.TryParse(el.GetString()?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            {
                return parsed;
            }
            return null;
        }

        public static decimal? GetDecimal(JsonElement args, string propertyName)
        {
            if (!TryGetPropertyIgnoreCase(args, propertyName, out var el)) return null;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out decimal num)) return num;
            if (el.ValueKind == JsonValueKind.String &&
                decimal.TryParse(el.GetString()?.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
            {
                return parsed;
            }
            return null;
        }

        public static bool? GetBool(JsonElement args, string propertyName)
        {
            if (!TryGetPropertyIgnoreCase(args, propertyName, out var el)) return null;
            if (el.ValueKind == JsonValueKind.True) return true;
            if (el.ValueKind == JsonValueKind.False) return false;
            if (el.ValueKind == JsonValueKind.String && bool.TryParse(el.GetString()?.Trim(), out bool parsed))
            {
                return parsed;
            }
            return null;
        }

        private static bool TryGetPropertyIgnoreCase(JsonElement element, string name, out JsonElement value)
        {
            if (element.ValueKind == JsonValueKind.Object)
            {
                if (element.TryGetProperty(name, out value)) return true;
                foreach (var prop in element.EnumerateObject())
                {
                    if (string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        value = prop.Value;
                        return true;
                    }
                }
            }
            value = default;
            return false;
        }
    }
}
