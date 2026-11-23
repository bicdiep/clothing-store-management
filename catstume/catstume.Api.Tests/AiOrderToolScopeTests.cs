using System.Text.Json;
using catstume.Api.Repositories;
using catstume.Api.Services.Ai;
using catstume.Api.Services.Ai.Tools;
using catstume.Core.DTOs.Customers;
using catstume.Core.DTOs.Orders;
using catstume.Core.Enums;

namespace catstume.Api.Tests;

/// <summary>
/// U16 – Unit test (không cần DB): tool search_orders / get_customer_orders lấy phạm vi dữ liệu
/// từ người đang hỏi (JWT), Sales chỉ được truy vấn đơn do mình lập; tham số LLM không đổi được phạm vi.
/// </summary>
public class AiOrderToolScopeTests
{
    private static readonly Guid SalesId = Guid.NewGuid();
    private static readonly Guid OtherId = Guid.NewGuid();

    private static AiUserContext User(UserRole role, Guid? id = null) => new(id ?? Guid.NewGuid(), role, role.ToString().ToLower());

    private static JsonElement Args(object args) => JsonSerializer.SerializeToElement(args);

    // ---------- search_orders ----------
    [Fact]
    public async Task SearchOrders_Sales_FiltersByOwnUserId()
    {
        var repo = new FakeOrderRepository();
        var result = await new SearchOrdersTool(repo).ExecuteAsync(Args(new { }), User(UserRole.Sales, SalesId));

        Assert.Equal(SalesId, repo.LastCreatedBy);
        Assert.Contains("\"scope\":\"own\"", result.PayloadJson);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Manager)]
    [InlineData(UserRole.Warehouse)]
    public async Task SearchOrders_NonSales_SeesAllOrders(UserRole role)
    {
        var repo = new FakeOrderRepository();
        var result = await new SearchOrdersTool(repo).ExecuteAsync(Args(new { }), User(role));

        Assert.True(repo.SearchCalled);
        Assert.Null(repo.LastCreatedBy);
        Assert.Contains("\"scope\":\"all\"", result.PayloadJson);
    }

    [Fact]
    public async Task SearchOrders_Sales_CannotWidenScopeThroughArguments()
    {
        // LLM bị prompt injection gửi thêm createdBy/userId của người khác -> server bỏ qua
        var repo = new FakeOrderRepository();
        await new SearchOrdersTool(repo).ExecuteAsync(
            Args(new { createdBy = OtherId, userId = OtherId, scope = "all" }), User(UserRole.Sales, SalesId));

        Assert.Equal(SalesId, repo.LastCreatedBy);
    }

    [Fact]
    public async Task SearchOrders_SalesOrderDetail_UsesOwnScope_AndHidesOthersOrder()
    {
        var repo = new FakeOrderRepository(); // GetByIdAsync có lọc createdBy -> trả null (đơn của người khác)
        var result = await new SearchOrdersTool(repo).ExecuteAsync(Args(new { orderId = 5 }), User(UserRole.Sales, SalesId));

        Assert.Equal(SalesId, repo.LastCreatedBy);
        Assert.Contains("\"found\":false", result.PayloadJson);
    }

    [Fact]
    public async Task SearchOrders_ParsesStatusAndDates()
    {
        var repo = new FakeOrderRepository();
        await new SearchOrdersTool(repo).ExecuteAsync(
            Args(new { status = "completed", fromDate = "2026-11-01", toDate = "2026-11-20" }), User(UserRole.Admin));

        Assert.Equal("Completed", repo.LastStatus);
        Assert.Equal(new DateTime(2026, 11, 1), repo.LastFrom);
        Assert.Equal(new DateTime(2026, 11, 20), repo.LastTo);
    }

    [Theory]
    [InlineData("{\"status\":\"Unknown\"}")]
    [InlineData("{\"fromDate\":\"2026-11-20\",\"toDate\":\"2026-11-01\"}")]
    [InlineData("{\"fromDate\":\"khong-phai-ngay\"}")]
    [InlineData("{\"orderId\":0}")]
    public async Task SearchOrders_InvalidArguments_Throw(string json)
    {
        var tool = new SearchOrdersTool(new FakeOrderRepository());
        using var doc = JsonDocument.Parse(json);
        await Assert.ThrowsAsync<ArgumentException>(() => tool.ExecuteAsync(doc.RootElement.Clone(), User(UserRole.Admin)));
    }

    // ---------- get_customer_orders ----------
    [Fact]
    public void GetCustomerOrders_AllowedRoles_ExcludeWarehouse()
    {
        var tool = new GetCustomerOrdersTool(new FakeCustomerRepository());
        Assert.DoesNotContain(UserRole.Warehouse, tool.AllowedRoles);
        Assert.Contains(UserRole.Sales, tool.AllowedRoles);
        Assert.Equal(4, new SearchOrdersTool(new FakeOrderRepository()).AllowedRoles.Count);
    }

    [Fact]
    public async Task GetCustomerOrders_Sales_FiltersOrdersAndSpendingByOwnUserId()
    {
        var repo = new FakeCustomerRepository();
        var result = await new GetCustomerOrdersTool(repo).ExecuteAsync(Args(new { customerId = 1 }), User(UserRole.Sales, SalesId));

        Assert.Equal(SalesId, repo.OrdersCreatedBy);
        Assert.Equal(SalesId, repo.SpendingCreatedBy);
        Assert.Contains("\"scope\":\"own\"", result.PayloadJson);
    }

    [Fact]
    public async Task GetCustomerOrders_Manager_SeesAllOrders()
    {
        var repo = new FakeCustomerRepository();
        await new GetCustomerOrdersTool(repo).ExecuteAsync(Args(new { customerId = 1 }), User(UserRole.Manager));

        Assert.True(repo.OrdersCalled);
        Assert.Null(repo.OrdersCreatedBy);
        Assert.Null(repo.SpendingCreatedBy);
    }

    [Fact]
    public async Task GetCustomerOrders_KeywordMatchesMany_AsksToClarify()
    {
        var repo = new FakeCustomerRepository
        {
            SearchResult = { new CustomerDto { CustomerId = 1, FullName = "Nguyễn An" }, new CustomerDto { CustomerId = 2, FullName = "Nguyễn Bình" } }
        };
        var result = await new GetCustomerOrdersTool(repo).ExecuteAsync(Args(new { keyword = "Nguyễn" }), User(UserRole.Admin));

        Assert.Contains("\"needsClarification\":true", result.PayloadJson);
        Assert.False(repo.OrdersCalled);
    }

    [Fact]
    public async Task GetCustomerOrders_NoCustomerIdOrKeyword_Throws()
    {
        var tool = new GetCustomerOrdersTool(new FakeCustomerRepository());
        await Assert.ThrowsAsync<ArgumentException>(() => tool.ExecuteAsync(Args(new { }), User(UserRole.Admin)));
    }

    // ---------- Repository giả ----------
    private sealed class FakeOrderRepository : IOrderRepository
    {
        public bool SearchCalled { get; private set; }
        public Guid? LastCreatedBy { get; private set; }
        public string? LastStatus { get; private set; }
        public DateTime? LastFrom { get; private set; }
        public DateTime? LastTo { get; private set; }

        public Task<List<OrderSummaryDto>> SearchAsync(string? keyword, string? status, DateTime? fromDate, DateTime? toDate, Guid? createdBy, CancellationToken ct = default)
        {
            SearchCalled = true;
            LastCreatedBy = createdBy;
            LastStatus = status;
            LastFrom = fromDate;
            LastTo = toDate;
            return Task.FromResult(new List<OrderSummaryDto>
            {
                new() { OrderId = 1, Status = "Completed", TotalAmount = 100_000 },
                new() { OrderId = 2, Status = "Cancelled", TotalAmount = 50_000 }
            });
        }

        public Task<OrderDetailDto?> GetByIdAsync(int orderId, Guid? createdBy, CancellationToken ct = default)
        {
            LastCreatedBy = createdBy;
            return Task.FromResult<OrderDetailDto?>(createdBy.HasValue ? null : new OrderDetailDto { OrderId = orderId });
        }

        public Task<CreateOrderResponse> CreateAsync(CreateOrderRequest request, Guid createdBy, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> UpdateStatusAsync(int orderId, OrderStatus target, Guid? createdBy, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> CancelAsync(int orderId, string? reason, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        public List<CustomerDto> SearchResult { get; } = new();
        public bool OrdersCalled { get; private set; }
        public Guid? OrdersCreatedBy { get; private set; }
        public Guid? SpendingCreatedBy { get; private set; }

        public Task<List<CustomerDto>> SearchAsync(string? keyword, bool? isActive, int? limit, CancellationToken ct = default)
            => Task.FromResult(SearchResult);

        public Task<CustomerDto?> GetByIdAsync(int id, CancellationToken ct = default)
            => Task.FromResult<CustomerDto?>(new CustomerDto { CustomerId = id, FullName = "Khách test" });

        public Task<List<CustomerOrderDto>> GetOrdersAsync(int customerId, Guid? createdBy, CancellationToken ct = default)
        {
            OrdersCalled = true;
            OrdersCreatedBy = createdBy;
            return Task.FromResult(new List<CustomerOrderDto> { new() { OrderId = 1, Status = "Completed", TotalAmount = 100_000 } });
        }

        public Task<CustomerSpendingDto> GetSpendingAsync(int customerId, Guid? createdBy, CancellationToken ct = default)
        {
            SpendingCreatedBy = createdBy;
            return Task.FromResult(new CustomerSpendingDto { TotalSpent = 100_000, ValidOrderCount = 1 });
        }

        public Task<CustomerDto> InsertAsync(CustomerDto customer, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<CustomerDto?> UpdateAsync(CustomerDto customer, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool?> DeleteOrDeactivateAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
