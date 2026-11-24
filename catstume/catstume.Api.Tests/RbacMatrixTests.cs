using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>
/// T19 - Test case Phân quyền (nhóm TC-RBAC) đối chiếu ma trận quyền docs/role-matrix-and-api-contract.md.
/// Chỉ dùng endpoint đọc, hoặc ghi nhưng bị chặn bởi phân quyền trước khi chạm DB, nên không làm đổi dữ liệu.
/// Phần Đơn hàng đã có ở RoleAccessTests (T18).
/// </summary>
public class RbacMatrixTests : ApiTestBase
{
    public RbacMatrixTests(WebApplicationFactory<Program> factory) : base(factory) { }

    private async Task<HttpClient> As(string role) => role switch
    {
        "Admin" => await AsAdmin(),
        "Manager" => await AsManager(),
        "Sales" => await AsSales(),
        "Warehouse" => await AsWarehouse(),
        _ => throw new ArgumentException(role)
    };

    [Theory] // TC-RBAC-01..: GET theo vai trò
    // Quản lý người dùng: chỉ Admin
    [InlineData("/api/users", "Admin", 200)]
    [InlineData("/api/users", "Manager", 403)]
    [InlineData("/api/users", "Sales", 403)]
    [InlineData("/api/users", "Warehouse", 403)]
    // Khách hàng: Admin, Manager, Sales
    [InlineData("/api/customers", "Admin", 200)]
    [InlineData("/api/customers", "Manager", 200)]
    [InlineData("/api/customers", "Sales", 200)]
    [InlineData("/api/customers", "Warehouse", 403)]
    // Báo cáo toàn hệ thống: Admin, Manager
    [InlineData("/api/reports/kpi", "Admin", 200)]
    [InlineData("/api/reports/kpi", "Manager", 200)]
    [InlineData("/api/reports/kpi", "Sales", 403)]
    [InlineData("/api/reports/kpi", "Warehouse", 403)]
    // Báo cáo của riêng mình: Admin, Manager, Sales
    [InlineData("/api/reports/my-sales", "Sales", 200)]
    [InlineData("/api/reports/my-sales", "Warehouse", 403)]
    // Tồn kho và sản phẩm: mọi vai trò được xem
    [InlineData("/api/inventory", "Warehouse", 200)]
    [InlineData("/api/inventory", "Sales", 200)]
    [InlineData("/api/products", "Sales", 200)]
    [InlineData("/api/products", "Warehouse", 200)]
    public async Task Get_ByRole_ReturnsExpectedStatus(string url, string role, int expected)
    {
        var c = await As(role);
        Assert.Equal(expected, (int)(await c.GetAsync(url)).StatusCode);
    }

    [Theory] // TC-RBAC-20..: ghi bị chặn bởi phân quyền (403) trước khi chạm DB
    [InlineData("POST", "/api/products", "Sales")]
    [InlineData("POST", "/api/products", "Warehouse")]
    [InlineData("POST", "/api/inventory/receive", "Sales")]
    [InlineData("POST", "/api/inventory/adjust", "Sales")]
    [InlineData("POST", "/api/users", "Manager")]
    [InlineData("POST", "/api/users", "Sales")]
    [InlineData("DELETE", "/api/products/1", "Sales")]
    [InlineData("DELETE", "/api/products/1", "Warehouse")]
    [InlineData("DELETE", "/api/customers/1", "Warehouse")]
    public async Task Write_WithoutPermission_Returns403(string method, string url, string role)
    {
        var c = await As(role);
        var req = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST") req.Content = JsonContent.Create(new { });
        Assert.Equal(HttpStatusCode.Forbidden, (await c.SendAsync(req)).StatusCode);
    }

    [Theory] // TC-RBAC-30..: chưa đăng nhập luôn nhận 401 (kể cả endpoint đọc)
    [InlineData("/api/users")]
    [InlineData("/api/customers")]
    [InlineData("/api/products")]
    [InlineData("/api/inventory")]
    [InlineData("/api/reports/kpi")]
    public async Task NoToken_Returns401(string url)
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Anonymous().GetAsync(url)).StatusCode);

    [Fact] // TC-RBAC-40: endpoint công khai không cần token
    public async Task Health_IsPublic()
        => Assert.Equal(HttpStatusCode.OK, (await Anonymous().GetAsync("/api/health")).StatusCode);
}
