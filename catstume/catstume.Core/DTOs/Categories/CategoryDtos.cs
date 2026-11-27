using System.ComponentModel.DataAnnotations;

namespace catstume.Core.DTOs.Categories
{
    /// <summary>
    /// DTO đại diện cho một danh mục trả về Client.
    /// </summary>
    public class CategoryDto
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public int ProductCount { get; set; }
    }

    /// <summary>
    /// Request DTO khi thêm danh mục mới.
    /// </summary>
    public class CreateCategoryRequest
    {
        [Required(ErrorMessage = "Tên danh mục không được để trống.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên danh mục phải có từ 2 đến 100 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Mô tả không vượt quá 500 ký tự.")]
        public string? Description { get; set; }
    }

    /// <summary>
    /// Request DTO khi cập nhật danh mục.
    /// </summary>
    public class UpdateCategoryRequest
    {
        [Required(ErrorMessage = "Tên danh mục không được để trống.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Tên danh mục phải có từ 2 đến 100 ký tự.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "Mô tả không vượt quá 500 ký tự.")]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
