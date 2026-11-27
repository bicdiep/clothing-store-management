using System;
using System.Collections.Generic;
using System.Linq;
using catstume.Core.DTOs.Orders;

namespace catstume.Api.Services
{
    /// <summary>
    /// T19 - Logic tính tiền và chuẩn hóa đầu vào của đơn hàng, tách khỏi database để unit test được.
    /// <see cref="catstume.Api.Repositories.OrderRepository"/> gọi lại các hàm này khi tạo đơn.
    /// </summary>
    public static class OrderPricing
    {
        /// <summary>
        /// Gộp các dòng trùng biến thể (order_items có UNIQUE(order_id, variant_id)) và sắp theo mã biến thể
        /// để khóa dòng cùng thứ tự, tránh deadlock. Số lượng cộng dồn dùng checked: tràn int sẽ ném OverflowException.
        /// </summary>
        public static List<(int VariantId, int Quantity)> MergeLines(IEnumerable<CreateOrderLineRequest> lines)
            => lines
                .GroupBy(l => l.VariantId)
                .Select(g => (VariantId: g.Key, Quantity: checked(g.Sum(x => x.Quantity))))
                .OrderBy(l => l.VariantId)
                .ToList();

        /// <summary>Tổng tiền đơn = tổng (đơn giá × số lượng) của mọi dòng. Đơn giá lấy từ database, không lấy từ client.</summary>
        public static decimal CalculateTotal(IEnumerable<(int Quantity, decimal UnitPrice)> lines)
            => lines.Sum(l => l.UnitPrice * l.Quantity);

        /// <summary>Thành tiền một dòng.</summary>
        public static decimal LineTotal(int quantity, decimal unitPrice) => unitPrice * quantity;

        /// <summary>Chuẩn hóa phương thức thanh toán: rỗng -> Cash; chấp nhận cash/transfer/card không phân biệt hoa thường.</summary>
        public static string NormalizePaymentMethod(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "Cash";
            return value.Trim().ToLowerInvariant() switch
            {
                "cash" => "Cash",
                "transfer" => "Transfer",
                "card" => "Card",
                _ => throw new InvalidOperationException("Phương thức thanh toán không hợp lệ (Cash, Transfer hoặc Card).")
            };
        }
    }
}
