using System.Collections.Generic;
using Npgsql;
using catstume.Orders.Models;
using catstume.Orders.Services;

namespace catstume.Products
{
    /// <summary>
    /// Service sản phẩm thật cho các module khác gọi.
    /// Search/Get dùng connection do repository quản lý; các thao tác tồn kho
    /// nhận connection/transaction của luồng tạo hoặc hủy đơn.
    /// </summary>
    public sealed class ProductService : IProductService
    {
        private readonly ProductRepository _repository;

        public ProductService() : this(new ProductRepository()) { }

        public ProductService(ProductRepository repository)
        {
            _repository = repository;
        }

        public List<Product> GetAllProducts() => _repository.GetAllProducts();

        public List<Product> SearchProducts(ProductFilter filter)
        {
            System.ArgumentNullException.ThrowIfNull(filter);
            if (filter.CategoryId is <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(filter.CategoryId));
            if (filter.MinimumPrice is < 0)
                throw new System.ArgumentOutOfRangeException(nameof(filter.MinimumPrice), "Giá tối thiểu không được âm.");
            if (filter.MaximumPrice is < 0)
                throw new System.ArgumentOutOfRangeException(nameof(filter.MaximumPrice), "Giá tối đa không được âm.");
            if (filter.MinimumPrice.HasValue && filter.MaximumPrice.HasValue &&
                filter.MinimumPrice.Value > filter.MaximumPrice.Value)
                throw new System.ArgumentException("Giá tối thiểu không được lớn hơn giá tối đa.", nameof(filter));
            return _repository.SearchProducts(filter);
        }

        public List<CategoryOption> GetCategories(int? includeCategoryId = null) =>
            _repository.GetCategories(includeCategoryId);

        /// <summary>Chuẩn hóa, kiểm tra và lưu sản phẩm; danh sách rỗng nghĩa là thành công.</summary>
        public List<string> SaveProduct(Product product)
        {
            ProductValidator.Normalize(product);
            List<string> errors = ProductValidator.Validate(product);
            if (errors.Count > 0)
                return errors;

            product.ProductId = _repository.SaveProduct(product);
            return errors;
        }

        public bool SetProductActive(int productId, bool isActive)
        {
            if (productId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(productId));
            return _repository.SetProductActive(productId, isActive);
        }

        public List<ProductVariant> GetVariants(int productId) =>
            _repository.GetVariants(productId);

        /// <summary>
        /// Thêm/cập nhật SKU, size và màu. Tồn hiện tại được giữ nguyên khi sửa;
        /// biến thể mới bắt đầu từ 0 để mọi thay đổi kho đi qua K6.
        /// </summary>
        public List<string> SaveVariant(ProductVariant variant)
        {
            ProductVariantValidator.Normalize(variant);
            List<string> errors = ProductVariantValidator.Validate(variant);
            if (errors.Count > 0)
                return errors;

            variant.VariantId = _repository.SaveVariant(variant);
            return errors;
        }

        public VariantDeleteResult DeleteVariant(int productId, int variantId)
        {
            if (productId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(productId));
            if (variantId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(variantId));
            return _repository.DeleteVariant(productId, variantId);
        }

        public List<InventoryItem> GetInventoryItems(string keyword = "") =>
            _repository.GetInventoryItems(keyword);

        /// <summary>API dashboard: biến thể đang bán có tồn thấp hơn threshold.</summary>
        public List<InventoryItem> GetLowStockItems(int threshold)
        {
            if (threshold < 0)
                throw new System.ArgumentOutOfRangeException(nameof(threshold), "Ngưỡng tồn không được âm.");
            return _repository.GetLowStockItems(threshold);
        }

        public List<StockMovement> GetStockMovements(int? variantId = null, int limit = 100) =>
            _repository.GetStockMovements(variantId, limit);

        public int ReceiveStock(int variantId, int quantity, string? note) =>
            _repository.ReceiveStock(variantId, quantity, note);

        public int AdjustStock(int variantId, int targetStock, string? note) =>
            _repository.AdjustStock(variantId, targetStock, note);

        public List<VariantInfo> SearchVariants(string keyword) =>
            _repository.SearchVariants(keyword);

        public VariantInfo? GetVariant(int variantId) =>
            _repository.GetVariant(variantId);

        public int DeductStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId) =>
            _repository.DeductStock(connection, transaction, variantId, quantity, orderId);

        public int RestoreStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId) =>
            _repository.RestoreStock(connection, transaction, variantId, quantity, orderId);
    }
}
