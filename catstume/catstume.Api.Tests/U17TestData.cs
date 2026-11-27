using System.Text.Json;
using catstume.Api.Configuration;
using catstume.Api.Data;
using Npgsql;

namespace catstume.Api.Tests;

/// <summary>
/// U17 – Tiện ích dữ liệu test cho Khách hàng / Người dùng.
/// Mọi bản ghi test đều có dấu hiệu nhận biết (SĐT đầu 098 ngẫu nhiên, username "u17test_...")
/// và được dọn sau khi chạy để không để rác trên DB dùng chung.
/// </summary>
internal static class U17TestData
{
    public const string UserPrefix = "u17test_";

    private static readonly Random Rng = new();

    /// <summary>
    /// Mở kết nối tới DB trong .env. Phải tự nạp .env vì lớp test chỉ chạy SQL (không khởi động API)
    /// có thể chạy trước mọi lớp test khác; khi đó Program chưa gọi EnvLoader và DB_HOST rơi về localhost.
    /// </summary>
    public static Task<NpgsqlConnection> OpenDbAsync()
    {
        EnvLoader.Load();
        return new DbConnectionFactory().OpenConnectionAsync();
    }

    /// <summary>SĐT 10 số bắt đầu bằng 098, chưa có trong bảng customers.</summary>
    public static async Task<string> FreshPhoneAsync()
    {
        await using var conn = await OpenDbAsync();
        for (int i = 0; i < 20; i++)
        {
            string phone;
            lock (Rng) phone = "098" + Rng.Next(0, 10_000_000).ToString("D7");
            await using var cmd = new NpgsqlCommand("SELECT EXISTS (SELECT 1 FROM customers WHERE phone = @p)", conn);
            cmd.Parameters.AddWithValue("p", phone);
            if (!(bool)(await cmd.ExecuteScalarAsync())!) return phone;
        }
        throw new InvalidOperationException("Không sinh được SĐT test chưa tồn tại.");
    }

    public static string FreshUsername()
    {
        lock (Rng) return UserPrefix + Rng.Next(0, 1_000_000).ToString("D6");
    }

    /// <summary>Đọc trường "detail" của ProblemDetails (thông báo lỗi tiếng Việt).</summary>
    public static async Task<string> DetailAsync(HttpResponseMessage res)
    {
        string body = await res.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(body)) return "";
        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.TryGetProperty("detail", out var d) ? d.GetString() ?? "" : "";
    }

    public static async Task<int> ScalarIntAsync(string sql, params (string Name, object Value)[] args)
    {
        await using var conn = await OpenDbAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (n, v) in args) cmd.Parameters.AddWithValue(n, v);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    /// <summary>
    /// Xóa hẳn tài khoản test của xUnit (u17test_) và của Postman collection (u17pm_).
    /// Chỉ xóa tài khoản chưa lập đơn, chưa dùng AI nên không vướng khóa ngoại.
    /// </summary>
    public static async Task DeleteTestUsersAsync()
    {
        await using var conn = await OpenDbAsync();
        await using var cmd = new NpgsqlCommand(
            @"DELETE FROM users u
              WHERE (u.username LIKE 'u17test\_%' OR u.username LIKE 'u17pm\_%')
                AND NOT EXISTS (SELECT 1 FROM orders o WHERE o.created_by = u.id)
                AND NOT EXISTS (SELECT 1 FROM ai_audit_logs l WHERE l.user_id = u.id)", conn);
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>Xóa khách test qua API (khách test không có đơn nên bị xóa hẳn).</summary>
    public static async Task DeleteCustomerAsync(HttpClient client, int id)
    {
        if (id > 0) await client.DeleteAsync($"/api/customers/{id}");
    }
}
