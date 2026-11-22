using System;

namespace catstume.Orders.Models
{
    public sealed class OrderSummary
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
        public string? Note { get; set; }
        /// <summary>Họ tên nhân viên lập đơn (null với đơn cũ chưa ghi created_by).</summary>
        public string? CreatedByName { get; set; }
        /// <summary>Tên đăng nhập của nhân viên lập đơn; chỉ hiện trong màn hình nội bộ, không in lên hóa đơn.</summary>
        public string? CreatedByUsername { get; set; }

        /// <summary>Tên nhân viên lập đơn để in lên hóa đơn.</summary>
        public string CreatedByDisplay => string.IsNullOrWhiteSpace(CreatedByName)
            ? "Không rõ (đơn cũ)"
            : CreatedByName.Trim();

        public string CustomerDisplay => string.IsNullOrWhiteSpace(CustomerName)
            ? "Khách vãng lai"
            : CustomerName + (string.IsNullOrWhiteSpace(CustomerPhone) ? string.Empty : " · " + CustomerPhone);
    }
}
