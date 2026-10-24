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
        /// <summary>Repository thực hiện truy cập PostgreSQL cho module sản phẩm.</summary>
        private readonly ProductRepository _repository;

        /// <summary>Tạo service sử dụng repository sản phẩm PostgreSQL mặc định.</summary>
        public ProductService() : this(new ProductRepository()) { }

        /// <summary>Tạo service với repository được cung cấp, thuận tiện cho thay thế hoặc kiểm thử phụ thuộc.</summary>
        /// <param name="repository">Repository chịu trách nhiệm truy vấn và cập nhật dữ liệu sản phẩm.</param>
        public ProductService(ProductRepository repository)
        {
            _repository = repository;
        }

        /// <summary>Lấy toàn bộ sản phẩm theo thứ tự mới nhất trước.</summary>
        public List<Product> GetAllProducts() => _repository.GetAllProducts();

        /// <summary>Kiểm tra điều kiện lọc hợp lệ rồi tìm sản phẩm khớp các tiêu chí.</summary>
        /// <param name="filter">Từ khóa, danh mục, khoảng giá và trạng thái cần áp dụng.</param>
        /// <returns>Danh sách sản phẩm thỏa tất cả điều kiện lọc.</returns>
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

        /// <summary>Lấy danh mục đang hoạt động để điền vào biểu mẫu sản phẩm.</summary>
        /// <param name="includeCategoryId">Danh mục cần giữ trong danh sách khi sửa sản phẩm dù đã ngưng hoạt động.</param>
        /// <returns>Danh sách lựa chọn danh mục theo tên.</returns>
        public List<CategoryOption> GetCategories(int? includeCategoryId = null) =>
            _repository.GetCategories(includeCategoryId);

        /// <summary>Chuẩn hóa, kiểm tra và lưu sản phẩm; danh sách rỗng nghĩa là thành công.</summary>
        /// <summary>Chuẩn hóa, kiểm tra dữ liệu và tạo mới hoặc cập nhật sản phẩm.</summary>
        /// <param name="product">Thông tin sản phẩm cần lưu; ProductId bằng 0 được hiểu là tạo mới.</param>
        /// <returns>Các lỗi kiểm tra; danh sách rỗng nghĩa là lưu thành công.</returns>
        public List<string> SaveProduct(Product product)
        {
            ProductValidator.Normalize(product);
            List<string> errors = ProductValidator.Validate(product);
            if (errors.Count > 0)
                return errors;

            product.ProductId = _repository.SaveProduct(product);
            return errors;
        }

        /// <summary>Chuyển trạng thái đang bán/ngưng bán mà không xóa dữ liệu sản phẩm.</summary>
        /// <param name="productId">Mã sản phẩm cần đổi trạng thái.</param>
        /// <param name="isActive">True để mở bán, false để ngưng bán.</param>
        /// <returns>True nếu có sản phẩm được cập nhật.</returns>
        public bool SetProductActive(int productId, bool isActive)
        {
            if (productId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(productId));
            return _repository.SetProductActive(productId, isActive);
        }

        /// <summary>Lấy các biến thể thuộc một sản phẩm cùng thông tin và tồn hiện tại.</summary>
        /// <param name="productId">Mã sản phẩm cần tra cứu.</param>
        /// <returns>Danh sách biến thể của sản phẩm.</returns>
        public List<ProductVariant> GetVariants(int productId) =>
            _repository.GetVariants(productId);

        /// <summary>
        /// Thêm/cập nhật SKU, size và màu. Tồn hiện tại được giữ nguyên khi sửa;
        /// biến thể mới bắt đầu từ 0 để mọi thay đổi kho đi qua K6.
        /// </summary>
        /// <summary>Chuẩn hóa và kiểm tra SKU, size, màu trước khi lưu biến thể.</summary>
        /// <param name="variant">Biến thể cần tạo hoặc cập nhật.</param>
        /// <returns>Các lỗi kiểm tra; danh sách rỗng nghĩa là biến thể đã được lưu.</returns>
        public List<string> SaveVariant(ProductVariant variant)
        {
            ProductVariantValidator.Normalize(variant);
            List<string> errors = ProductVariantValidator.Validate(variant);
            if (errors.Count > 0)
                return errors;

            int variantId = _repository.SaveVariant(variant, out string? saveError);
            if (saveError != null)
            {
                errors.Add(saveError);
                return errors;
            }

            variant.VariantId = variantId;
            return errors;
        }

        /// <summary>Xóa biến thể nếu chưa được đơn hàng hoặc lịch sử kho tham chiếu.</summary>
        /// <param name="productId">Mã sản phẩm sở hữu biến thể.</param>
        /// <param name="variantId">Mã biến thể cần xóa.</param>
        /// <returns>Kết quả cho biết đã xóa, không tìm thấy hoặc không thể xóa vì đang được dùng.</returns>
        public VariantDeleteResult DeleteVariant(int productId, int variantId)
        {
            if (productId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(productId));
            if (variantId <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(variantId));
            return _repository.DeleteVariant(productId, variantId);
        }

        /// <summary>Tìm biến thể theo tên sản phẩm, SKU, size hoặc màu để phục vụ quản lý tồn.</summary>
        /// <param name="keyword">Từ khóa tìm kiếm; chuỗi rỗng trả về mọi biến thể.</param>
        /// <returns>Các dòng tồn kho khớp từ khóa.</returns>
        public List<InventoryItem> GetInventoryItems(string keyword = "") =>
            _repository.GetInventoryItems(keyword);

        /// <summary>Lấy các biến thể đang bán có tồn thấp hơn ngưỡng cảnh báo.</summary>
        /// <param name="threshold">Mức tồn tối thiểu; chỉ các biến thể có tồn nhỏ hơn mức này được trả về.</param>
        /// <returns>Danh sách biến thể đang bán cần chú ý vì tồn thấp.</returns>
        public List<InventoryItem> GetLowStockItems(int threshold)
        {
            if (threshold < 0)
                throw new System.ArgumentOutOfRangeException(nameof(threshold), "Ngưỡng tồn không được âm.");
            return _repository.GetLowStockItems(threshold);
        }

        /// <summary>Lấy lịch sử biến động kho mới nhất, tùy chọn giới hạn theo biến thể.</summary>
        /// <param name="variantId">Mã biến thể cần lọc; null trả về lịch sử của mọi biến thể.</param>
        /// <param name="limit">Số bản ghi tối đa cần đọc, trong khoảng từ 1 đến 500.</param>
        /// <returns>Các biến động kho mới nhất trước.</returns>
        public List<StockMovement> GetStockMovements(int? variantId = null, int limit = 100) =>
            _repository.GetStockMovements(variantId, limit);

        /// <summary>Cộng số lượng nhập vào tồn kho và ghi một bản lịch sử nhập hàng.</summary>
        /// <param name="variantId">Mã biến thể được nhập.</param>
        /// <param name="quantity">Số lượng nguyên dương cần nhập.</param>
        /// <param name="note">Ghi chú tùy chọn cho lần nhập.</param>
        /// <returns>Tồn kho mới sau khi nhập.</returns>
        public int ReceiveStock(int variantId, int quantity, string? note) =>
            _repository.ReceiveStock(variantId, quantity, note);

        /// <summary>Đặt tồn kho theo số đếm thực tế và ghi phần chênh lệch vào lịch sử.</summary>
        /// <param name="variantId">Mã biến thể cần kiểm kê.</param>
        /// <param name="targetStock">Số lượng thực tế sau kiểm kê, không âm.</param>
        /// <param name="note">Ghi chú tùy chọn giải thích việc điều chỉnh.</param>
        /// <returns>Tồn kho sau khi điều chỉnh.</returns>
        public int AdjustStock(int variantId, int targetStock, string? note) =>
            _repository.AdjustStock(variantId, targetStock, note);

        /// <summary>Tìm biến thể phục vụ chọn hàng khi tạo đơn.</summary>
        /// <param name="keyword">Từ khóa tìm theo tên sản phẩm, SKU, size hoặc màu.</param>
        /// <returns>Các biến thể phù hợp, bao gồm trạng thái bán hiện tại.</returns>
        public List<VariantInfo> SearchVariants(string keyword) =>
            _repository.SearchVariants(keyword);

        /// <summary>Lấy thông tin hiện tại của một biến thể theo mã.</summary>
        /// <param name="variantId">Mã biến thể cần tra cứu.</param>
        /// <returns>Thông tin biến thể hoặc null nếu mã không tồn tại.</returns>
        public VariantInfo? GetVariant(int variantId) =>
            _repository.GetVariant(variantId);

        /// <summary>Trừ tồn và ghi lịch sử bán trong connection/transaction do luồng tạo đơn sở hữu.</summary>
        /// <param name="connection">Connection đang mở của transaction tạo đơn.</param>
        /// <param name="transaction">Transaction cần bao gồm cả thay đổi tồn và dữ liệu đơn hàng.</param>
        /// <param name="variantId">Mã biến thể cần xuất kho.</param>
        /// <param name="quantity">Số lượng nguyên dương cần trừ.</param>
        /// <param name="orderId">Mã đơn hàng liên quan.</param>
        /// <returns>Số lượng còn lại sau khi trừ.</returns>
        public int DeductStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId) =>
            _repository.DeductStock(connection, transaction, variantId, quantity, orderId);

        /// <summary>Hoàn tồn và ghi lịch sử hủy đơn trong transaction do luồng hủy đơn sở hữu.</summary>
        /// <param name="connection">Connection đang mở của transaction hủy đơn.</param>
        /// <param name="transaction">Transaction cần bao gồm cả thay đổi tồn và cập nhật đơn hàng.</param>
        /// <param name="variantId">Mã biến thể cần hoàn kho.</param>
        /// <param name="quantity">Số lượng nguyên dương cần hoàn.</param>
        /// <param name="orderId">Mã đơn hàng được hoàn tồn.</param>
        /// <returns>Số lượng còn lại sau khi hoàn.</returns>
        public int RestoreStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId) =>
            _repository.RestoreStock(connection, transaction, variantId, quantity, orderId);
    }
}
