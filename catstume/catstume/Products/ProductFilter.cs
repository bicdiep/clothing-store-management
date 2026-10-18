namespace catstume.Products
{
    /// <summary>Điều kiện lọc kết hợp cho danh sách sản phẩm.</summary>
    public sealed class ProductFilter
    {
        public string Keyword { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public decimal? MinimumPrice { get; set; }
        public decimal? MaximumPrice { get; set; }
        public bool? IsActive { get; set; }
    }
}
