using System;
using System.Collections.Generic;
using System.Linq;

namespace catstume.Orders.Models
{
    /// <summary>
    /// Một đơn hàng đầy đủ lấy từ MỘT lần gọi GET /api/orders/{id}: thông tin chung + các dòng sản phẩm (U14).
    /// Phần đầu và các dòng cùng một lần đọc nên hóa đơn không bị lệch với đơn
    /// (ví dụ trạng thái đã đổi sau khi danh sách được tải).
    /// </summary>
    public sealed class OrderDetail
    {
        public OrderDetail(OrderSummary order, IReadOnlyList<OrderDetailLine> lines)
        {
            Order = order ?? throw new ArgumentNullException(nameof(order));
            Lines = lines ?? throw new ArgumentNullException(nameof(lines));
        }

        public OrderSummary Order { get; }
        public IReadOnlyList<OrderDetailLine> Lines { get; }

        /// <summary>
        /// Kiểm tra các dòng có khớp với tổng của đơn không (tổng tiền và tổng số lượng do server lưu).
        /// Trả về null nếu khớp, ngược lại trả về câu lỗi để báo người dùng.
        /// </summary>
        public string? FindMismatch()
        {
            if (Lines.Count == 0)
                return $"Đơn hàng #{Order.OrderId} không có dòng sản phẩm nào.";

            // Kiểm từng dòng trước khi so tổng: dòng sai (SL <= 0, giá âm) có thể bù trừ nhau mà tổng vẫn khớp
            if (Lines.Any(l => l.Quantity <= 0 || l.UnitPrice < 0))
                return $"Đơn hàng #{Order.OrderId} có dòng sản phẩm chứa số lượng hoặc đơn giá không hợp lệ.";

            decimal linesTotal = Lines.Sum(l => l.LineTotal);
            if (linesTotal != Order.TotalAmount)
                return $"Tổng tiền các dòng ({Money.Format(linesTotal)}) không khớp tổng đơn #{Order.OrderId} ({Money.Format(Order.TotalAmount)}).";

            int linesQuantity = Lines.Sum(l => l.Quantity);
            if (linesQuantity != Order.ItemCount)
                return $"Số lượng các dòng ({linesQuantity}) không khớp số sản phẩm của đơn #{Order.OrderId} ({Order.ItemCount}).";

            return null;
        }
    }
}
