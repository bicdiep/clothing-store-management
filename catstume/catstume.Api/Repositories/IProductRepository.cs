using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Core.DTOs.Products;

namespace catstume.Api.Repositories
{
    public interface IProductRepository
    {
        Task<List<ProductDto>> GetAllAsync();
        Task<List<ProductDto>> SearchAsync(ProductFilterQuery filter);
        Task<ProductDetailDto?> GetByIdAsync(int id);
        Task<ProductDto> CreateAsync(CreateProductRequest request);
        Task<ProductDto?> UpdateAsync(int id, UpdateProductRequest request);
        Task<bool> DeleteAsync(int id);
        Task<bool> SetActiveAsync(int id, bool isActive);
        Task<List<CategoryOptionDto>> GetCategoriesAsync(int? includeCategoryId = null);
    }
}
