using System;
using System.Collections.Generic;
using catstume.Orders.Models;

namespace catstume.Orders.Services
{
    /// <summary>Dịch vụ quản lý đơn hàng: tạo đơn, tìm kiếm, lọc theo ngày/trạng thái/khách hàng, cập nhật và hủy đơn.</summary>
    public interface IOrderService
    {
        int CreateOrder(OrderDraft draft);   // trả về mã đơn mới
        List<OrderSummary> SearchOrders(string keyword, string status, DateTime? fromDate = null, DateTime? toDate = null);

        /// <summary>
        /// Chi tiết một đơn (thông tin chung, nhân viên lập đơn và các dòng) lấy trong một lần gọi,
        /// dùng cho màn hình Chi tiết và Xuất hóa đơn (U14).
        /// </summary>
        OrderDetail GetOrderDetail(int orderId);

        /// <summary>Cập nhật trạng thái đơn hàng theo đúng quy tắc chuyển trạng thái (Task T6).</summary>
        void UpdateOrderStatus(int orderId, string newStatus);

        /// <summary>Hủy đơn hàng, hoàn lại tồn kho trong cùng một transaction (Task T6).</summary>
        void CancelOrder(int orderId, string? cancelReason = null);
    }
}
