using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using catstume.Core.DTOs.Categories;
using catstume.Core.DTOs.Reports;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace catstume.Api.Tests;

/// <summary>
/// U18 – Test chéo vòng 2 module của Diệp (Danh mục D10, Báo cáo D12).
/// Chỉ bổ sung các ca mà CategoryApiTests / ReportApiTests (D15) chưa phủ:
/// phân quyền còn thiếu theo ma trận, ca biên dữ liệu, và đối chiếu số liệu giữa các báo cáo.
/// Báo cáo kết quả: docs/test-cases/u18-cross-test-diep-round2-report.md
/// Test ghi vào DB trong .env: mọi danh mục tạo ra đều bị xóa trong finally.
/// </summary>
public class U18CrossTestDiepTests : ApiTestBase
{
    public U18CrossTestDiepTests(WebApplicationFactory<Program> factory) : base(factory) { }

    private static string UniqueName(string prefix) => $"{prefix}-{Guid.NewGuid().ToString("N")[..8]}";

    // ---------- Phân quyền Báo cáo (ma trận mục 2: báo cáo toàn hệ thống chỉ Admin, Manager) ----------

    [Theory]
    [InlineData("/api/reports/best-selling")]
    [InlineData("/api/reports/products/top")]
    [InlineData("/api/reports/staff-sales")]
    [InlineData("/api/reports/orders/status")]
    [InlineData("/api/reports/payment-methods")]
    [InlineData("/api/reports/revenue/monthly")]
    public async Task XT_REP_01_Sales_SystemReports_Return403(string url)
    {
        var client = await AsSales();
        var res = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Theory]
    [InlineData("/api/reports/kpi")]
    [InlineData("/api/reports/best-selling")]
    [InlineData("/api/reports/staff-sales")]
    [InlineData("/api/reports/revenue/daily")]
    public async Task XT_REP_02_Warehouse_SystemReports_Return403(string url)
    {
        var client = await AsWarehouse();
        var res = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task XT_REP_03_Manager_GetMySales_Returns200()
    {
        var client = await AsManager();
        var res = await client.GetAsync("/api/reports/my-sales");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    // ---------- Đối chiếu số liệu giữa các báo cáo ----------

    [Fact]
    public async Task XT_REP_04_Kpi_MatchesOrderStatusBreakdown()
    {
        var client = await AsAdmin();
        var kpi = await client.GetFromJsonAsync<SummaryKpiDto>("/api/reports/kpi");
        var byStatus = await client.GetFromJsonAsync<List<OrderStatusStatDto>>("/api/reports/orders/status");
        Assert.NotNull(kpi);
        Assert.NotNull(byStatus);

        Assert.Equal(5, byStatus.Count);
        Assert.Equal(kpi.TotalOrders, byStatus.Sum(s => s.Count));
        Assert.Equal(kpi.CompletedOrders, byStatus.Single(s => s.Status == "Completed").Count);
        Assert.Equal(kpi.CancelledOrders, byStatus.Single(s => s.Status == "Cancelled").Count);
        Assert.Equal(kpi.ProcessingOrders,
            byStatus.Where(s => s.Status is "Pending" or "Confirmed" or "Shipping").Sum(s => s.Count));
        Assert.Equal(kpi.CompletedRevenue, byStatus.Single(s => s.Status == "Completed").TotalAmount);
        Assert.Equal(kpi.TotalRevenue, byStatus.Where(s => s.Status != "Cancelled").Sum(s => s.TotalAmount));
    }

    [Fact]
    public async Task XT_REP_05_Kpi_MatchesPaymentMethodTotals()
    {
        var client = await AsManager();
        var kpi = await client.GetFromJsonAsync<SummaryKpiDto>("/api/reports/kpi");
        var byMethod = await client.GetFromJsonAsync<List<PaymentMethodStatDto>>("/api/reports/payment-methods");
        Assert.NotNull(kpi);
        Assert.NotNull(byMethod);

        // payment-methods loại đơn Cancelled, giống TotalRevenue của KPI
        Assert.Equal(kpi.TotalRevenue, byMethod.Sum(m => m.TotalAmount));
        Assert.Equal(kpi.TotalOrders - kpi.CancelledOrders, byMethod.Sum(m => m.Count));
    }

    [Fact]
    public async Task XT_REP_06_SalesMySales_MatchesStaffSalesRow()
    {
        var admin = await AsAdmin();
        var staffSales = await admin.GetFromJsonAsync<List<StaffSalesDto>>("/api/reports/staff-sales");
        var sales = await AsSales();
        var mine = await sales.GetFromJsonAsync<MySalesSummaryDto>("/api/reports/my-sales");
        Assert.NotNull(staffSales);
        Assert.NotNull(mine);

        var row = staffSales.Single(s => s.Username == "staff");
        Assert.Equal(row.UserId, mine.UserId);
        Assert.Equal(row.TotalOrders, mine.TotalOrders);
        Assert.Equal(row.CompletedOrders, mine.CompletedOrders);
        Assert.Equal(row.TotalRevenue, mine.TotalRevenue);
        Assert.Equal(row.CompletedRevenue, mine.CompletedRevenue);
        // Sales chỉ thấy đơn của chính mình trong danh sách gần đây
        Assert.True(mine.RecentOrders.Count <= Math.Min(10, mine.TotalOrders));
    }

    [Fact]
    public async Task XT_REP_07_StaffSales_SumEqualsKpiTotals()
    {
        var client = await AsAdmin();
        var kpi = await client.GetFromJsonAsync<SummaryKpiDto>("/api/reports/kpi");
        var staffSales = await client.GetFromJsonAsync<List<StaffSalesDto>>("/api/reports/staff-sales");
        Assert.NotNull(kpi);
        Assert.NotNull(staffSales);

        // Seed: mọi đơn đều có người lập và người lập đều đang hoạt động
        Assert.Equal(kpi.TotalOrders, staffSales.Sum(s => s.TotalOrders));
        Assert.Equal(kpi.CompletedRevenue, staffSales.Sum(s => s.CompletedRevenue));
        Assert.Equal(0, staffSales.Where(s => s.Role == "Warehouse").Sum(s => s.TotalOrders));
    }

    [Fact]
    public async Task XT_REP_08_BestSelling_IsSortedAndRanked()
    {
        var client = await AsAdmin();
        var top = await client.GetFromJsonAsync<List<TopSellingProductDto>>("/api/reports/best-selling?limit=10");
        Assert.NotNull(top);
        Assert.NotEmpty(top);
        Assert.Equal(Enumerable.Range(1, top.Count), top.Select(t => t.Rank));
        for (int i = 1; i < top.Count; i++)
            Assert.True(top[i - 1].TotalQuantity >= top[i].TotalQuantity);
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(-5, 4)]
    public async Task XT_REP_09_BestSelling_InvalidLimit_FallsBackToDefault(int limit, int expected)
    {
        var client = await AsAdmin();
        var res = await client.GetAsync($"/api/reports/best-selling?limit={limit}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var top = await res.Content.ReadFromJsonAsync<List<TopSellingProductDto>>();
        Assert.Equal(expected, top!.Count);
    }

    [Fact]
    public async Task XT_REP_10_RevenueDaily_HugeDays_IsCapped()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/revenue/daily?days=100000");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var list = await res.Content.ReadFromJsonAsync<List<DailyRevenueDto>>();
        Assert.True(list!.Count <= 365);
    }

    [Fact]
    public async Task XT_REP_11_MySales_FromAfterTo_ReturnsEmpty()
    {
        var client = await AsSales();
        var res = await client.GetAsync("/api/reports/my-sales?fromDate=2026-12-31&toDate=2026-01-01");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var mine = await res.Content.ReadFromJsonAsync<MySalesSummaryDto>();
        Assert.Equal(0, mine!.TotalOrders);
        Assert.Empty(mine.RecentOrders);
    }

    [Fact]
    public async Task XT_REP_12_MySales_InvalidDate_Returns400()
    {
        var client = await AsSales();
        var res = await client.GetAsync("/api/reports/my-sales?fromDate=khong-phai-ngay");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact(Skip = "BUG-XT-02: toDate dạng ngày (yyyy-MM-dd) bị hiểu là 00:00 nên bỏ sót đơn trong chính ngày đó. Bỏ Skip sau khi Diệp sửa.")]
    public async Task XT_REP_13_MySales_ToDateOnly_IncludesOrdersOfThatDay()
    {
        var client = await AsSales();
        var all = await client.GetFromJsonAsync<MySalesSummaryDto>("/api/reports/my-sales");
        var latest = all!.RecentOrders.OrderByDescending(o => o.OrderDate).First();
        string day = latest.OrderDate.ToString("yyyy-MM-dd");

        var oneDay = await client.GetFromJsonAsync<MySalesSummaryDto>($"/api/reports/my-sales?fromDate={day}&toDate={day}");
        Assert.Contains(oneDay!.RecentOrders, o => o.OrderId == latest.OrderId);
    }

    // ---------- Danh mục: phân quyền và ca biên ----------

    [Fact]
    public async Task XT_CAT_01_SalesAndWarehouse_CannotWriteCategories()
    {
        var admin = await AsAdmin();
        var any = (await admin.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!.First();
        var body = new UpdateCategoryRequest { Name = any.Name, Description = any.Description, IsActive = any.IsActive };

        foreach (var client in new[] { await AsSales(), await AsWarehouse() })
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest { Name = UniqueName("XT-Forbidden") })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.PutAsJsonAsync($"/api/categories/{any.CategoryId}", body)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.DeleteAsync($"/api/categories/{any.CategoryId}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden,
                (await client.PatchAsync($"/api/categories/{any.CategoryId}/status?isActive=false", null)).StatusCode);
        }
    }

    [Fact]
    public async Task XT_CAT_02_DuplicateName_IgnoresCaseAndSpaces_Returns400()
    {
        var client = await AsManager();
        var existing = (await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!.First();

        var res = await client.PostAsJsonAsync("/api/categories",
            new CreateCategoryRequest { Name = "  " + existing.Name.ToUpperInvariant() + "  " });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task XT_CAT_03_RenameToOtherCategoryName_Returns400()
    {
        var client = await AsAdmin();
        var other = (await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!.First();
        var created = await CreateCategoryAsync(client, UniqueName("XT-Rename"));
        try
        {
            var res = await client.PutAsJsonAsync($"/api/categories/{created.CategoryId}",
                new UpdateCategoryRequest { Name = other.Name.ToLowerInvariant(), IsActive = true });
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }
        finally
        {
            await client.DeleteAsync($"/api/categories/{created.CategoryId}");
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    public async Task XT_CAT_04_NameTooShort_Returns400(string name)
    {
        var client = await AsAdmin();
        var res = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest { Name = name });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task XT_CAT_05_NameAndDescriptionAtLimit_AreAccepted_OverLimit_Rejected()
    {
        var client = await AsAdmin();
        string name100 = UniqueName("XT-Max").PadRight(100, 'x');
        // Mô tả 300 ký tự = độ rộng cột categories.description (VARCHAR(300))
        var created = await CreateCategoryAsync(client, name100, new string('m', 300));
        try
        {
            Assert.Equal(100, created.Name.Length);
            var tooLong = await client.PostAsJsonAsync("/api/categories",
                new CreateCategoryRequest { Name = name100 + "y" });
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
            var descTooLong = await client.PostAsJsonAsync("/api/categories",
                new CreateCategoryRequest { Name = UniqueName("XT-Desc"), Description = new string('m', 501) });
            Assert.Equal(HttpStatusCode.BadRequest, descTooLong.StatusCode);
        }
        finally
        {
            await client.DeleteAsync($"/api/categories/{created.CategoryId}");
        }
    }

    [Fact(Skip = "BUG-XT-01: DTO cho mô tả tới 500 ký tự nhưng cột categories.description là VARCHAR(300) nên API trả 500. Bỏ Skip sau khi Diệp sửa.")]
    public async Task XT_CAT_11_Description301To500_Returns400NotServerError()
    {
        var client = await AsAdmin();
        var res = await client.PostAsJsonAsync("/api/categories",
            new CreateCategoryRequest { Name = UniqueName("XT-Desc301"), Description = new string('m', 301) });
        try
        {
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }
        finally
        {
            if (res.StatusCode == HttpStatusCode.Created)
            {
                var created = await res.Content.ReadFromJsonAsync<CategoryDto>();
                await client.DeleteAsync($"/api/categories/{created!.CategoryId}");
            }
        }
    }

    [Fact]
    public async Task XT_CAT_06_DeleteCategoryWithProducts_Returns400AndKeepsIt()
    {
        var client = await AsAdmin();
        var withProducts = (await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!
            .First(c => c.ProductCount > 0);

        var res = await client.DeleteAsync($"/api/categories/{withProducts.CategoryId}");
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/categories/{withProducts.CategoryId}")).StatusCode);
    }

    [Fact]
    public async Task XT_CAT_07_UnknownId_Returns404_ForEveryWriteAction()
    {
        var client = await AsAdmin();
        const int missing = 999999;
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/categories/{missing}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/api/categories/{missing}", new UpdateCategoryRequest { Name = UniqueName("XT-404") })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/categories/{missing}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PatchAsync($"/api/categories/{missing}/status?isActive=false", null)).StatusCode);
    }

    [Fact]
    public async Task XT_CAT_08_ToggleStatus_IsPersisted()
    {
        var client = await AsManager();
        var created = await CreateCategoryAsync(client, UniqueName("XT-Toggle"));
        try
        {
            var res = await client.PatchAsync($"/api/categories/{created.CategoryId}/status?isActive=false", null);
            Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
            var after = await client.GetFromJsonAsync<CategoryDto>($"/api/categories/{created.CategoryId}");
            Assert.False(after!.IsActive);
        }
        finally
        {
            await client.DeleteAsync($"/api/categories/{created.CategoryId}");
        }
    }

    [Theory]
    [InlineData("' OR 1=1 --")]
    [InlineData("'; DROP TABLE categories; --")]
    public async Task XT_CAT_09_KeywordWithSql_IsTreatedAsText(string keyword)
    {
        var client = await AsSales();
        var res = await client.GetAsync($"/api/categories?keyword={Uri.EscapeDataString(keyword)}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Empty((await res.Content.ReadFromJsonAsync<List<CategoryDto>>())!);
        Assert.NotEmpty((await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories"))!);
    }

    [Fact]
    public async Task XT_CAT_10_ProductCount_MatchesSeed()
    {
        var client = await AsWarehouse();
        var list = await client.GetFromJsonAsync<List<CategoryDto>>("/api/categories");
        Assert.NotNull(list);
        Assert.True(list.Count >= 5);
        Assert.True(list.Sum(c => c.ProductCount) >= 20);
    }

    private static async Task<CategoryDto> CreateCategoryAsync(HttpClient client, string name, string? description = null)
    {
        var res = await client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest { Name = name, Description = description });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<CategoryDto>())!;
    }
}
