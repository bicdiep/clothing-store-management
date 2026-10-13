using System.Collections.Generic;
using catstume.Orders.Models;

namespace catstume.Orders.Services
{
    /// <summary>Uyên cung cấp bản thật (U4).</summary>
    public interface ICustomerService
    {
        List<CustomerInfo> SearchCustomers(string keyword);   // theo tên hoặc SĐT
        CustomerInfo? GetCustomerById(int id);
    }
}
