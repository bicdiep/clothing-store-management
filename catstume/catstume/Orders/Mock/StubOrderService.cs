using System.Diagnostics;
using catstume.Orders.Models;
using System.Collections.Generic;
using catstume.Orders.Services;

namespace catstume.Orders.Mock
{
    /// <summary>Tạm cho T4: chỉ in đơn ra cửa sổ Output. T5 thay bằng bản lưu DB thật.</summary>
    public class StubOrderService : IOrderService
    {
        public int CreateOrder(OrderDraft draft)
        {
            Debug.WriteLine("KH #" + draft.CustomerId + " | " + draft.PaymentMethod + " | Tổng " + draft.Total);
            foreach (var l in draft.Lines)
                Debug.WriteLine("  variant " + l.VariantId + " x" + l.Quantity + " @ " + l.UnitPrice);
            return 0;
        }

        public List<OrderSummary> SearchOrders(string keyword, string status, System.DateTime? fromDate = null, System.DateTime? toDate = null) => new List<OrderSummary>();

        public OrderDetail GetOrderDetail(int orderId) =>
            new OrderDetail(new OrderSummary { OrderId = orderId }, new List<OrderDetailLine>());

        public void UpdateOrderStatus(int orderId, string newStatus)
        {
            Debug.WriteLine($"[StubOrderService] UpdateOrderStatus: orderId={orderId}, newStatus={newStatus}");
        }

        public void CancelOrder(int orderId, string? cancelReason = null)
        {
            Debug.WriteLine($"[StubOrderService] CancelOrder: orderId={orderId}, reason={cancelReason}");
        }
    }
}
