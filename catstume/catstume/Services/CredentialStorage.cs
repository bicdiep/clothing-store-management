using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace catstume.Services
{
    /// <summary>
    /// Lưu trữ thông tin đăng nhập an toàn bằng cơ chế DPAPI (Data Protection API) của Windows.
    /// Mật khẩu được mã hóa gắn liền với tài khoản người dùng Windows hiện tại (CurrentUser),
    /// không thể giải mã trên máy tính khác hoặc tài khoản Windows khác.
    /// </summary>
    public static class CredentialStorage
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Catstume.Auth.Entropy.2026");
        private static readonly string StorageDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Catstume");
        private static readonly string StorageFilePath = Path.Combine(StorageDir, "credentials.dat");

        private class SavedCredentialModel
        {
            public string Username { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
        }

        public static void SaveCredentials(string username, string password)
        {
            try
            {
                if (!Directory.Exists(StorageDir))
                {
                    Directory.CreateDirectory(StorageDir);
                }

                var model = new SavedCredentialModel
                {
                    Username = username,
                    Password = password
                };

                string json = JsonSerializer.Serialize(model);
                byte[] plainBytes = Encoding.UTF8.GetBytes(json);

                // Mã hóa DPAPI với phạm vi người dùng hiện tại
                byte[] encryptedBytes = ProtectedData.Protect(plainBytes, Entropy, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(StorageFilePath, encryptedBytes);
            }
            catch (Exception)
            {
                // Bỏ qua lỗi nếu không thể ghi file bảo mật
            }
        }

        public static (string? Username, string? Password) GetSavedCredentials()
        {
            try
            {
                if (!File.Exists(StorageFilePath))
                {
                    return (null, null);
                }

                byte[] encryptedBytes = File.ReadAllBytes(StorageFilePath);
                byte[] plainBytes = ProtectedData.Unprotect(encryptedBytes, Entropy, DataProtectionScope.CurrentUser);
                string json = Encoding.UTF8.GetString(plainBytes);

                var model = JsonSerializer.Deserialize<SavedCredentialModel>(json);
                if (model != null && !string.IsNullOrWhiteSpace(model.Username) && !string.IsNullOrWhiteSpace(model.Password))
                {
                    return (model.Username, model.Password);
                }
            }
            catch (Exception)
            {
                // Nếu giải mã lỗi (ví dụ file bị hỏng), xóa file lưu trữ để tránh lỗi lặp lại
                ClearCredentials();
            }

            return (null, null);
        }

        public static void ClearCredentials()
        {
            try
            {
                if (File.Exists(StorageFilePath))
                {
                    File.Delete(StorageFilePath);
                }
            }
            catch
            {
                // Bỏ qua lỗi xóa file
            }
        }

        public static bool HasSavedCredentials()
        {
            return File.Exists(StorageFilePath);
        }
    }
}
