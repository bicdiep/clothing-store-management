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

        public Product Product { get; }
        public string ProductName { get; }
        public string PriceText { get; }
        public string StatusText { get; }
        public string StatusActionText { get; }
        public ImageSource? ImageSource { get; }
        public Visibility ImageVisibility => ImageSource == null ? Visibility.Collapsed : Visibility.Visible;
        public Visibility ImageFallbackVisibility => ImageSource == null ? Visibility.Visible : Visibility.Collapsed;
    }
}
