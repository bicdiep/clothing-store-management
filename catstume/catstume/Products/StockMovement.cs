using System;

namespace catstume.Products
{
    /// <summary>Một dòng lịch sử thay đổi tồn kho.</summary>
    public sealed class StockMovement
    {
        public int MovementId { get; set; }
        public int VariantId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int ChangeQuantity { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ChangeText => ChangeQuantity > 0 ? $"+{ChangeQuantity}" : ChangeQuantity.ToString();
        public string CreatedAtText => CreatedAt.ToString("dd/MM/yyyy HH:mm");
    }
}
