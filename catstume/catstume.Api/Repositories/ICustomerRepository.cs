using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Core.DTOs.Customers;

namespace catstume.Api.Repositories
{
    public interface ICustomerRepository
    {
        Task<List<CustomerDto>> SearchAsync(string? keyword, bool? isActive, int? limit);
        Task<CustomerDto?> GetByIdAsync(int id);
        Task<int> InsertAsync(CustomerDto customer);
        /// <summary>Trả false nếu không có khách với mã này.</summary>
        Task<bool> UpdateAsync(CustomerDto customer);
        /// <summary>true = đã xóa hẳn (chưa có đơn); false = chuyển ngưng (đã có đơn); null = không tìm thấy.</summary>
        Task<bool?> DeleteOrDeactivateAsync(int id);
        Task<bool> ExistsAsync(int id);
        Task<List<CustomerOrderDto>> GetOrdersAsync(int customerId);
        Task<CustomerSpendingDto> GetSpendingAsync(int customerId);
    }
}
