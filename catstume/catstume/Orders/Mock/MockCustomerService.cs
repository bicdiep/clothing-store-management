using System;
using System.Collections.Generic;
using System.Linq;
using catstume.Orders.Models;
using catstume.Orders.Services;

namespace catstume.Orders.Mock
{
    public class MockCustomerService : ICustomerService
    {
        private readonly List<CustomerInfo> _data = new List<CustomerInfo>
        {
            new CustomerInfo { Id = 1, FullName = "Nguyễn Văn An",  Phone = "0901000001" },
            new CustomerInfo { Id = 2, FullName = "Trần Thị Bình",  Phone = "0901000002" },
            new CustomerInfo { Id = 3, FullName = "Lê Hoàng Cường", Phone = "0901000003" },
            new CustomerInfo { Id = 4, FullName = "Phạm Minh Dũng", Phone = "0912000004" },
            new CustomerInfo { Id = 5, FullName = "Võ Thu Hà",      Phone = "0912000005" }
        };

        public List<CustomerInfo> SearchCustomers(string keyword)
        {
            keyword = (keyword ?? "").Trim();
            return _data.Where(c =>
                c.FullName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                c.Phone.Contains(keyword)).ToList();
        }

        public CustomerInfo GetCustomerById(int id)
        {
            return _data.FirstOrDefault(c => c.Id == id);
        }
    }
}
