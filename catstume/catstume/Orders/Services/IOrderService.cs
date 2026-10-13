using catstume.Orders.Models;

namespace catstume.Orders.Services
{
    /// <summary>T5 sẽ viết bản thật: kiểm tra tồn, lưu đơn + trừ tồn trong một transaction.</summary>
    public interface IOrderService
    {
        int CreateOrder(OrderDraft draft);   // trả về mã đơn mới
    }
}
