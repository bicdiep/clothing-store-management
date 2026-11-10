using System;
using catstume.Core.DTOs;

namespace catstume.Services
{
    /// <summary>
    /// Ngoại lệ đại diện cho mọi lỗi xảy ra trong quá trình giao tiếp giữa WinUI Client và Web API.
    /// Bao gồm: lỗi mất mạng, lỗi HTTP status (400, 401, 403, 404, 500), và lỗi bóc tách từ ProblemDetails (RFC 7807).
    /// </summary>
    public class ApiException : Exception
    {
        /// <summary>Mã HTTP Status Code (400, 401, 403, 404, 500,... hoặc 0 nếu mất mạng).</summary>
        public int StatusCode { get; }

        /// <summary>Tiêu đề lỗi (Ví dụ: "Yêu cầu không hợp lệ", "Lỗi kết nối máy chủ").</summary>
        public string Title { get; }

        /// <summary>Nội dung chi tiết thông báo lỗi hiển thị cho người dùng.</summary>
        public string Detail { get; }

        /// <summary>Đường dẫn API gây ra lỗi (nếu có).</summary>
        public string? Instance { get; }

        /// <summary>Mã định danh TraceId từ server để phục vụ tra cứu log.</summary>
        public string? TraceId { get; }

        /// <summary>Đối tượng ProblemDetails gốc trả về từ API (nếu có).</summary>
        public ProblemDetailsDto? ProblemDetails { get; }

        /// <summary>Đánh dấu lỗi do mất kết nối mạng hoặc không thể chạm tới API server.</summary>
        public bool IsNetworkError { get; }

        public ApiException(
            string message,
            int statusCode = 0,
            string? title = null,
            string? detail = null,
            ProblemDetailsDto? problemDetails = null,
            bool isNetworkError = false,
            Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
            Title = title ?? (isNetworkError ? "Lỗi kết nối máy chủ" : $"Lỗi HTTP {statusCode}");
            Detail = detail ?? message;
            ProblemDetails = problemDetails;
            Instance = problemDetails?.Instance;
            TraceId = problemDetails?.TraceId;
            IsNetworkError = isNetworkError;
        }

        /// <summary>
        /// Tạo ApiException từ dữ liệu ProblemDetails chuẩn RFC 7807 do server trả về.
        /// </summary>
        public static ApiException FromProblemDetails(int statusCode, ProblemDetailsDto? problem, string rawBody)
        {
            string title = problem?.Title ?? GetDefaultTitleForStatus(statusCode);
            string detail = problem?.Detail ?? (!string.IsNullOrWhiteSpace(rawBody) ? rawBody : GetDefaultDetailForStatus(statusCode));

            return new ApiException(
                message: $"{title}: {detail}",
                statusCode: statusCode,
                title: title,
                detail: detail,
                problemDetails: problem,
                isNetworkError: false);
        }

        /// <summary>
        /// Tạo ApiException khi không kết nối được tới server (mất mạng, server chưa bật, timeout).
        /// </summary>
        public static ApiException FromNetworkError(string baseUrl, Exception innerException)
        {
            return new ApiException(
                message: $"Không thể kết nối đến máy chủ API tại {baseUrl}. Vui lòng kiểm tra kết nối mạng và đảm bảo máy chủ Web API đã được khởi chạy.",
                statusCode: 0,
                title: "Lỗi kết nối máy chủ",
                detail: $"Không thể kết nối đến máy chủ API tại {baseUrl}. Vui lòng kiểm tra lại dịch vụ Web API.",
                problemDetails: null,
                isNetworkError: true,
                innerException: innerException);
        }

        private static string GetDefaultTitleForStatus(int statusCode) => statusCode switch
        {
            400 => "Yêu cầu không hợp lệ",
            401 => "Phiên đăng nhập hết hạn",
            403 => "Truy cập bị từ chối",
            404 => "Không tìm thấy dữ liệu",
            409 => "Xung đột dữ liệu",
            500 => "Lỗi máy chủ nội bộ",
            _ => $"Lỗi máy chủ ({statusCode})"
        };

        private static string GetDefaultDetailForStatus(int statusCode) => statusCode switch
        {
            400 => "Dữ liệu gửi lên không đúng định dạng hoặc vi phạm quy tắc nghiệp vụ.",
            401 => "Phiên đăng nhập của bạn đã hết hạn hoặc không hợp lệ. Vui lòng đăng nhập lại.",
            403 => "Tài khoản của bạn không có quyền thực hiện thao tác này.",
            404 => "Dữ liệu yêu cầu không tồn tại trong hệ thống.",
            409 => "Dữ liệu đang bị xung đột với một thao tác khác. Vui lòng thử lại.",
            500 => "Máy chủ gặp sự cố trong quá trình xử lý. Vui lòng thử lại sau.",
            _ => $"Đã xảy ra lỗi với mã phản hồi {statusCode}."
        };
    }
}
