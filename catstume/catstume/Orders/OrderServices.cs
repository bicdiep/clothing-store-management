using catstume.Customers;
using catstume.Orders.Services;
using catstume.Products;

namespace catstume.Orders
{
    /// <summary>
<<<<<<< HEAD
    /// Nơi chọn service cho module Đơn hàng.
    /// Đã kết nối đầy đủ các service thật:
    /// - Khách hàng: OrderCustomerService (Uyên)
    /// - Sản phẩm: ProductService (Kiên)
    /// - Đơn hàng: OrderService (Thư - T5)
=======
    /// Nơi DUY NHẤT chọn service mock hay thật cho module Đơn hàng.
    /// Đã hoàn tất kết nối thật: Customers (Uyên), Products (Kiên), Orders (T5).
>>>>>>> origin/main
    /// </summary>
    public static class OrderServices
    {
        public static ICustomerService Customers { get; set; } = new OrderCustomerService();
        public static IProductService Products { get; set; } = new ProductService();
<<<<<<< HEAD
        public static IOrderService Orders { get; set; } = new OrderService();
=======
        public static IOrderService Orders { get; set; } = new SqlOrderService();
>>>>>>> origin/main
    }
}
