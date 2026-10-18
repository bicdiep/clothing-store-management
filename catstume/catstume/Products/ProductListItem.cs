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
        /// <summary>Tạo dữ liệu trình bày từ sản phẩm, gồm nhãn, trạng thái và ảnh hợp lệ nếu có.</summary>
        /// <param name="product">Sản phẩm nguồn lấy từ service.</param>
        public ProductListItem(Product product)
        {
            Product = product;
            ProductName = $"{product.Name} · #{product.ProductId}";
            PriceText = Money.Format(product.Price);
            StatusText = product.IsActive ? "Đang bán" : "Ngưng bán";
            StatusActionText = product.IsActive ? "Ngưng bán" : "Mở bán lại";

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
    }
}
