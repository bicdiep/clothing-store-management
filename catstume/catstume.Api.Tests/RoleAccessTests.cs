using System.Net;
using System.Net.Http.Json;
using catstume.Core.DTOs.Orders;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>T18 – Kiểm 401/403 theo từng vai trò cho module Đơn hàng (khớp ma trận quyền T17).</summary>
public class RoleAccessTests : ApiTestBase
{
    public RoleAccessTests(WebApplicationFactory<Program> factory) : base(factory) { }

    // Các test dưới đây bị chặn bởi phân quyền trước khi chạm DB nên không làm thay đổi dữ liệu.
    private static CreateOrderRequest AnyOrder() => new()
    {
        Lines = { new CreateOrderLineRequest { VariantId = 1, Quantity = 1 } }
    };

    private static CancelOrderRequest AnyCancel() => new() { Reason = "test" };

    // ---------- 401: chưa đăng nhập ----------
    [Fact]
    public async Task NoToken_ListOrders_Returns401()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Anonymous().GetAsync("/api/orders")).StatusCode);

    [Fact]
    public async Task NoToken_CreateOrder_Returns401()
        => Assert.Equal(HttpStatusCode.Unauthorized,
            (await Anonymous().PostAsJsonAsync("/api/orders", AnyOrder())).StatusCode);

    [Fact]
    public async Task NoToken_CancelOrder_Returns401()
        => Assert.Equal(HttpStatusCode.Unauthorized,
            (await Anonymous().PostAsJsonAsync("/api/orders/1/cancel", AnyCancel())).StatusCode);

    [Fact]
    public async Task InvalidToken_ListOrders_Returns401()
    {
        var c = Anonymous();
        c.DefaultRequestHeaders.Authorization = new("Bearer", "token.khong.hop.le");
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/orders")).StatusCode);
    }

    // ---------- 403: Warehouse chỉ xem ----------
    [Fact]
    public async Task Warehouse_CreateOrder_Returns403()
    {
        var c = await AsWarehouse();
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/orders", AnyOrder())).StatusCode);
    }

    [Fact]
    public async Task Warehouse_ChangeStatus_Returns403()
    {
        var c = await AsWarehouse();
        var res = await c.PutAsJsonAsync("/api/orders/1/status", new UpdateOrderStatusRequest { Status = "Confirmed" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Warehouse_CancelOrder_Returns403()
    {
        var c = await AsWarehouse();
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/orders/1/cancel", AnyCancel())).StatusCode);
    }

    [Fact]
    public async Task Warehouse_ListOrders_Returns200()
    {
        var c = await AsWarehouse();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/orders")).StatusCode);
    }

    // ---------- 403: Sales không được hủy đơn ----------
    [Fact]
    public async Task Sales_CancelOrder_Returns403()
    {
        var c = await AsSales();
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/orders/1/cancel", AnyCancel())).StatusCode);
    }

    // ---------- Admin / Manager xem được tất cả ----------
    [Fact]
    public async Task Admin_ListOrders_Returns200()
    {
        var c = await AsAdmin();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/orders")).StatusCode);
    }

    [Fact]
    public async Task Manager_ListOrders_Returns200()
    {
        var c = await AsManager();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/orders")).StatusCode);
    }

    // ---------- Sales chỉ thấy đơn của mình ----------
    [Fact]
    public async Task Sales_SeesOnlyOwnOrders()
    {
        var sales = await AsSales();
        var admin = await AsAdmin();

        var salesList = (await sales.GetFromJsonAsync<List<OrderSummaryDto>>("/api/orders"))!;
        var adminList = (await admin.GetFromJsonAsync<List<OrderSummaryDto>>("/api/orders"))!;

        Assert.All(salesList, o => Assert.NotNull(o.CreatedBy));
        Assert.True(salesList.Select(o => o.CreatedBy).Distinct().Count() <= 1);   // chỉ một người lập: chính staff
        Assert.True(salesList.Count <= adminList.Count);
    }
}
