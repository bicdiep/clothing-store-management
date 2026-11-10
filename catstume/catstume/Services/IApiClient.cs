using System;
using System.Threading;
using System.Threading.Tasks;

namespace catstume.Services
{
    /// <summary>
    /// Giao diện chuẩn cho Client giao tiếp với Web API.
    /// Hỗ trợ cả Dependency Injection lẫn gọi nhanh qua Singleton (ApiClient.Instance).
    /// </summary>
    public interface IApiClient
    {
        /// <summary>Địa chỉ gốc của Web API (mặc định: http://localhost:5000/api).</summary>
        string BaseUrl { get; set; }

        /// <summary>Mã JWT Bearer Token hiện tại của phiên đăng nhập.</summary>
        string? CurrentToken { get; }

        /// <summary>Kiểm tra xem ứng dụng đã có Token đăng nhập hay chưa.</summary>
        bool IsAuthenticated { get; }

        /// <summary>
        /// Sự kiện kích hoạt khi server trả về lỗi 401 Unauthorized (token hết hạn hoặc sai).
        /// Tầng giao diện đăng ký sự kiện này để điều hướng người dùng về màn hình Đăng nhập.
        /// </summary>
        event Action? UnauthorizedOccurred;

        /// <summary>
        /// Sự kiện kích hoạt khi server trả về lỗi 403 Forbidden (không đủ quyền hạn vai trò).
        /// </summary>
        event Action<string?>? ForbiddenOccurred;

        /// <summary>Lưu token đăng nhập sau khi xác thực thành công.</summary>
        void SetToken(string? token);

        /// <summary>Xóa token khi người dùng đăng xuất.</summary>
        void ClearToken();

        /// <summary>Gửi yêu cầu GET để lấy dữ liệu dạng T.</summary>
        Task<T?> GetAsync<T>(string endpoint, CancellationToken ct = default);

        /// <summary>Gửi yêu cầu POST kèm dữ liệu body, nhận về kết quả dạng TResponse.</summary>
        Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest data, CancellationToken ct = default);

        /// <summary>Gửi yêu cầu POST kèm dữ liệu body không cần nhận dữ liệu trả về.</summary>
        Task PostAsync<TRequest>(string endpoint, TRequest data, CancellationToken ct = default);

        /// <summary>Gửi yêu cầu PUT kèm dữ liệu body, nhận về kết quả dạng TResponse.</summary>
        Task<TResponse?> PutAsync<TRequest, TResponse>(string endpoint, TRequest data, CancellationToken ct = default);

        /// <summary>Gửi yêu cầu PUT cập nhật dữ liệu không cần nhận dữ liệu trả về.</summary>
        Task PutAsync<TRequest>(string endpoint, TRequest data, CancellationToken ct = default);

        /// <summary>Gửi yêu cầu DELETE để xóa tài nguyên, nhận về kết quả dạng TResponse.</summary>
        Task<TResponse?> DeleteAsync<TResponse>(string endpoint, CancellationToken ct = default);

        /// <summary>Gửi yêu cầu DELETE để xóa tài nguyên không cần nhận dữ liệu trả về.</summary>
        Task DeleteAsync(string endpoint, CancellationToken ct = default);

        /// <summary>Kiểm tra kết nối tới API server (gọi /api/health).</summary>
        Task<bool> PingAsync(CancellationToken ct = default);
    }
}
