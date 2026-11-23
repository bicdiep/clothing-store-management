using System.Net;
using System.Net.Http.Json;
using catstume.Api.Data;
using catstume.Api.Services.Ai.Llm;
using catstume.Core.DTOs.Ai;
using catstume.Core.DTOs.Orders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace catstume.Api.Tests;

/// <summary>API thật nhưng thay LLM bằng MockLlmClient: không cần API key, kết quả ổn định.</summary>
public sealed class AiMockApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILlmClient>();
            services.AddSingleton<ILlmClient, MockLlmClient>();
        });
}

/// <summary>
/// U16 – Integration test: AI gọi search_orders / get_customer_orders theo quyền người đang hỏi
/// và mỗi lần gọi tool đều được ghi xuống bảng ai_audit_logs (allowed / denied).
/// LƯU Ý: test đọc đơn hàng và ghi thêm dòng vào ai_audit_logs của DB trong .env (không sửa dữ liệu nghiệp vụ).
/// </summary>
public class AiAuditAndOrderToolTests : ApiTestBase, IClassFixture<AiMockApiFactory>
{
    public AiAuditAndOrderToolTests(AiMockApiFactory factory) : base(factory) { }

    private static async Task<AiChatResponse> ChatAsync(HttpClient client, string message)
    {
        var res = await client.PostAsJsonAsync("/api/ai/chat", new AiChatRequest { Message = message });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<AiChatResponse>())!;
    }

    [Fact]
    public async Task Sales_SearchOrdersViaAi_SeesOnlyOwnOrders_AndIsAudited()
    {
        var sales = await AsSales();
        long before = await MaxAuditIdAsync();

        var chat = await ChatAsync(sales, "Liệt kê các đơn hàng của tôi");

        var call = Assert.Single(chat.ToolCalls);
        Assert.Equal("search_orders", call.ToolName);
        Assert.Equal("allowed", call.Status);

        // Số đơn AI thấy phải đúng bằng số đơn Sales thấy qua GET /api/orders (đã lọc created_by)
        var ownOrders = await sales.GetFromJsonAsync<List<OrderSummaryDto>>("/api/orders");
        Assert.Contains($"Tìm thấy {ownOrders!.Count} đơn hàng do bạn lập", call.Summary);
        Assert.Contains("trong các đơn do bạn lập", chat.Reply);

        var logs = await AuditRowsAfterAsync(before, "staff", "search_orders");
        var log = Assert.Single(logs);
        Assert.Equal(("Sales", "allowed", (string?)null), (log.Role, log.Status, log.DenyReason));
    }

    [Fact]
    public async Task Admin_SearchOrdersViaAi_SeesAllOrders()
    {
        var admin = await AsAdmin();
        var chat = await ChatAsync(admin, "Cho tôi xem danh sách đơn hàng");

        var call = Assert.Single(chat.ToolCalls);
        Assert.Equal("allowed", call.Status);
        var allOrders = await admin.GetFromJsonAsync<List<OrderSummaryDto>>("/api/orders");
        Assert.Contains($"Tìm thấy {allOrders!.Count} đơn hàng (", call.Summary);
    }

    [Fact]
    public async Task Warehouse_GetCustomerOrdersViaAi_IsDenied_AndAuditedWithReason()
    {
        var warehouse = await AsWarehouse();
        long before = await MaxAuditIdAsync();

        var chat = await ChatAsync(warehouse, "Xem lịch sử mua của khách hàng mã 1");

        Assert.True(chat.HasDeniedTools);
        var call = Assert.Single(chat.ToolCalls);
        Assert.Equal("get_customer_orders", call.ToolName);
        Assert.Equal("denied", call.Status);

        var log = Assert.Single(await AuditRowsAfterAsync(before, "warehouse", "get_customer_orders"));
        Assert.Equal("Warehouse", log.Role);
        Assert.Equal("denied", log.Status);
        Assert.False(string.IsNullOrWhiteSpace(log.DenyReason));
        Assert.Contains("\"customerId\": 1", log.Parameters);
    }

    [Fact]
    public async Task Sales_GetCustomerOrdersViaAi_IsAllowed_WithOwnScope()
    {
        var sales = await AsSales();
        var chat = await ChatAsync(sales, "Xem lịch sử mua của khách hàng mã 1");

        var call = Assert.Single(chat.ToolCalls);
        Assert.Equal("get_customer_orders", call.ToolName);
        Assert.Equal("allowed", call.Status);
    }

    [Fact]
    public async Task Sales_LowStockViaAi_DeniedCallIsAudited()
    {
        // Tool của K14 cũng phải được ghi nhật ký khi bị từ chối
        var sales = await AsSales();
        long before = await MaxAuditIdAsync();

        var chat = await ChatAsync(sales, "Kiểm tra các mặt hàng sắp hết dưới 5 cái");

        Assert.True(chat.HasDeniedTools);
        var log = Assert.Single(await AuditRowsAfterAsync(before, "staff", "get_low_stock"));
        Assert.Equal("denied", log.Status);
        Assert.Contains("\"threshold\": 5", log.Parameters);
    }

    // ---------- Đọc ai_audit_logs trực tiếp từ DB ----------
    private sealed record AuditRow(string Role, string Status, string? DenyReason, string Parameters);

    private static async Task<long> MaxAuditIdAsync()
    {
        await using var conn = await new DbConnectionFactory().OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("SELECT COALESCE(MAX(id), 0) FROM ai_audit_logs", conn);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static async Task<List<AuditRow>> AuditRowsAfterAsync(long afterId, string username, string tool)
    {
        await using var conn = await new DbConnectionFactory().OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(@"
            SELECT l.user_role, l.status, l.deny_reason, l.parameters::text
            FROM ai_audit_logs l JOIN users u ON u.id = l.user_id
            WHERE l.id > @after AND LOWER(u.username) = @username AND l.tool_name = @tool
            ORDER BY l.id", conn);
        cmd.Parameters.AddWithValue("after", afterId);
        cmd.Parameters.AddWithValue("username", username);
        cmd.Parameters.AddWithValue("tool", tool);

        var rows = new List<AuditRow>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            rows.Add(new AuditRow(r.GetString(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2), r.GetString(3)));
        }
        return rows;
    }
}
