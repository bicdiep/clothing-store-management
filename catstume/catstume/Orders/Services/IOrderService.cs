using catstume.Orders.Models;
using System.Collections.Generic;

namespace catstume.Orders.Services
{
    /// <summary>T5 sẽ viết bản thật: kiểm tra tồn, lưu đơn + trừ tồn trong một transaction.</summary>
    public interface IOrderService
    {
        int CreateOrder(OrderDraft draft);   // trả về mã đơn mới
        List<OrderSummary> SearchOrders(string keyword, string status);
        List<OrderDetailLine> GetOrderDetails(int orderId);

        /// <summary>Cập nhật trạng thái đơn hàng theo đúng quy tắc chuyển trạng thái (Task T6).</summary>
        void UpdateOrderStatus(int orderId, string newStatus);

        /// <summary>Hủy đơn hàng, hoàn lại tồn kho trong cùng một transaction (Task T6).</summary>
        void CancelOrder(int orderId, string? cancelReason = null);
    }
}
