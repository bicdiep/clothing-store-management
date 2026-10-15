namespace catstume.Products
{
    /// <summary>Giá trị danh mục dùng trong ComboBox của form sản phẩm.</summary>
    public sealed class CategoryOption
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        public string DisplayName => IsActive ? Name : $"{Name} (ngừng hoạt động)";
    }
}
