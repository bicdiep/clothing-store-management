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
