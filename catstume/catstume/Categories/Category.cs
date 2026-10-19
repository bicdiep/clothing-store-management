using System;

namespace catstume.Categories
{
    /// <summary>
    /// Thực thể Danh mục sản phẩm thời trang.
    /// Khớp với bảng categories trong cơ sở dữ liệu PostgreSQL (Supabase).
    /// </summary>
    public class Category
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Số lượng sản phẩm đang thuộc danh mục này.
        /// Dùng để hiển thị badge và phục vụ nghiệp vụ D3 (chặn xóa nếu ProductCount > 0).
        /// </summary>
        public int ProductCount { get; set; } = 0;
    }
}
