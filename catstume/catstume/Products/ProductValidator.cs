using System;
using System.Collections.Generic;

namespace catstume.Products
{
    public static class ProductValidator
    {
        public static void Normalize(Product product)
        {
            product.Name = (product.Name ?? string.Empty).Trim();
            product.Brand = string.IsNullOrWhiteSpace(product.Brand) ? null : product.Brand.Trim();
            product.Description = string.IsNullOrWhiteSpace(product.Description)
                ? null
                : product.Description.Trim();
            product.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl)
                ? null
                : product.ImageUrl.Trim();
        }

        public static List<string> Validate(Product product)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(product.Name))
                errors.Add("Tên sản phẩm không được để trống.");
            else if (product.Name.Length > 200)
                errors.Add("Tên sản phẩm tối đa 200 ký tự.");

            if (product.Brand != null && product.Brand.Length > 100)
                errors.Add("Thương hiệu tối đa 100 ký tự.");

            if (product.Description != null && product.Description.Length > 1000)
                errors.Add("Mô tả tối đa 1000 ký tự.");

            if (product.Price <= 0)
                errors.Add("Giá bán phải lớn hơn 0.");
            else if (decimal.Truncate(product.Price) != product.Price)
                errors.Add("Giá bán phải là số nguyên VND.");

            if (product.CategoryId <= 0)
                errors.Add("Hãy chọn danh mục sản phẩm.");

            if (product.ImageUrl != null && product.ImageUrl.Length > 300)
                errors.Add("Đường dẫn ảnh tối đa 300 ký tự.");
            else if (!string.IsNullOrEmpty(product.ImageUrl) &&
                     (!Uri.TryCreate(product.ImageUrl, UriKind.Absolute, out Uri? imageUri) ||
                      (imageUri.Scheme != Uri.UriSchemeHttp && imageUri.Scheme != Uri.UriSchemeHttps)))
            {
                errors.Add("Đường dẫn ảnh phải là URL bắt đầu bằng http:// hoặc https://.");
            }

            return errors;
        }
    }
}
