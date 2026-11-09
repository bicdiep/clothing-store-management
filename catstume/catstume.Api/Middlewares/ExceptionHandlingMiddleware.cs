using System;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace catstume.Api.Middlewares
{
    /// <summary>
    /// Middleware xử lý ngoại lệ tập trung, trả về định dạng chuẩn RFC 7807 ProblemDetails.
    /// Giúp tầng Client (WinUI 3) bắt mã lỗi (400, 401, 403, 404, 500) và hiển thị thông báo nhất quán.
    /// </summary>
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate _next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            this._next = _next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Đã xảy ra lỗi khi xử lý request: {Path}", context.Request.Path);
                await HandleExceptionAsync(context, ex);
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/problem+json";

            var (statusCode, title) = exception switch
            {
                ArgumentException or InvalidOperationException => (StatusCodes.Status400BadRequest, "Yêu cầu không hợp lệ"),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Chưa xác thực người dùng"),
                KeyNotFoundException => (StatusCodes.Status404NotFound, "Không tìm thấy dữ liệu yêu cầu"),
                _ => (StatusCodes.Status500InternalServerError, "Lỗi máy chủ nội bộ")
            };

            context.Response.StatusCode = statusCode;

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception.Message,
                Instance = context.Request.Path,
                Type = $"https://httpstatuses.com/{statusCode}"
            };

            problemDetails.Extensions["traceId"] = context.TraceIdentifier;

            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(problemDetails, jsonOptions);
            await context.Response.WriteAsync(json);
        }
    }
}
