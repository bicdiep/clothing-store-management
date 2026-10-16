using System;
using System.Collections.Generic;
using Npgsql;
using catstume.Core;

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

    /// <summary>Truy vấn lịch sử mua của khách (chỉ đọc).</summary>
    public class CustomerHistoryRepository
    {
        public List<CustomerOrder> GetOrders(int customerId)
        {
            var list = new List<CustomerOrder>();
            using var conn = Database.CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                @"SELECT o.order_id, o.order_date, o.status, o.payment_method, o.total_amount, o.note,
                         COALESCE((SELECT SUM(i.quantity) FROM order_items i WHERE i.order_id = o.order_id), 0)
                  FROM orders o
                  WHERE o.customer_id = @id
                  ORDER BY o.order_date DESC, o.order_id DESC", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new CustomerOrder
                {
                    OrderId = r.GetInt32(0),
                    OrderDate = r.GetDateTime(1),
                    Status = r.GetString(2),
                    PaymentMethod = r.GetString(3),
                    TotalAmount = r.GetDecimal(4),
                    Note = r.IsDBNull(5) ? "" : r.GetString(5),
                    ItemCount = Convert.ToInt32(r.GetValue(6))
                });
            }
            return list;
        }

        public CustomerSpending GetSpending(int customerId)
        {
            using var conn = Database.CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                @"SELECT COALESCE(SUM(total_amount) FILTER (WHERE status <> 'Cancelled'), 0),
                         COUNT(*) FILTER (WHERE status <> 'Cancelled'),
                         COUNT(*) FILTER (WHERE status = 'Cancelled'),
                         MAX(order_date) FILTER (WHERE status <> 'Cancelled')
                  FROM orders WHERE customer_id = @id", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            using var r = cmd.ExecuteReader();
            r.Read();
            return new CustomerSpending
            {
                TotalSpent = r.GetDecimal(0),
                ValidOrderCount = Convert.ToInt32(r.GetValue(1)),
                CancelledOrderCount = Convert.ToInt32(r.GetValue(2)),
                LastOrderDate = r.IsDBNull(3) ? null : r.GetDateTime(3)
            };
        }
    }

    /// <summary>Nghiệp vụ lịch sử mua + tổng chi tiêu. Giao diện chỉ gọi lớp này.</summary>
    public class CustomerHistoryService
    {
        private readonly CustomerHistoryRepository _repo = new CustomerHistoryRepository();

        /// <summary>Danh sách đơn của một khách, mới nhất trước (gồm cả đơn hủy).</summary>
        public List<CustomerOrder> GetOrders(int customerId) => _repo.GetOrders(customerId);

        /// <summary>Tổng tiền đã chi, không tính đơn hủy.</summary>
        public CustomerSpending GetSpending(int customerId) => _repo.GetSpending(customerId);
    }
}
