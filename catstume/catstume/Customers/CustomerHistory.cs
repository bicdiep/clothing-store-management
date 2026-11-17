using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core.DTOs.Customers;
using catstume.Services;

namespace catstume.Customers
{
    /// <summary>Một đơn hàng trong lịch sử mua của khách.</summary>
    public class CustomerOrder
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = "";
        public string PaymentMethod { get; set; } = "";
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
        public string Note { get; set; } = "";
    }

    /// <summary>Tổng hợp chi tiêu của khách. TotalSpent không tính đơn Cancelled.</summary>
    public class CustomerSpending
    {
        public decimal TotalSpent { get; set; }
        public int ValidOrderCount { get; set; }
        public int CancelledOrderCount { get; set; }
        public DateTime? LastOrderDate { get; set; }
    }

    /// <summary>Lịch sử mua + tổng chi tiêu của khách, lấy qua Web API (/api/customers/{id}/orders, /spending).</summary>
    public class CustomerHistoryService
    {
        private readonly IApiClient _api;

        public CustomerHistoryService(IApiClient? api = null)
        {
            _api = api ?? ApiClient.Instance;
        }

        /// <summary>Danh sách đơn của một khách, mới nhất trước (gồm cả đơn hủy).</summary>
        public async Task<List<CustomerOrder>> GetOrdersAsync(int customerId)
        {
            var list = await _api.GetAsync<List<CustomerOrderDto>>($"customers/{customerId}/orders");
            return (list ?? new List<CustomerOrderDto>()).Select(o => new CustomerOrder
            {
                OrderId = o.OrderId,
                OrderDate = o.OrderDate,
                Status = o.Status,
                PaymentMethod = o.PaymentMethod,
                TotalAmount = o.TotalAmount,
                ItemCount = o.ItemCount,
                Note = o.Note
            }).ToList();
        }

        /// <summary>Tổng tiền đã chi, không tính đơn hủy.</summary>
        public async Task<CustomerSpending> GetSpendingAsync(int customerId)
        {
            var s = await _api.GetAsync<CustomerSpendingDto>($"customers/{customerId}/spending");
            return new CustomerSpending
            {
                TotalSpent = s?.TotalSpent ?? 0,
                ValidOrderCount = s?.ValidOrderCount ?? 0,
                CancelledOrderCount = s?.CancelledOrderCount ?? 0,
                LastOrderDate = s?.LastOrderDate
            };
        }
    }
}
