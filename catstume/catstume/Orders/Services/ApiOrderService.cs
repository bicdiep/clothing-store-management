using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core.DTOs.Orders;
using catstume.Orders.Models;
using catstume.Services;

namespace catstume.Orders.Services
{
    /// <summary>
    /// Bản thật của IOrderService (T16): gọi Web API /api/orders qua ApiClient, KHÔNG truy cập database trực tiếp.
    /// Server mới là nơi quyết định: tự lấy giá, tự tính tổng, kiểm tồn kho, kiểm quyền, chạy transaction.
    /// Client chỉ kiểm tra sơ bộ (OrderDraft.Validate) để báo lỗi sớm.
    ///
    /// Interface IOrderService là đồng bộ nên mỗi lời gọi được đẩy sang thread pool bằng Task.Run rồi chờ kết quả,
    /// tránh deadlock nếu lỡ bị gọi trực tiếp từ UI thread (giao diện vẫn nên gọi trong Task.Run để không đơ lúc chờ mạng).
    /// Lỗi 400/404/409 từ server được đổi thành InvalidOperationException(detail) để giao diện hiện đúng câu thông báo;
    /// lỗi 401/403/mất mạng/500 giữ nguyên ApiException.
    /// </summary>
    public class ApiOrderService : IOrderService
    {
        private readonly IApiClient _api;

        public ApiOrderService(IApiClient? api = null)
        {
            _api = api ?? ApiClient.Instance;
        }

        public int CreateOrder(OrderDraft draft)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));

            string? error = draft.Validate();
            if (error != null) throw new InvalidOperationException(error);

            // Chỉ gửi mã biến thể + số lượng. Giá, tổng tiền và người tạo do server tự xác định.
            var request = new CreateOrderRequest
            {
                CustomerId = draft.CustomerId,
                PaymentMethod = draft.PaymentMethod switch
                {
                    "Chuyển khoản" => "Transfer",
                    "Thẻ" => "Card",
                    _ => "Cash"
                },
                Note = draft.Note,
                Lines = draft.Lines
                    .Select(l => new CreateOrderLineRequest { VariantId = l.VariantId, Quantity = l.Quantity })
                    .ToList()
            };

            var created = Run(() => _api.PostAsync<CreateOrderRequest, CreateOrderResponse>("orders", request));
            if (created == null || created.OrderId <= 0)
                throw new InvalidOperationException("Máy chủ không trả về mã đơn hàng.");
            return created.OrderId;
        }

        public List<OrderSummary> SearchOrders(string keyword, string status, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = new List<string>();
            if (!string.IsNullOrWhiteSpace(keyword)) query.Add("keyword=" + Uri.EscapeDataString(keyword.Trim()));
            if (!string.IsNullOrWhiteSpace(status)) query.Add("status=" + Uri.EscapeDataString(status.Trim()));
            if (fromDate.HasValue) query.Add("fromDate=" + fromDate.Value.ToString("yyyy-MM-dd"));
            if (toDate.HasValue) query.Add("toDate=" + toDate.Value.ToString("yyyy-MM-dd"));

            string url = query.Count == 0 ? "orders" : "orders?" + string.Join("&", query);
            var list = Run(() => _api.GetAsync<List<OrderSummaryDto>>(url)) ?? new List<OrderSummaryDto>();

            return list.Select(ToSummary).ToList();
        }

        public OrderDetail GetOrderDetail(int orderId)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));

            var detail = Run(() => _api.GetAsync<OrderDetailDto>($"orders/{orderId}"));
            if (detail == null) throw new InvalidOperationException($"Không tìm thấy đơn hàng #{orderId}.");
            if (detail.OrderId != orderId)
                throw new InvalidOperationException($"Máy chủ trả về đơn #{detail.OrderId} thay vì đơn #{orderId}.");

            var lines = (detail.Lines ?? new List<OrderLineDto>()).Select(l => new OrderDetailLine
            {
                ProductName = l.ProductName,
                Sku = l.Sku,
                Size = l.Size,
                Color = l.Color,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList();

            return new OrderDetail(ToSummary(detail), lines);
        }

        private static OrderSummary ToSummary(OrderSummaryDto d) => new OrderSummary
        {
            OrderId = d.OrderId,
            OrderDate = d.OrderDate,
            CustomerName = d.CustomerName,
            CustomerPhone = d.CustomerPhone,
            Status = d.Status,
            PaymentMethod = d.PaymentMethod,
            TotalAmount = d.TotalAmount,
            ItemCount = d.ItemCount,
            Note = d.Note,
            CreatedByName = d.CreatedByName,
            CreatedByUsername = d.CreatedByUsername
        };

        public void UpdateOrderStatus(int orderId, string newStatus)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));
            if (string.IsNullOrWhiteSpace(newStatus)) throw new ArgumentException("Trạng thái mới không hợp lệ.", nameof(newStatus));

            // Hủy đơn là endpoint riêng (chỉ Admin, Manager) vì phải hoàn tồn kho
            if (string.Equals(newStatus, OrderStatusHelper.Cancelled, StringComparison.OrdinalIgnoreCase))
            {
                CancelOrder(orderId, "Hủy đơn hàng");
                return;
            }

            Run(() => _api.PutAsync($"orders/{orderId}/status", new UpdateOrderStatusRequest { Status = newStatus }));
        }

        public void CancelOrder(int orderId, string? cancelReason = null)
        {
            if (orderId <= 0) throw new ArgumentOutOfRangeException(nameof(orderId));

            Run(() => _api.PostAsync($"orders/{orderId}/cancel", new CancelOrderRequest { Reason = cancelReason }));
        }

        private static T Run<T>(Func<Task<T>> action)
        {
            try
            {
                return Task.Run(action).GetAwaiter().GetResult();
            }
            catch (ApiException ex) when (ex.StatusCode is 400 or 404 or 409)
            {
                throw new InvalidOperationException(ex.Detail, ex);
            }
        }

        private static void Run(Func<Task> action)
        {
            try
            {
                Task.Run(action).GetAwaiter().GetResult();
            }
            catch (ApiException ex) when (ex.StatusCode is 400 or 404 or 409)
            {
                throw new InvalidOperationException(ex.Detail, ex);
            }
        }
    }
}
