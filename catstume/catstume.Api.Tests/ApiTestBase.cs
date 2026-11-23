using System.Net.Http.Headers;
using System.Net.Http.Json;
using catstume.Core.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>
/// Lớp nền cho integration test (T18): khởi động API thật trong bộ nhớ bằng WebApplicationFactory
/// và cung cấp client đã đăng nhập bằng 4 tài khoản demo.
/// LƯU Ý: API đọc DB theo file .env, nên test ghi vào đúng DB đó (test tạo đơn đều tự hủy để hoàn kho).
/// </summary>
public abstract class ApiTestBase : IClassFixture<WebApplicationFactory<Program>>
{
    protected readonly WebApplicationFactory<Program> Factory;

    protected ApiTestBase(WebApplicationFactory<Program> factory) => Factory = factory;

    /// <summary>Client chưa đăng nhập (không có token).</summary>
    protected HttpClient Anonymous() => Factory.CreateClient();

    protected async Task<HttpClient> LoginAsync(string username, string password)
    {
        var client = Factory.CreateClient();
        var res = await client.PostAsJsonAsync("/api/auth/login", new { username, password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    protected Task<HttpClient> AsAdmin() => LoginAsync("admin", "Admin@123");
    protected Task<HttpClient> AsManager() => LoginAsync("manager", "Manager@123");
    protected Task<HttpClient> AsSales() => LoginAsync("staff", "Staff@123");
    protected Task<HttpClient> AsWarehouse() => LoginAsync("warehouse", "Warehouse@123");
}
