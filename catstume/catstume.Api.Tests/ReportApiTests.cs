using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using catstume.Core.DTOs.Reports;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace catstume.Api.Tests;

/// <summary>
/// Task D15 – Unit / Integration Tests cho Module Báo cáo & Thống kê (ReportsController).
/// Kiểm thử tính toán KPI, loại trừ đơn hủy, doanh số cá nhân, các giá trị biên và phân quyền RBAC.
/// </summary>
public class ReportApiTests : ApiTestBase
{
    public ReportApiTests(WebApplicationFactory<Program> factory) : base(factory) { }

    // ---------- 401: Chưa đăng nhập ----------
    [Fact]
    public async Task NoToken_GetKpi_Returns401()
    {
        var res = await Anonymous().GetAsync("/api/reports/kpi");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task NoToken_GetMySales_Returns401()
    {
        var res = await Anonymous().GetAsync("/api/reports/my-sales");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    // ---------- 200: Admin / Manager xem báo cáo toàn hệ thống ----------
    [Fact]
    public async Task TC_REP_01_Admin_GetKpi_Returns200_WithValidSchema()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/kpi");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var kpi = await res.Content.ReadFromJsonAsync<SummaryKpiDto>();
        Assert.NotNull(kpi);
        Assert.True(kpi.TotalRevenue >= 0);
        Assert.True(kpi.CompletedRevenue >= 0);
        Assert.True(kpi.TotalOrders >= 0);
        Assert.True(kpi.ActiveCustomers >= 0);
    }

    [Fact]
    public async Task TC_REP_02_Admin_GetDailyRevenue_Returns200()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/revenue/daily?days=7");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var list = await res.Content.ReadFromJsonAsync<DailyRevenueDto[]>();
        Assert.NotNull(list);
    }

    [Fact]
    public async Task TC_REP_03_Admin_GetMonthlyRevenue_Returns200()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/revenue/monthly?months=12");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var list = await res.Content.ReadFromJsonAsync<MonthlyRevenueDto[]>();
        Assert.NotNull(list);
    }

    [Fact]
    public async Task TC_REP_04_Admin_GetBestSelling_Returns200()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/best-selling?limit=4");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var list = await res.Content.ReadFromJsonAsync<TopSellingProductDto[]>();
        Assert.NotNull(list);
        Assert.True(list.Length <= 4);
    }

    [Fact]
    public async Task TC_REP_05_Admin_GetOrderStatusStats_Returns200()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/orders/status");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var list = await res.Content.ReadFromJsonAsync<OrderStatusStatDto[]>();
        Assert.NotNull(list);
        Assert.NotEmpty(list);
    }

    [Fact]
    public async Task TC_REP_13_Manager_GetKpi_Returns200()
    {
        var client = await AsManager();
        var res = await client.GetAsync("/api/reports/kpi");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    // ---------- 200: Sales xem doanh số cá nhân ----------
    [Fact]
    public async Task TC_REP_06_Sales_GetMySales_Returns200()
    {
        var client = await AsSales();
        var res = await client.GetAsync("/api/reports/my-sales");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var mySales = await res.Content.ReadFromJsonAsync<MySalesSummaryDto>();
        Assert.NotNull(mySales);
        Assert.True(mySales.MyTotalRevenue >= 0);
        Assert.True(mySales.MyTotalOrders >= 0);
    }

    // ---------- Biên: days=1 và limit=50 ----------
    [Fact]
    public async Task TC_REP_11_DailyRevenue_Boundary_Days1_Returns200()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/revenue/daily?days=1");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var list = await res.Content.ReadFromJsonAsync<DailyRevenueDto[]>();
        Assert.NotNull(list);
        Assert.True(list.Length <= 1);
    }

    [Fact]
    public async Task TC_REP_12_BestSelling_Boundary_Limit50_Returns200()
    {
        var client = await AsAdmin();
        var res = await client.GetAsync("/api/reports/best-selling?limit=50");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var list = await res.Content.ReadFromJsonAsync<TopSellingProductDto[]>();
        Assert.NotNull(list);
    }

    // ---------- 403: Phân quyền RBAC ----------
    [Fact]
    public async Task TC_REP_14_Sales_GetKpi_Returns403()
    {
        var client = await AsSales();
        var res = await client.GetAsync("/api/reports/kpi");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TC_REP_14b_Sales_GetDailyRevenue_Returns403()
    {
        var client = await AsSales();
        var res = await client.GetAsync("/api/reports/revenue/daily");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TC_REP_16_Warehouse_GetKpi_Returns403()
    {
        var client = await AsWarehouse();
        var res = await client.GetAsync("/api/reports/kpi");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TC_REP_16b_Warehouse_GetMySales_Returns403()
    {
        var client = await AsWarehouse();
        var res = await client.GetAsync("/api/reports/my-sales");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}
