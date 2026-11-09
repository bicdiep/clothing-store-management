using System;
using System.IO;

namespace catstume.Api.Configuration
{
    /// <summary>
    /// Nạp cấu hình từ file .env vào biến môi trường hệ thống.
    /// Giúp bảo mật thông tin CSDL và JWT Key, không commit lộ lên Git.
    /// </summary>
    public static class EnvLoader
    {
        private static bool _isLoaded;

        public static void Load()
        {
            if (_isLoaded) return;
            _isLoaded = true;

            string? envPath = FindEnvFile();
            if (envPath == null || !File.Exists(envPath)) return;

            foreach (string rawLine in File.ReadAllLines(envPath))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                int equalsIndex = line.IndexOf('=');
                if (equalsIndex <= 0) continue;

                string key = line.Substring(0, equalsIndex).Trim();
                string value = line.Substring(equalsIndex + 1).Trim().Trim('"');

                if (!string.IsNullOrEmpty(key) && Environment.GetEnvironmentVariable(key) == null)
                {
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
        }

        private static string? FindEnvFile()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, ".env");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
            return null;
        }
    }
}
