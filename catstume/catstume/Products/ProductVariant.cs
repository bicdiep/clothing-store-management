namespace catstume.Products
{
    public enum VariantDeleteResult
    {
        Deleted,
        NotFound,
        InUse
    }

    /// <summary>
    /// Một tổ hợp size/màu thuộc sản phẩm; tồn kho được lưu riêng cho biến thể.
    /// </summary>
    public sealed class ProductVariant
    {
        public int VariantId { get; set; }
        public int ProductId { get; set; }
        public string Sku { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
    }
}
