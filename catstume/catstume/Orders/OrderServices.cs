using catstume.Customers;
using catstume.Orders.Mock;
using catstume.Orders.Services;
using catstume.Products;

namespace catstume.Orders
{
    /// <summary>
    /// Nơi DUY NHẤT chọn service mock hay thật cho module Đơn hàng.
    /// Đã hoàn tất kết nối thật: Customers (Uyên), Products (Kiên), Orders (T5).
    /// </summary>
    public static class OrderServices
    {
        public static ICustomerService Customers { get; set; } = new OrderCustomerService();
        public static IProductService Products { get; set; } = new ProductService();
        public static IOrderService Orders { get; set; } = new SqlOrderService();
    }
}
