using catstume.Api.Services;
using catstume.Core.DTOs.Orders;

namespace catstume.Api.Tests;

/// <summary>
/// T19 - Unit test tính tiền (không cần database, không cần API chạy).
/// Mã test case tương ứng trong docs/test-cases/t19-auth-rbac-orders-test-cases.md (nhóm TC-PRC).
/// </summary>
public class OrderPricingTests
{
    private static CreateOrderLineRequest Line(int variantId, int qty) => new() { VariantId = variantId, Quantity = qty };

    // ---------- Tổng tiền ----------
    [Fact] // TC-PRC-01
    public void Total_SingleLine_IsUnitPriceTimesQuantity()
        => Assert.Equal(398_000m, OrderPricing.CalculateTotal(new[] { (2, 199_000m) }));

    [Fact] // TC-PRC-02
    public void Total_MultipleLines_IsSumOfLineTotals()
        => Assert.Equal(607_000m, OrderPricing.CalculateTotal(new[] { (1, 349_000m), (2, 129_000m) }));

    [Fact] // TC-PRC-03
    public void Total_NoLines_IsZero()
        => Assert.Equal(0m, OrderPricing.CalculateTotal(Array.Empty<(int, decimal)>()));

    [Fact] // TC-PRC-04
    public void Total_ZeroPrice_IsZero()
        => Assert.Equal(0m, OrderPricing.CalculateTotal(new[] { (5, 0m) }));

    [Fact] // TC-PRC-05
    public void Total_DecimalPrice_KeepsExactValue()
        => Assert.Equal(0.30m, OrderPricing.CalculateTotal(new[] { (3, 0.10m) }));   // decimal không sai số như double

    [Fact] // TC-PRC-06
    public void Total_LargeValues_NoOverflow()
        => Assert.Equal(9_990_000_000m, OrderPricing.CalculateTotal(new[] { (999, 10_000_000m) }));

    [Fact] // TC-PRC-07
    public void LineTotal_IsUnitPriceTimesQuantity()
        => Assert.Equal(258_000m, OrderPricing.LineTotal(2, 129_000m));

    // ---------- Gộp dòng ----------
    [Fact] // TC-PRC-08
    public void MergeLines_SameVariant_SumsQuantity()
    {
        var merged = OrderPricing.MergeLines(new[] { Line(7, 2), Line(7, 3) });
        Assert.Single(merged);
        Assert.Equal((7, 5), merged[0]);
    }

    [Fact] // TC-PRC-09
    public void MergeLines_SortsByVariantId()
    {
        var merged = OrderPricing.MergeLines(new[] { Line(9, 1), Line(2, 1), Line(5, 1) });
        Assert.Equal(new[] { 2, 5, 9 }, merged.Select(m => m.VariantId));
    }

    [Fact] // TC-PRC-10
    public void MergeLines_QuantityOverflow_Throws()
        => Assert.Throws<OverflowException>(() => OrderPricing.MergeLines(new[] { Line(1, int.MaxValue), Line(1, 1) }));

    // ---------- Phương thức thanh toán ----------
    [Theory] // TC-PRC-11
    [InlineData(null, "Cash")]
    [InlineData("", "Cash")]
    [InlineData("   ", "Cash")]
    [InlineData("cash", "Cash")]
    [InlineData("TRANSFER", "Transfer")]
    [InlineData("  Card  ", "Card")]
    public void NormalizePaymentMethod_AcceptsKnownValues(string? input, string expected)
        => Assert.Equal(expected, OrderPricing.NormalizePaymentMethod(input));

    [Theory] // TC-PRC-12
    [InlineData("bitcoin")]
    [InlineData("momo")]
    public void NormalizePaymentMethod_UnknownValue_Throws(string input)
        => Assert.Throws<InvalidOperationException>(() => OrderPricing.NormalizePaymentMethod(input));
}
