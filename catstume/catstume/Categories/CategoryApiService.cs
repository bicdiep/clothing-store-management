using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Core.DTOs.Categories;
using catstume.Services;

namespace catstume.Categories
{
    /// <summary>
    /// Service giao tiếp với Web API Categories dành cho WinUI Client.
    /// Giúp tách biệt hoàn toàn Client khỏi kết nối cơ sở dữ liệu trực tiếp.
    /// </summary>
    public class CategoryApiService
    {
        private readonly IApiClient _apiClient;

        public CategoryApiService(IApiClient? apiClient = null)
        {
            _apiClient = apiClient ?? ApiClient.Instance;
        }

        /// <summary>
        /// Lấy toàn bộ danh mục kèm số lượng sản phẩm liên kết (có hỗ trợ tìm kiếm).
        /// </summary>
        public async Task<List<CategoryDto>> GetAllAsync(string keyword = "")
        {
            string url = string.IsNullOrWhiteSpace(keyword) 
                ? "categories" 
                : $"categories?keyword={Uri.EscapeDataString(keyword.Trim())}";

            var res = await _apiClient.GetAsync<List<CategoryDto>>(url);
            return res ?? new List<CategoryDto>();
        }

        /// <summary>
        /// Lấy thông tin một danh mục theo ID.
        /// </summary>
        public async Task<CategoryDto?> GetByIdAsync(int id)
        {
            return await _apiClient.GetAsync<CategoryDto>($"categories/{id}");
        }

        /// <summary>
        /// Thêm danh mục mới vào hệ thống qua API.
        /// </summary>
        public async Task<CategoryDto?> CreateAsync(CreateCategoryRequest request)
        {
            return await _apiClient.PostAsync<CreateCategoryRequest, CategoryDto>("categories", request);
        }

        /// <summary>
        /// Cập nhật thông tin danh mục qua API.
        /// </summary>
        public async Task UpdateAsync(int id, UpdateCategoryRequest request)
        {
            await _apiClient.PutAsync($"categories/{id}", request);
        }

        /// <summary>
        /// Xóa một danh mục khỏi hệ thống qua API.
        /// </summary>
        public async Task DeleteAsync(int id)
        {
            await _apiClient.DeleteAsync($"categories/{id}");
        }
    }
}
