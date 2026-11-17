using System.Collections.Generic;
using System.Linq;
using catstume.Orders.Models;
using catstume.Orders.Services;

namespace catstume.Customers
{
    /// <summary>
    /// Bản thật của ICustomerService cho module Đơn hàng. Lấy dữ liệu qua Web API (CustomerService),
    /// không còn đọc DB trực tiếp. Giao diện Đơn hàng luôn gọi trong Task.Run nên chờ đồng bộ ở đây không chặn UI.
    /// </summary>
    public class OrderCustomerService : ICustomerService
    {
        // Giới hạn số gợi ý trả về cho ô tìm kiếm
        private const int MaxSuggestions = 20;

        private readonly CustomerService _service = new CustomerService();

        /// <summary>Chỉ trả về khách đang hoạt động (is_active = TRUE), theo use case UC01.</summary>
        public List<CustomerInfo> SearchCustomers(string keyword)
        {
            return _service.SearchAsync(keyword, isActive: true, limit: MaxSuggestions)
                           .GetAwaiter().GetResult().Select(ToInfo).ToList();
        }

        /// <summary>Trả về cả khách đã ngưng (để xem lại đơn cũ); không có thì trả null.</summary>
        public CustomerInfo? GetCustomerById(int id)
        {
            Customer? c = _service.GetByIdAsync(id).GetAwaiter().GetResult();
            return c == null ? null : ToInfo(c);
        }

        private static CustomerInfo ToInfo(Customer c) => new CustomerInfo
        {
            Id = c.CustomerId,
            FullName = c.FullName,
            Phone = c.Phone
        };
    }
}
