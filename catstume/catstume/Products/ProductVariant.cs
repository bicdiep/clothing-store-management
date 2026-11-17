using Microsoft.UI.Xaml;

namespace catstume.Products
{
    /// <summary>Kết quả xóa biến thể, dùng để phân biệt xóa được, không tồn tại hoặc đang được tham chiếu.</summary>
    public enum VariantDeleteResult
    {
        /// <summary>Biến thể đã được xóa khỏi cơ sở dữ liệu.</summary>
        Deleted,
        /// <summary>Không tìm thấy biến thể thuộc sản phẩm được chỉ định.</summary>
        NotFound,
        /// <summary>Biến thể có dữ liệu giao dịch tham chiếu nên được giữ lại.</summary>
        InUse
    }

    /// <summary>
    /// Một tổ hợp size/màu thuộc sản phẩm; tồn kho được lưu riêng cho biến thể.
    /// </summary>
    public sealed class ProductVariant
    {
        /// <summary>Mã định danh của biến thể; bằng 0 trước khi tạo mới.</summary>
        public int VariantId { get; set; }
        /// <summary>Mã sản phẩm mà biến thể thuộc về.</summary>
        public int ProductId { get; set; }
        /// <summary>Mã SKU duy nhất dùng để nhận diện biến thể khi bán và quản lý kho.</summary>
        public string Sku { get; set; } = string.Empty;
        /// <summary>Kích cỡ của biến thể.</summary>
        public string Size { get; set; } = string.Empty;
        /// <summary>Màu sắc của biến thể.</summary>
        public string Color { get; set; } = string.Empty;
        /// <summary>Tồn hiện tại; form thông tin biến thể không được dùng để thay đổi giá trị này.</summary>
        public int StockQuantity { get; set; }
        /// <summary>Hiển thị nút Sửa/Xóa biến thể theo vai trò hiện tại (Admin, Manager).</summary>
        public Visibility ManageActionsVisibility { get; set; } = Visibility.Visible;
    }
}
