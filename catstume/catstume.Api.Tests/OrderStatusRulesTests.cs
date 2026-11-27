using catstume.Core.Enums;

namespace catstume.Api.Tests;

/// <summary>T19 - Unit test luật chuyển trạng thái đơn (nhóm TC-STA trong docs/test-cases/t19-auth-rbac-orders-test-cases.md).</summary>
public class OrderStatusRulesTests
{
    [Theory] // TC-STA-01
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Shipping)]
    [InlineData(OrderStatus.Shipping, OrderStatus.Completed)]
    public void ValidForwardTransitions_Allowed(OrderStatus from, OrderStatus to)
        => Assert.True(OrderStatusRules.CanTransition(from, to));

    [Theory] // TC-STA-02
    [InlineData(OrderStatus.Pending, OrderStatus.Shipping)]      // nhảy cóc
    [InlineData(OrderStatus.Pending, OrderStatus.Completed)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Completed)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Pending)]     // đi lùi
    [InlineData(OrderStatus.Shipping, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Pending, OrderStatus.Pending)]       // giữ nguyên
    public void InvalidTransitions_Rejected(OrderStatus from, OrderStatus to)
        => Assert.False(OrderStatusRules.CanTransition(from, to));

    [Theory] // TC-STA-03
    [InlineData(OrderStatus.Completed)]
    [InlineData(OrderStatus.Cancelled)]
    public void FinalStatuses_CannotChangeOrCancel(OrderStatus final)
    {
        foreach (var target in Enum.GetValues<OrderStatus>())
            Assert.False(OrderStatusRules.CanTransition(final, target));
        Assert.False(OrderStatusRules.CanCancel(final));
    }

    [Theory] // TC-STA-04
    [InlineData(OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Shipping)]
    public void NonFinalStatuses_CanCancel(OrderStatus current)
        => Assert.True(OrderStatusRules.CanCancel(current));

    [Theory] // TC-STA-05
    [InlineData("Confirmed", true)]
    [InlineData("  shipping ", true)]
    [InlineData("COMPLETED", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("Done", false)]
    [InlineData("99", false)]
    public void TryParse_HandlesCaseSpacesAndInvalid(string? input, bool ok)
        => Assert.Equal(ok, OrderStatusRules.TryParse(input, out _));
}
