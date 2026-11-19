using catstume.Customers;
using catstume.Orders.Services;
using catstume.Products;

namespace catstume.Orders
{
    /// <summary>
    /// Nơi chọn service cho module Đơn hàng.
    /// Đã hoàn tất kết nối thật:
    /// - Khách hàng: OrderCustomerService (Uyên)
    /// - Sản phẩm: ProductService (Kiên)
    /// - Đơn hàng: ApiOrderService (Thư - Task T16, gọi Web API /api/orders)
    /// </summary>
    public static class OrderServices
    {
        public static ICustomerService Customers { get; set; } = new OrderCustomerService();
        public static IProductService Products { get; set; } = new ProductService();
        public static IOrderService Orders { get; set; } = new ApiOrderService();
    }
}
