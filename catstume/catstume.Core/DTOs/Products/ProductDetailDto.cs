using System.Collections.Generic;

namespace catstume.Core.DTOs.Products
{
    public class ProductDetailDto : ProductDto
    {
        public List<ProductVariantDto> Variants { get; set; } = new();
    }
}
