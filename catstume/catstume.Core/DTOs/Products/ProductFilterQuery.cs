namespace catstume.Core.DTOs.Products
{
    public class ProductFilterQuery
    {
        public string? Keyword { get; set; }
        public int? CategoryId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? Size { get; set; }
        public string? Color { get; set; }
        public bool? IsActive { get; set; }
    }
}
