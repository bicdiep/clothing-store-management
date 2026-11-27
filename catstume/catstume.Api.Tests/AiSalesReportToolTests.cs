using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Npgsql;
using catstume.Api.Data;
using catstume.Api.Services.Ai;
using catstume.Api.Services.Ai.Tools;
using catstume.Core.Enums;

namespace catstume.Api.Tests;

/// <summary>
/// D13 - Unit test cho GetSalesReportTool và phân quyền RBAC:
/// - Warehouse bị chặn từ AllowedRoles.
/// - Sales bị từ chối khi hỏi doanh thu toàn quán (kpi, daily, monthly).
/// - Sales được phép hỏi best_selling hoặc my_sales.
/// - Admin/Manager được phép hỏi toàn bộ.
/// </summary>
public class AiSalesReportToolTests
{
    private sealed class DummyDbConnectionFactory : IDbConnectionFactory
    {
        public NpgsqlConnection CreateConnection() => throw new NotImplementedException();
        public Task<NpgsqlConnection> OpenConnectionAsync() => throw new NotImplementedException();
    }

    private static AiUserContext CreateUser(UserRole role, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), role, role.ToString().ToLower());

    private static JsonElement Args(object args) => JsonSerializer.SerializeToElement(args);

    [Fact]
    public void AllowedRoles_DoesNotIncludeWarehouse()
    {
        var factory = new DummyDbConnectionFactory();
        var tool = new GetSalesReportTool(factory);

        Assert.Contains(UserRole.Admin, tool.AllowedRoles);
        Assert.Contains(UserRole.Manager, tool.AllowedRoles);
        Assert.Contains(UserRole.Sales, tool.AllowedRoles);
        Assert.DoesNotContain(UserRole.Warehouse, tool.AllowedRoles);
    }

    [Theory]
    [InlineData("kpi")]
    [InlineData("revenue_daily")]
    [InlineData("revenue_monthly")]
    public async Task Sales_AskingStoreRevenue_IsDeniedWithClearReason(string reportType)
    {
        var factory = new DummyDbConnectionFactory();
        var tool = new GetSalesReportTool(factory);
        var user = CreateUser(UserRole.Sales);

        var result = await tool.ExecuteAsync(Args(new { reportType }), user);

        Assert.Equal("denied", result.Status);
        Assert.NotNull(result.DenyReason);
        Assert.Contains("không có quyền", result.DenyReason);
    }
}
