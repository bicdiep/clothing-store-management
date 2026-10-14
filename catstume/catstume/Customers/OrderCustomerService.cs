using System.Collections.Generic;
using System.Linq;
using catstume.Orders.Models;
using catstume.Orders.Services;

namespace catstume.Customers
{
    /// <summary>
    /// Bản thật của ICustomerService (U4) cho module Đơn hàng của Thư.
    /// Đọc từ bảng customers qua CustomerRepository, thay cho MockCustomerService.
    /// </summary>
    public class OrderCustomerService : ICustomerService
    {
        // Giới hạn số gợi ý trả về cho ô tìm kiếm
        private const int MaxSuggestions = 20;

        private readonly CustomerRepository _repo = new CustomerRepository();

        /// <summary>Chỉ trả về khách đang hoạt động (is_active = TRUE), theo use case UC01.</summary>
        public List<CustomerInfo> SearchCustomers(string keyword)
        {
            keyword = (keyword ?? "").Trim();
            return _repo.SearchActive(keyword, MaxSuggestions).Select(ToInfo).ToList();
        }

        /// <summary>Trả về cả khách đã ngưng (để xem lại đơn cũ); không có thì trả null.</summary>
        public CustomerInfo? GetCustomerById(int id)
        {
            Customer c = _repo.GetById(id);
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
