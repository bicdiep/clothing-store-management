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
