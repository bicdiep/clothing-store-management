using System.Net;
using System.Net.Http.Json;
using catstume.Core.DTOs.Inventory;
using catstume.Core.DTOs.Orders;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>
/// T19 - Test case Đơn hàng gồm ca biên (nhóm TC-ORD trong docs/test-cases/t19-auth-rbac-orders-test-cases.md).
/// Ca chỉ bị từ chối (400/404) không để lại dữ liệu. Ca tạo đơn thật đều tự hủy để hoàn kho, giống T18.
/// </summary>
public class OrderValidationTests : ApiTestBase
{
    public OrderValidationTests(WebApplicationFactory<Program> factory) : base(factory) { }

    private static async Task<List<InventoryItemDto>> Inventory(HttpClient c)
        => (await c.GetFromJsonAsync<List<InventoryItemDto>>("/api/inventory"))!;

    private static Task<HttpResponseMessage> Create(HttpClient c, int variantId, int qty, string? payment = null, string? note = null)
        => c.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            PaymentMethod = payment,
            Note = note,
            Lines = { new CreateOrderLineRequest { VariantId = variantId, Quantity = qty } }
        });

    private async Task CancelQuietly(int orderId)
    {
        var admin = await AsAdmin();
        await admin.PostAsJsonAsync($"/api/orders/{orderId}/cancel", new CancelOrderRequest { Reason = "Test T19" });
    }

    // ---------- Dữ liệu đầu vào sai: bị chặn trước khi ghi DB ----------
    [Fact] // TC-ORD-01
    public async Task Create_EmptyLines_Returns400()
    {
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/orders", new CreateOrderRequest());
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Theory] // TC-ORD-02 (biên: 0 và số âm)
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task Create_QuantityZeroOrNegative_Returns400(int qty)
    {
        var c = await AsSales();
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(c, 1, qty)).StatusCode);
    }

    [Theory] // TC-ORD-03
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Create_InvalidVariantId_Returns400(int variantId)
    {
        var c = await AsSales();
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(c, variantId, 1)).StatusCode);
    }

    [Fact] // TC-ORD-04
    public async Task Create_VariantNotFound_Returns400()
    {
        var c = await AsSales();
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(c, 999_999, 1)).StatusCode);
    }

    [Fact] // TC-ORD-05
    public async Task Create_InvalidPaymentMethod_Returns400()
    {
        var c = await AsSales();
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(c, 1, 1, payment: "bitcoin")).StatusCode);
    }

    [Fact] // TC-ORD-06 (biên: ghi chú 301 ký tự)
    public async Task Create_NoteTooLong_Returns400()
    {
        var c = await AsSales();
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(c, 1, 1, note: new string('a', 301))).StatusCode);
    }

    [Fact] // TC-ORD-07
    public async Task Create_CustomerNotFound_Returns400()
    {
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            CustomerId = 999_999,
            Lines = { new CreateOrderLineRequest { VariantId = 1, Quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ---------- Tồn kho ----------
    [Fact] // TC-ORD-08 (biên: đặt vượt tồn đúng 1 đơn vị; tồn kho không đổi)
    public async Task Create_QuantityExceedsStockByOne_Returns400_AndStockUnchanged()
    {
        var c = await AsSales();
        var item = (await Inventory(c)).First(i => i.IsActive && i.StockQuantity > 0);

        var res = await Create(c, item.VariantId, item.StockQuantity + 1);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);

        var after = (await Inventory(c)).First(i => i.VariantId == item.VariantId).StockQuantity;
        Assert.Equal(item.StockQuantity, after);
    }

    [Fact] // TC-ORD-09 (biên: đặt đúng bằng tồn thì được; sau đó hủy hoàn kho)
    public async Task Create_QuantityEqualsStock_Succeeds_ThenCancelRestoresStock()
    {
        var c = await AsSales();
        var item = (await Inventory(c)).First(i => i.IsActive && i.StockQuantity is >= 1 and <= 50);

        var res = await Create(c, item.VariantId, item.StockQuantity);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = (await res.Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        try
        {
            Assert.Equal(0, (await Inventory(c)).First(i => i.VariantId == item.VariantId).StockQuantity);
        }
        finally
        {
            await CancelQuietly(created.OrderId);
        }
        Assert.Equal(item.StockQuantity, (await Inventory(c)).First(i => i.VariantId == item.VariantId).StockQuantity);
    }

    // ---------- Tính tiền ở server ----------
    [Fact] // TC-ORD-10 (server tự lấy giá từ DB: tổng = giá × số lượng)
    public async Task Create_TotalAmount_EqualsDbPriceTimesQuantity()
    {
        var c = await AsSales();
        var item = (await Inventory(c)).First(i => i.IsActive && i.StockQuantity >= 2);

        var res = await Create(c, item.VariantId, 2);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = (await res.Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        try
        {
            Assert.Equal(item.Price * 2, created.TotalAmount);
            var detail = (await c.GetFromJsonAsync<OrderDetailDto>($"/api/orders/{created.OrderId}"))!;
            Assert.Equal(created.TotalAmount, detail.TotalAmount);
            Assert.Equal(detail.TotalAmount, detail.Lines.Sum(l => l.UnitPrice * l.Quantity));
        }
        finally { await CancelQuietly(created.OrderId); }
    }

    [Fact] // TC-ORD-11 (hai dòng trùng biến thể được gộp thành một)
    public async Task Create_DuplicateVariantLines_AreMerged()
    {
        var c = await AsSales();
        var item = (await Inventory(c)).First(i => i.IsActive && i.StockQuantity >= 3);

        var res = await c.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            Lines =
            {
                new CreateOrderLineRequest { VariantId = item.VariantId, Quantity = 1 },
                new CreateOrderLineRequest { VariantId = item.VariantId, Quantity = 2 }
            }
        });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = (await res.Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        try
        {
            Assert.Equal(item.Price * 3, created.TotalAmount);
            var detail = (await c.GetFromJsonAsync<OrderDetailDto>($"/api/orders/{created.OrderId}"))!;
            Assert.Single(detail.Lines);
            Assert.Equal(3, detail.Lines[0].Quantity);
        }
        finally { await CancelQuietly(created.OrderId); }
    }

    // ---------- Trạng thái ----------
    [Theory] // TC-ORD-12
    [InlineData("Shipping")]    // nhảy cóc từ Pending
    [InlineData("Completed")]
    [InlineData("Pending")]     // giữ nguyên
    [InlineData("Cancelled")]   // hủy phải dùng endpoint riêng
    [InlineData("HoanThanh")]   // giá trị không tồn tại
    public async Task UpdateStatus_InvalidTransitionFromPending_Returns400(string target)
    {
        var c = await AsSales();
        var item = (await Inventory(c)).First(i => i.IsActive && i.StockQuantity >= 1);
        var created = (await (await Create(c, item.VariantId, 1)).Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        try
        {
            var res = await c.PutAsJsonAsync($"/api/orders/{created.OrderId}/status", new UpdateOrderStatusRequest { Status = target });
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }
        finally { await CancelQuietly(created.OrderId); }
    }

    [Fact] // TC-ORD-13 (Pending -> Confirmed hợp lệ)
    public async Task UpdateStatus_PendingToConfirmed_Returns204()
    {
        var c = await AsSales();
        var item = (await Inventory(c)).First(i => i.IsActive && i.StockQuantity >= 1);
        var created = (await (await Create(c, item.VariantId, 1)).Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        try
        {
            var res = await c.PutAsJsonAsync($"/api/orders/{created.OrderId}/status", new UpdateOrderStatusRequest { Status = "Confirmed" });
            Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
            Assert.Equal("Confirmed", (await c.GetFromJsonAsync<OrderDetailDto>($"/api/orders/{created.OrderId}"))!.Status);
        }
        finally { await CancelQuietly(created.OrderId); }
    }

    [Fact] // TC-ORD-14 (hủy hai lần: lần hai bị từ chối, không hoàn kho lặp)
    public async Task Cancel_Twice_SecondReturns400_AndStockRestoredOnce()
    {
        var admin = await AsAdmin();
        var item = (await Inventory(admin)).First(i => i.IsActive && i.StockQuantity >= 1);
        var created = (await (await Create(admin, item.VariantId, 1)).Content.ReadFromJsonAsync<CreateOrderResponse>())!;

        var first = await admin.PostAsJsonAsync($"/api/orders/{created.OrderId}/cancel", new CancelOrderRequest { Reason = "Test T19" });
        var second = await admin.PostAsJsonAsync($"/api/orders/{created.OrderId}/cancel", new CancelOrderRequest { Reason = "Test T19" });

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
        Assert.Equal(item.StockQuantity, (await Inventory(admin)).First(i => i.VariantId == item.VariantId).StockQuantity);
    }

    [Fact] // TC-ORD-15
    public async Task Cancel_NonExistentOrder_Returns404()
    {
        var admin = await AsAdmin();
        var res = await admin.PostAsJsonAsync("/api/orders/99999999/cancel", new CancelOrderRequest { Reason = "x" });
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact] // TC-ORD-16
    public async Task GetOrder_NonExistent_Returns404()
    {
        var admin = await AsAdmin();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync("/api/orders/99999999")).StatusCode);
    }

    // ---------- Lọc danh sách ----------
    [Fact] // TC-ORD-17
    public async Task List_InvalidStatusFilter_Returns400()
    {
        var c = await AsAdmin();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/orders?status=abc")).StatusCode);
    }

    [Fact] // TC-ORD-18 (biên: ngày bắt đầu sau ngày kết thúc)
    public async Task List_FromDateAfterToDate_Returns400()
    {
        var c = await AsAdmin();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await c.GetAsync("/api/orders?fromDate=2026-12-01&toDate=2026-11-01")).StatusCode);
    }

    [Fact] // TC-ORD-19 (biên: từ ngày = đến ngày vẫn hợp lệ)
    public async Task List_SameFromAndToDate_Returns200()
    {
        var c = await AsAdmin();
        Assert.Equal(HttpStatusCode.OK,
            (await c.GetAsync("/api/orders?fromDate=2026-11-01&toDate=2026-11-01")).StatusCode);
    }

    // ---------- Phân quyền theo đơn ----------
    [Fact] // TC-RBAC-56 (Sales xem đơn của người khác nhận 404, không lộ sự tồn tại)
    public async Task Sales_GetOtherUsersOrder_Returns404()
    {
        var admin = await AsAdmin();
        var item = (await Inventory(admin)).First(i => i.IsActive && i.StockQuantity >= 1);
        var created = (await (await Create(admin, item.VariantId, 1)).Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        try
        {
            var sales = await AsSales();
            Assert.Equal(HttpStatusCode.NotFound, (await sales.GetAsync($"/api/orders/{created.OrderId}")).StatusCode);
            var res = await sales.PutAsJsonAsync($"/api/orders/{created.OrderId}/status", new UpdateOrderStatusRequest { Status = "Confirmed" });
            Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        }
        finally { await CancelQuietly(created.OrderId); }
    }
}
