using System.Collections.Generic;
using catstume.Shared;

namespace catstume.Products
{
    /// <summary>Chuẩn hóa và kiểm tra dữ liệu trước khi lưu biến thể.</summary>
    public static class ProductVariantValidator
    {
        /// <summary>Loại bỏ khoảng trắng thừa và chuẩn hóa SKU/size trước khi kiểm tra hoặc lưu.</summary>
        /// <param name="variant">Biến thể cần chuẩn hóa trực tiếp.</param>
        public static void Normalize(ProductVariant variant)
        {
            variant.Sku = (variant.Sku ?? string.Empty).Trim().ToUpperInvariant();
            variant.Size = (variant.Size ?? string.Empty).Trim().ToUpperInvariant();
            variant.Color = (variant.Color ?? string.Empty).Trim();
        }

        /// <summary>Kiểm tra trường bắt buộc, độ dài và các mã/số lượng hợp lệ của biến thể.</summary>
        /// <param name="variant">Dữ liệu biến thể sau khi đã chuẩn hóa.</param>
        /// <returns>Danh sách thông báo lỗi; rỗng nếu dữ liệu hợp lệ.</returns>
        public static List<string> Validate(ProductVariant variant)
        {
            var errors = new List<string>();
            AddError(errors, ValidationHelper.CheckRequired(variant.Sku, "SKU"));
            AddError(errors, ValidationHelper.CheckLength(variant.Sku, "SKU", 1, 40));
            AddError(errors, ValidationHelper.CheckRequired(variant.Size, "Size"));
            AddError(errors, ValidationHelper.CheckLength(variant.Size, "Size", 1, 10));
            AddError(errors, ValidationHelper.CheckRequired(variant.Color, "Màu sắc"));
            AddError(errors, ValidationHelper.CheckLength(variant.Color, "Màu sắc", 1, 30));

            if (variant.ProductId <= 0)
                errors.Add("Sản phẩm không hợp lệ.");
            if (variant.VariantId < 0)
                errors.Add("Mã biến thể không hợp lệ.");
            if (variant.StockQuantity < 0)
                errors.Add("Tồn kho không được âm.");

            return errors;
        }

        /// <summary>Chép thông báo của một kết quả kiểm tra thất bại vào danh sách lỗi tổng.</summary>
        /// <param name="errors">Danh sách lỗi được tích lũy.</param>
        /// <param name="result">Kết quả kiểm tra một trường.</param>
        private static void AddError(List<string> errors, ValidationResult result)
        {
            if (!result.IsValid && result.ErrorMessage != null)
                errors.Add(result.ErrorMessage);
        }
    }
}
