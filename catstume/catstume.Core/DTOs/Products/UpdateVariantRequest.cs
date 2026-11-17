namespace catstume.Core.DTOs.Products
{
    public class UpdateVariantRequest
    {
        public string Sku { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
    }
}
