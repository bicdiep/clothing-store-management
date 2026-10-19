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

        public string CustomerDisplay => string.IsNullOrWhiteSpace(CustomerName)
            ? "Khách vãng lai"
            : CustomerName + (string.IsNullOrWhiteSpace(CustomerPhone) ? string.Empty : " · " + CustomerPhone);
    }
}
