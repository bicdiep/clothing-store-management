using catstume.Customers;
using catstume.Orders.Mock;
using catstume.Orders.Services;

namespace catstume.Orders
{
    /// <summary>
    /// Nơi DUY NHẤT chọn service mock hay thật cho module Đơn hàng.
    /// Ngày 17/10: đổi 3 dòng dưới đây sang service thật của Uyên, Kiên và T5.
    /// Đã xong: Customers (Uyên). Còn mock: Products (Kiên), Orders (T5).
    /// </summary>
    public static class OrderServices
    {
        public static ICustomerService Customers { get; set; } = new OrderCustomerService();
        public static IProductService Products { get; set; } = new MockProductService();
        public static IOrderService Orders { get; set; } = new StubOrderService();
    }
}
