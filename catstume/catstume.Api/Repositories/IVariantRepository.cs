using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Core.DTOs.Products;
using catstume.Core.Enums;

namespace catstume.Api.Repositories
{
    public interface IVariantRepository
    {
        Task<List<ProductVariantDto>> GetByProductIdAsync(int productId);
        Task<ProductVariantDto?> GetByIdAsync(int variantId);
        Task<ProductVariantDto> CreateAsync(int productId, CreateVariantRequest request);
        Task<ProductVariantDto?> UpdateAsync(int productId, int variantId, UpdateVariantRequest request);
        Task<VariantDeleteResult> DeleteAsync(int productId, int variantId);
    }
}
