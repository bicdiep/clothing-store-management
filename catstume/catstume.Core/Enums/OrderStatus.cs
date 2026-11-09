namespace catstume.Core.Enums
{
    /// <summary>
    /// Các trạng thái của đơn hàng trong quy trình bán hàng
    /// </summary>
    public enum OrderStatus
    {
        Pending = 1,
        Confirmed = 2,
        Shipping = 3,
        Completed = 4,
        Cancelled = 5
    }
}
