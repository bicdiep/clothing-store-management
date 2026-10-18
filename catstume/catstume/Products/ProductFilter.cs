namespace catstume.Products
{
    /// <summary>Điều kiện lọc kết hợp cho danh sách sản phẩm.</summary>
    public sealed class ProductFilter
    {
        /// <summary>Từ khóa khớp một phần với tên sản phẩm; chuỗi rỗng bỏ qua điều kiện này.</summary>
        public string Keyword { get; set; } = string.Empty;
        /// <summary>Mã danh mục cần lọc; null nghĩa là lấy mọi danh mục.</summary>
        public int? CategoryId { get; set; }
        /// <summary>Giá tối thiểu được tính cả giá bằng mức này; null nghĩa là không giới hạn dưới.</summary>
        public decimal? MinimumPrice { get; set; }
        /// <summary>Giá tối đa được tính cả giá bằng mức này; null nghĩa là không giới hạn trên.</summary>
        public decimal? MaximumPrice { get; set; }
        /// <summary>Trạng thái bán cần lọc; true là đang bán, false là ngưng bán, null là cả hai.</summary>
        public bool? IsActive { get; set; }
    }
}
