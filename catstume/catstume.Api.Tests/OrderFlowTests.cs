using System.Net;
using System.Net.Http.Json;
using catstume.Core.DTOs.Inventory;
using catstume.Core.DTOs.Orders;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>T18 – Luồng chính: đăng nhập → kiểm tồn → tạo đơn → kiểm tồn → trừ tồn.</summary>
public class OrderFlowTests : ApiTestBase
{
    public OrderFlowTests(WebApplicationFactory<Program> factory) : base(factory) { }

    private static async Task<List<InventoryItemDto>> GetInventory(HttpClient c)
    {
        var res = await c.GetAsync("/api/inventory");
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<List<InventoryItemDto>>())!;
    }

    [Fact]
    public async Task Sales_LoginCreateOrder_DeductsStock_ThenCancelRestoresStock()
    {
        var sales = await AsSales();                                   // 1. đăng nhập

        var item = (await GetInventory(sales))
            .First(i => i.IsActive && i.StockQuantity >= 2);
        int before = item.StockQuantity;                               // 2. kiểm tồn trước khi bán

        var create = await sales.PostAsJsonAsync("/api/orders", new CreateOrderRequest   // 3. tạo đơn
        {
            PaymentMethod = "Cash",
            Lines = { new CreateOrderLineRequest { VariantId = item.VariantId, Quantity = 2 } }
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.Content.ReadFromJsonAsync<CreateOrderResponse>())!;
        Assert.Equal("Pending", created.Status);

        try
        {
            int after = (await GetInventory(sales)).First(i => i.VariantId == item.VariantId).StockQuantity;
            Assert.Equal(before - 2, after);                           // 4. tồn kho bị trừ đúng 2
        }
        finally
        {
            // Dọn dẹp: Admin hủy đơn để hoàn kho, không làm lệch dữ liệu demo
            var admin = await AsAdmin();
            var cancel = await admin.PostAsJsonAsync($"/api/orders/{created.OrderId}/cancel",
                new CancelOrderRequest { Reason = "Integration test T18" });
            Assert.True(cancel.IsSuccessStatusCode);

            int restored = (await GetInventory(admin)).First(i => i.VariantId == item.VariantId).StockQuantity;
            Assert.Equal(before, restored);                            // hủy đơn hoàn lại tồn kho
        }
    }

    [Fact]
    public async Task CreateOrder_RecordsCreatedByAndSalesCanSeeOwnOrder()
    {
        var sales = await AsSales();
        var item = (await GetInventory(sales)).First(i => i.IsActive && i.StockQuantity >= 1);

        var create = await sales.PostAsJsonAsync("/api/orders", new CreateOrderRequest
        {
            Lines = { new CreateOrderLineRequest { VariantId = item.VariantId, Quantity = 1 } }
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await create.Content.ReadFromJsonAsync<CreateOrderResponse>())!;

        try
        {
            var detail = await sales.GetAsync($"/api/orders/{created.OrderId}");
            Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
            var dto = (await detail.Content.ReadFromJsonAsync<OrderDetailDto>())!;
            Assert.NotNull(dto.CreatedBy);                             // created_by được ghi từ JWT
        }
        finally
        {
            var admin = await AsAdmin();
            await admin.PostAsJsonAsync($"/api/orders/{created.OrderId}/cancel",
                new CancelOrderRequest { Reason = "Integration test T18" });
        }
    }
}
