using System;

namespace catstume.Products
{
    /// <summary>Một dòng lịch sử thay đổi tồn kho.</summary>
    public sealed class StockMovement
    {
        /// <summary>Mã định danh của bản ghi biến động kho.</summary>
        public int MovementId { get; set; }
        /// <summary>Mã biến thể bị thay đổi tồn kho.</summary>
        public int VariantId { get; set; }
        /// <summary>Tên sản phẩm tại thời điểm hiển thị lịch sử.</summary>
        public string ProductName { get; set; } = string.Empty;
        /// <summary>SKU của biến thể được ghi nhận trong lịch sử.</summary>
        public string Sku { get; set; } = string.Empty;
        /// <summary>Kích cỡ của biến thể được ghi nhận.</summary>
        public string Size { get; set; } = string.Empty;
        /// <summary>Màu sắc của biến thể được ghi nhận.</summary>
        public string Color { get; set; } = string.Empty;
        /// <summary>Số lượng thay đổi có dấu: dương là nhập/hoàn kho, âm là xuất kho.</summary>
        public int ChangeQuantity { get; set; }
        /// <summary>Loại nghiệp vụ tạo ra biến động, ví dụ Import, Adjustment, Sale hoặc CancelOrder.</summary>
        public string Reason { get; set; } = string.Empty;
        /// <summary>Ghi chú tùy chọn do người thao tác cung cấp.</summary>
        public string? Note { get; set; }
        /// <summary>Thời điểm ghi nhận biến động theo dữ liệu cơ sở dữ liệu.</summary>
        public DateTime CreatedAt { get; set; }
        /// <summary>Số lượng có dấu đã định dạng để trình bày dấu cộng rõ ràng khi nhập kho.</summary>
        public string ChangeText => ChangeQuantity > 0 ? $"+{ChangeQuantity}" : ChangeQuantity.ToString();
        /// <summary>Thời điểm tạo đã định dạng theo ngày/tháng/năm và giờ/phút.</summary>
        public string CreatedAtText => CreatedAt.ToString("dd/MM/yyyy HH:mm");
    }
}
