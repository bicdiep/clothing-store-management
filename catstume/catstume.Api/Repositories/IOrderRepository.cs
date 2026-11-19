using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using catstume.Core.DTOs.Orders;
using catstume.Core.Enums;

namespace catstume.Api.Repositories
{
    /// <summary>
    /// Truy cập đơn hàng ở phía server (T16). Tham số createdBy: null = xem/sửa mọi đơn (Admin, Manager, Warehouse),
    /// có giá trị = chỉ làm việc với đơn do người đó lập (Sales).
    /// Lỗi nghiệp vụ (hết hàng, sai luật chuyển trạng thái...) ném InvalidOperationException -> 400.
    /// </summary>
    public interface IOrderRepository
    {
        Task<List<OrderSummaryDto>> SearchAsync(string? keyword, string? status, DateTime? fromDate, DateTime? toDate, Guid? createdBy, CancellationToken ct = default);

        Task<OrderDetailDto?> GetByIdAsync(int orderId, Guid? createdBy, CancellationToken ct = default);

        /// <summary>Tạo đơn trong MỘT transaction: lấy giá từ DB, tính tổng, lưu đơn + dòng, trừ tồn kho. Lỗi bất kỳ -> rollback toàn bộ.</summary>
        Task<CreateOrderResponse> CreateAsync(CreateOrderRequest request, Guid createdBy, CancellationToken ct = default);

        /// <summary>Đổi trạng thái theo luật (không gồm Cancelled). Trả false nếu không tìm thấy đơn (hoặc không thuộc phạm vi createdBy).</summary>
        Task<bool> UpdateStatusAsync(int orderId, OrderStatus target, Guid? createdBy, CancellationToken ct = default);

        /// <summary>Hủy đơn và hoàn tồn kho trong cùng transaction (khóa dòng FOR UPDATE). Trả false nếu không tìm thấy đơn.</summary>
        Task<bool> CancelAsync(int orderId, string? reason, CancellationToken ct = default);
    }
}
