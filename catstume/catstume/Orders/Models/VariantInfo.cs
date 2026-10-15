namespace catstume.Orders.Models
{
    /// <summary>Một biến thể (size + màu) của sản phẩm, do module Sản phẩm (Kiên) cung cấp.</summary>
    public class VariantInfo
    {
        public int Id { get; set; }
        public string ProductName { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public bool IsActive { get; set; }   // false = ngưng bán
        public string? ImageUrl { get; set; }
    }
}
