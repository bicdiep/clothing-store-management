namespace catstume.Products
{
    /// <summary>Dữ liệu một biến thể trong màn hình quản lý tồn kho.</summary>
    public sealed class InventoryItem
    {
        public int VariantId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public string DisplayName => $"{ProductName} · {Size} / {Color} · {Sku}";
    }
}
