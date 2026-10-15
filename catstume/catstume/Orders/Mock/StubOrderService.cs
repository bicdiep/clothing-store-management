using System.Diagnostics;
using catstume.Orders.Models;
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
    }
}
