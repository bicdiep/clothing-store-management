using System;
using System.Collections.Generic;
using System.IO;

// Đổi "ClothingStore" cho khớp với namespace gốc của project nhóm bạn.
namespace catstume.Core
{
    /// <summary>
    /// Đọc cấu hình của ứng dụng.
    /// Thứ tự ưu tiên: biến môi trường của Windows, rồi đến file .env.
    /// File .env KHÔNG được commit lên Git.
    /// </summary>
    public static class AppConfig
    {
        private static readonly Dictionary<string, string> _fileValues = new();
        private static bool _loaded;

        /// <summary>Địa chỉ gốc của Web API (mặc định: http://localhost:5000/api).</summary>
        public static string ApiBaseUrl => Get("API_BASE_URL") ?? "http://localhost:5000/api";

        /// <summary>Lấy giá trị cấu hình, trả về null nếu không có.</summary>
        public static string? Get(string name)
        {
            string? fromEnvironment = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(fromEnvironment))
            {
                return fromEnvironment;
            }

            EnsureLoaded();
            if (_fileValues.TryGetValue(name, out string? value) && value.Length > 0)
            {
                return value;
            }
            return null;
        }

        /// <summary>Lấy giá trị cấu hình bắt buộc, thiếu thì báo lỗi dễ hiểu.</summary>
        public static string GetRequired(string name)
        {
            string? value = Get(name);
            if (value == null)
            {
                throw new InvalidOperationException(
                    $"Thiếu cấu hình '{name}'. Hãy kiểm tra file .env (sao chép từ .env.example).");
            }
            return value;
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            string? path = FindEnvFile();
            if (path == null) return;

            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();

                // Bỏ qua dòng trống và dòng chú thích
                if (line.Length == 0 || line.StartsWith("#")) continue;

                int equalsIndex = line.IndexOf('=');
                if (equalsIndex <= 0) continue;

                string key = line.Substring(0, equalsIndex).Trim();
                string value = line.Substring(equalsIndex + 1).Trim().Trim('"');
                _fileValues[key] = value;
            }
        }

        /// <summary>
        /// Tìm file .env: bắt đầu từ thư mục chạy ứng dụng (bin\Debug\...),
        /// đi dần lên các thư mục cha cho đến khi gặp file .env (thư mục gốc của repo).
        /// </summary>
        private static string? FindEnvFile()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                string candidate = Path.Combine(directory.FullName, ".env");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
                directory = directory.Parent;
            }
            return null;
        }
    }
}
