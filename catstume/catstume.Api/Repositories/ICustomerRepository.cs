using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using catstume.Core.DTOs.Customers;

namespace catstume.Api.Repositories
{
    public interface ICustomerRepository
    {
        Task<List<CustomerDto>> SearchAsync(string? keyword, bool? isActive, int? limit, CancellationToken ct = default);
        Task<CustomerDto?> GetByIdAsync(int id, CancellationToken ct = default);
        /// <summary>Thêm khách, trả về dòng vừa tạo.</summary>
        Task<CustomerDto> InsertAsync(CustomerDto customer, CancellationToken ct = default);
        /// <summary>Sửa khách, trả về dòng sau khi sửa; null nếu không có khách với mã này.</summary>
        Task<CustomerDto?> UpdateAsync(CustomerDto customer, CancellationToken ct = default);
        /// <summary>true = đã xóa hẳn (chưa có đơn); false = chuyển ngưng (đã có đơn); null = không tìm thấy.</summary>
        Task<bool?> DeleteOrDeactivateAsync(int id, CancellationToken ct = default);
        Task<bool> ExistsAsync(int id, CancellationToken ct = default);
        /// <summary>createdBy = null: mọi đơn (Admin/Manager); có giá trị: chỉ đơn do người đó lập (Sales).</summary>
        Task<List<CustomerOrderDto>> GetOrdersAsync(int customerId, Guid? createdBy, CancellationToken ct = default);
        /// <summary>createdBy = null: mọi đơn (Admin/Manager); có giá trị: chỉ đơn do người đó lập (Sales).</summary>
        Task<CustomerSpendingDto> GetSpendingAsync(int customerId, Guid? createdBy, CancellationToken ct = default);
    }
}
