using System;

namespace catstume.Core.Enums
{
    /// <summary>
    /// Luật chuyển trạng thái đơn hàng, dùng ở server (nguồn quyết định duy nhất).
    /// Pending -> Confirmed -> Shipping -> Completed; Pending/Confirmed/Shipping có thể -> Cancelled.
    /// Completed và Cancelled là trạng thái kết thúc.
    /// </summary>
    public static class OrderStatusRules
    {
        public static bool TryParse(string? value, out OrderStatus status)
            => Enum.TryParse(value?.Trim(), ignoreCase: true, out status) && Enum.IsDefined(typeof(OrderStatus), status);

        public static bool CanTransition(OrderStatus current, OrderStatus target) => (current, target) switch
        {
            (OrderStatus.Pending, OrderStatus.Confirmed) => true,
            (OrderStatus.Pending, OrderStatus.Cancelled) => true,
            (OrderStatus.Confirmed, OrderStatus.Shipping) => true,
            (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
            (OrderStatus.Shipping, OrderStatus.Completed) => true,
            (OrderStatus.Shipping, OrderStatus.Cancelled) => true,
            _ => false
        };

        public static bool CanCancel(OrderStatus current) => CanTransition(current, OrderStatus.Cancelled);
    }
}
