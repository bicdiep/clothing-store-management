namespace catstume.Core.DTOs.Products
{
    public class CategoryOptionDto
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string DisplayName => IsActive ? Name : $"{Name} (ngừng hoạt động)";
    }

    public class SetStatusRequest
    {
        public bool IsActive { get; set; }
    }
}
