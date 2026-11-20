using Microsoft.UI.Xaml;

namespace catstume.Products
{
    /// <summary>Dữ liệu một biến thể trong màn hình quản lý tồn kho.</summary>
    public sealed class InventoryItem
    {
        /// <summary>Mã định danh duy nhất của biến thể trong cơ sở dữ liệu.</summary>
        public int VariantId { get; set; }
        /// <summary>Mã sản phẩm sở hữu biến thể này.</summary>
        public int ProductId { get; set; }
        /// <summary>Tên sản phẩm dùng để nhận biết biến thể trong danh sách tồn kho.</summary>
        public string ProductName { get; set; } = string.Empty;
        /// <summary>Mã SKU được gán riêng cho biến thể.</summary>
        public string Sku { get; set; } = string.Empty;
        /// <summary>Kích cỡ của biến thể, ví dụ S, M hoặc 38.</summary>
        public string Size { get; set; } = string.Empty;
        /// <summary>Màu sắc của biến thể.</summary>
        public string Color { get; set; } = string.Empty;
        /// <summary>Số lượng hiện có trong kho tại thời điểm truy vấn.</summary>
        public int StockQuantity { get; set; }
        /// <summary>Chuỗi gộp tên, size, màu và SKU để hiển thị hoặc tìm kiếm.</summary>
        public string DisplayName => $"{ProductName} · {Size} / {Color} · {Sku}";
        /// <summary>Hiển thị nút Nhập hàng/Điều chỉnh theo vai trò hiện tại (Admin, Manager, Warehouse).</summary>
        public Visibility ManageActionsVisibility { get; set; } = Visibility.Visible;
    }
}
