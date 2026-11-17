using System;
using catstume.Orders.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace catstume.Products
{
    /// <summary>Adapter hiển thị sản phẩm trong danh sách WinUI.</summary>
    public sealed class ProductListItem
    {
        /// <summary>Tạo dữ liệu trình bày từ sản phẩm, gồm nhãn, trạng thái, ảnh hợp lệ và quyền hiển thị thao tác.</summary>
        /// <param name="product">Sản phẩm nguồn lấy từ service.</param>
        /// <param name="canEdit">Cho phép hiện nút Sửa sản phẩm (Admin, Manager).</param>
        /// <param name="canToggleStatus">Cho phép hiện nút Đổi tình trạng mở/ngưng bán (Admin, Manager, Warehouse).</param>
        public ProductListItem(Product product, bool canEdit = true, bool canToggleStatus = true)
        {
            Product = product;
            ProductName = $"{product.Name} · #{product.ProductId}";
            PriceText = Money.Format(product.Price);
            StatusText = product.IsActive ? "Đang bán" : "Ngưng bán";
            StatusActionText = product.IsActive ? "Ngưng bán" : "Mở bán lại";
            EditVisibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
            ToggleStatusVisibility = canToggleStatus ? Visibility.Visible : Visibility.Collapsed;
            ActionsVisibility = (canEdit || canToggleStatus) ? Visibility.Visible : Visibility.Collapsed;

            if (Uri.TryCreate(product.ImageUrl, UriKind.Absolute, out Uri? imageUri) &&
                (imageUri.Scheme == Uri.UriSchemeHttp || imageUri.Scheme == Uri.UriSchemeHttps))
            {
                ImageSource = new BitmapImage(imageUri);
            }
        }

        /// <summary>Sản phẩm gốc mà dòng giao diện đại diện.</summary>
        public Product Product { get; }
        /// <summary>Tên sản phẩm kèm mã để phân biệt các sản phẩm trùng tên.</summary>
        public string ProductName { get; }
        /// <summary>Giá bán đã định dạng theo quy ước tiền tệ của ứng dụng.</summary>
        public string PriceText { get; }
        /// <summary>Nhãn trạng thái hiện tại: đang bán hoặc ngưng bán.</summary>
        public string StatusText { get; }
        /// <summary>Nhãn hành động đảo ngược trạng thái hiện tại.</summary>
        public string StatusActionText { get; }
        /// <summary>Ảnh từ URL hợp lệ; null nếu sản phẩm không có URL http/https phù hợp.</summary>
        public ImageSource? ImageSource { get; }
        /// <summary>Hiện ảnh khi đã tạo được nguồn ảnh.</summary>
        public Visibility ImageVisibility => ImageSource == null ? Visibility.Collapsed : Visibility.Visible;
        /// <summary>Hiện giao diện thay thế khi không có ảnh.</summary>
        public Visibility ImageFallbackVisibility => ImageSource == null ? Visibility.Visible : Visibility.Collapsed;
        /// <summary>Hiển thị nút Sửa theo vai trò hiện tại.</summary>
        public Visibility EditVisibility { get; }
        /// <summary>Hiển thị nút Mở/Ngưng bán theo vai trò hiện tại.</summary>
        public Visibility ToggleStatusVisibility { get; }
        /// <summary>Hiển thị cụm nút hành động khi có ít nhất một quyền thao tác.</summary>
        public Visibility ActionsVisibility { get; }
    }
}
