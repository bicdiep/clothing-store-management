using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Api.Services.Ai;
using catstume.Api.Services.Ai.Tools;
using catstume.Core.DTOs.Ai;
using catstume.Core.DTOs.Orders;
using catstume.Core.Enums;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace catstume.Api.Tests;

/// <summary>
/// K15 – Bộ kiểm thử toàn diện cho AI tool create_order:
/// 1. Metadata & RBAC Gate: IsProposalOnly = true, AllowedRoles chỉ gồm Admin, Manager, Sales (Warehouse bị từ chối).
/// 2. Bất biến dữ liệu ("Xong khi"): Gọi AI create_order chỉ tạo đề xuất PendingAction, TUYỆT ĐỐI KHÔNG ghi vào bảng orders.
/// 3. Nhật ký kiểm toán: Mọi lượt gọi create_order được ghi đúng vào ai_audit_logs (allowed/denied).
/// 4. Nghiệp vụ: Kiểm tra tồn kho phía server, tính giá từ DB, tạo đơn thành công khi người dùng xác nhận qua API.
/// </summary>
public class AiCreateOrderToolTests : ApiTestBase, IClassFixture<AiMockApiFactory>
{
    public AiCreateOrderToolTests(AiMockApiFactory factory) : base(factory) { }

    private static async Task<AiChatResponse> ChatAsync(HttpClient client, string message)
    {
        var res = await client.PostAsJsonAsync("/api/ai/chat", new AiChatRequest { Message = message });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<AiChatResponse>())!;
    }

    // =========================================================================
    // 1. UNIT TESTS: METADATA & PHÂN QUYỀN RBAC GATE
    // =========================================================================

    [Fact]
    public void CreateOrderTool_Metadata_IsProposalOnly_IsTrue()
    {
        using var scope = Factory.Services.CreateScope();
        var tool = scope.ServiceProvider.GetServices<IAiTool>().FirstOrDefault(t => t.Name == "create_order");

        Assert.NotNull(tool);
        Assert.True(tool.IsProposalOnly, "Công cụ create_order PHẢI có IsProposalOnly = true để ngăn AI tự ý tạo đơn.");
    }

    [Fact]
    public void CreateOrderTool_AllowedRoles_ContainsOnlyAdminManagerSales()
    {
        using var scope = Factory.Services.CreateScope();
        var tool = scope.ServiceProvider.GetServices<IAiTool>().First(t => t.Name == "create_order");

        Assert.Contains(UserRole.Admin, tool.AllowedRoles);
        Assert.Contains(UserRole.Manager, tool.AllowedRoles);
        Assert.Contains(UserRole.Sales, tool.AllowedRoles);
        Assert.DoesNotContain(UserRole.Warehouse, tool.AllowedRoles);
    }

    [Fact]
    public void CreateOrderTool_Registry_ChecksRolesCorrectly()
    {
        using var scope = Factory.Services.CreateScope();
        var registry = scope.ServiceProvider.GetRequiredService<AiToolRegistry>();

        Assert.True(registry.TryGetTool("create_order", out var tool));
        Assert.True(registry.IsAllowed(tool, UserRole.Admin));
        Assert.True(registry.IsAllowed(tool, UserRole.Manager));
        Assert.True(registry.IsAllowed(tool, UserRole.Sales));
        Assert.False(registry.IsAllowed(tool, UserRole.Warehouse), "Warehouse KHÔNG được phép gọi create_order.");
    }

    [Fact]
    public async Task CreateOrderTool_Throws_WhenItemsMissingOrEmpty()
    {
        using var scope = Factory.Services.CreateScope();
        var tool = scope.ServiceProvider.GetServices<IAiTool>().First(t => t.Name == "create_order");
        var user = new AiUserContext(Guid.NewGuid(), UserRole.Sales, "staff");

        // Không có trường items
        await Assert.ThrowsAsync<ArgumentException>(() =>
            tool.ExecuteAsync(JsonSerializer.SerializeToElement(new { }), user));

        // items rỗng
        await Assert.ThrowsAsync<ArgumentException>(() =>
            tool.ExecuteAsync(JsonSerializer.SerializeToElement(new { items = Array.Empty<object>() }), user));
    }

    // =========================================================================
    // 2. INTEGRATION TESTS: GET /api/ai/tools PHẢN ÁNH ĐÚNG QUYỀN
    // =========================================================================

    [Fact]
    public async Task GetAiTools_ReflectsRolePermissions_ForCreateOrder()
    {
        var warehouse = await AsWarehouse();
        var sales = await AsSales();
        var admin = await AsAdmin();

        var warehouseTools = await warehouse.GetFromJsonAsync<List<AiToolInfoDto>>("/api/ai/tools");
        var salesTools = await sales.GetFromJsonAsync<List<AiToolInfoDto>>("/api/ai/tools");
        var adminTools = await admin.GetFromJsonAsync<List<AiToolInfoDto>>("/api/ai/tools");

        var whOrderTool = warehouseTools!.First(t => t.Name == "create_order");
        Assert.False(whOrderTool.IsAllowed, "Warehouse phải thấy create_order với isAllowed = false");
        Assert.True(whOrderTool.IsProposalOnly);

        var salesOrderTool = salesTools!.First(t => t.Name == "create_order");
        Assert.True(salesOrderTool.IsAllowed, "Sales phải thấy create_order với isAllowed = true");
        Assert.True(salesOrderTool.IsProposalOnly);

        var adminOrderTool = adminTools!.First(t => t.Name == "create_order");
        Assert.True(adminOrderTool.IsAllowed, "Admin phải thấy create_order với isAllowed = true");
        Assert.True(adminOrderTool.IsProposalOnly);
    }

    // =========================================================================
    // 3. INTEGRATION TESTS: WAREHOUSE BỊ CHẶN BỞI SERVER RBAC GATE & GHI AUDIT
    // =========================================================================

    [Fact]
    public async Task Warehouse_CreateOrder_IsDeniedByServerRbacGate_AndAudited()
    {
        var warehouse = await AsWarehouse();
        long beforeAuditId = await MaxAuditIdAsync();
        long beforeOrderCount = await CountOrdersAsync();

        var chat = await ChatAsync(warehouse, "Tạo đơn cho khách mua 1 cái Túi tote canvas");

        // Server RBAC Gate phải đánh dấu denied
        Assert.True(chat.HasDeniedTools);
        Assert.Null(chat.PendingAction); // Không sinh pendingAction
        var call = Assert.Single(chat.ToolCalls);
        Assert.Equal("create_order", call.ToolName);
        Assert.Equal("denied", call.Status);
        Assert.Contains("Warehouse không có quyền", call.DenyReason);

        // Đảm bảo số lượng đơn hàng trong database KHÔNG TĂNG
        long afterOrderCount = await CountOrdersAsync();
        Assert.Equal(beforeOrderCount, afterOrderCount);

        // Đảm bảo nhật ký kiểm toán ai_audit_logs đã ghi nhận lần chặn này
        var logs = await AuditRowsAfterAsync(beforeAuditId, "warehouse", "create_order");
        var log = Assert.Single(logs);
        Assert.Equal("Warehouse", log.Role);
        Assert.Equal("denied", log.Status);
        Assert.Contains("Warehouse không có quyền", log.DenyReason);
    }

    // =========================================================================
    // 4. INTEGRATION TESTS: SALES TẠO ĐỀ XUẤT CÓ XÁC NHẬN ("XONG KHI")
    // =========================================================================

    [Fact]
    public async Task Sales_CreateOrder_GeneratesPendingAction_WithoutInsertingToDatabase()
    {
        var sales = await AsSales();
        long beforeAuditId = await MaxAuditIdAsync();
        long beforeOrderCount = await CountOrdersAsync();

        // Sales yêu cầu lập đơn cho Túi tote canvas (sản phẩm có thật trong seed dữ liệu)
        var chat = await ChatAsync(sales, "Tạo đơn cho khách mua 1 cái Túi tote canvas thanh toán tiền mặt");

        Assert.False(chat.HasDeniedTools);
        var call = Assert.Single(chat.ToolCalls);
        Assert.Equal("create_order", call.ToolName);
        Assert.Equal("allowed", call.Status);

        // YÊU CẦU CỐT LÕI: Phải sinh PendingAction
        Assert.NotNull(chat.PendingAction);
        Assert.Equal("create_order", chat.PendingAction.ActionType);
        Assert.Equal("Xác nhận tạo đơn hàng mới", chat.PendingAction.Title);
        Assert.Contains("Túi tote", chat.PendingAction.Summary);
        Assert.Contains("Tạm tính", chat.PendingAction.Summary, StringComparison.OrdinalIgnoreCase);

        // AI reply phải hướng dẫn bấm nút xác nhận
        Assert.Contains("Xác nhận tạo đơn", chat.Reply);

        // TIÊU CHÍ "XONG KHI": AI KHÔNG ĐƯỢC TỰ Ý TẠO ĐƠN VÀO DATABASE
        long afterOrderCount = await CountOrdersAsync();
        Assert.Equal(beforeOrderCount, afterOrderCount);

        // Đảm bảo audit log được ghi nhận là allowed
        var logs = await AuditRowsAfterAsync(beforeAuditId, "staff", "create_order");
        var log = Assert.Single(logs);
        Assert.Equal("Sales", log.Role);
        Assert.Equal("allowed", log.Status);
        Assert.Null(log.DenyReason);
    }

    [Fact]
    public async Task PendingAction_Payload_ContainsValidCreateOrderRequest_ThatCanBeExecuted()
    {
        var sales = await AsSales();
        var chat = await ChatAsync(sales, "Tạo đơn hàng 1 cái Túi tote canvas thanh toán tiền mặt");

        Assert.NotNull(chat.PendingAction);
        Assert.NotNull(chat.PendingAction.Payload);

        // Parse payload để lấy createOrderRequest
        var root = chat.PendingAction.Payload.Value;
        Assert.True(root.TryGetProperty("createOrderRequest", out var reqEl));

        var req = JsonSerializer.Deserialize<CreateOrderRequest>(reqEl.GetRawText(), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        Assert.NotNull(req);
        Assert.NotEmpty(req.Lines);
        Assert.True(req.Lines[0].VariantId > 0);
        Assert.True(req.Lines[0].Quantity > 0);

        // Mô phỏng người dùng bấm nút "Xác nhận tạo đơn" trên UI WinUI: gửi CreateOrderRequest tới POST /api/orders
        var res = await sales.PostAsJsonAsync("/api/orders", req);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var created = await res.Content.ReadFromJsonAsync<CreateOrderResponse>();
        Assert.NotNull(created);
        Assert.True(created.OrderId > 0);
        Assert.True(created.TotalAmount > 0);

        // Cleanup: Hủy đơn để hoàn lại tồn kho đúng theo chuẩn kiểm thử đồ án
        var admin = await AsAdmin();
        await admin.PostAsJsonAsync($"/api/orders/{created.OrderId}/cancel", new { reason = "Test cleanup K15" });
    }

    [Fact]
    public async Task CreateOrder_InsufficientStock_DoesNotGeneratePendingAction()
    {
        var sales = await AsSales();

        // Đặt mua số lượng khổng lồ 99999 cái (vượt quá tồn kho thực tế)
        var chat = await ChatAsync(sales, "Tạo đơn mua 99999 cái Túi tote canvas");

        // Tool thực thi thành công nhưng phát hiện không đủ tồn kho -> không sinh pendingAction
        Assert.Null(chat.PendingAction);
        Assert.Contains("tồn kho không đủ", chat.Reply, StringComparison.OrdinalIgnoreCase);
    }

    // =========================================================================
    // HÀM HỖ TRỢ TRUY VẤN DATABASE TRỰC TIẾP
    // =========================================================================

    private sealed record AuditRow(string Role, string Status, string? DenyReason, string Parameters);

    private static async Task<long> MaxAuditIdAsync()
    {
        await using var conn = await new DbConnectionFactory().OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("SELECT COALESCE(MAX(id), 0) FROM ai_audit_logs", conn);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    private static async Task<long> CountOrdersAsync()
    {
        await using var conn = await new DbConnectionFactory().OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders", conn);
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
