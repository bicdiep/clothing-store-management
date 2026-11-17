using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using catstume.Core.DTOs.Inventory;
using catstume.Core.DTOs.Products;
using catstume.Orders.Models;
using catstume.Orders.Services;
using catstume.Services;
using Npgsql;

namespace catstume.Products
{
    /// <summary>
    /// Service sản phẩm và tồn kho cho WinUI 3 (Kiến trúc 3 tầng - Task K12).
    /// Giao tiếp hoàn toàn qua Web API thông qua ApiClient.Instance.
    /// Giữ constructor và fallback cho DeductStock/RestoreStock nhằm tương thích ngược với luồng đơn hàng giữa kỳ.
    /// </summary>
    public sealed class ProductService : IProductService
    {
        private readonly ProductRepository? _fallbackRepository;

        public ProductService() : this(new ProductRepository()) { }

        public ProductService(ProductRepository? repository)
        {
            _fallbackRepository = repository;
        }

        #region Sản phẩm (Products)

        /// <summary>Lấy toàn bộ sản phẩm theo thứ tự mới nhất trước qua API.</summary>
        public List<Product> GetAllProducts() =>
            GetAllProductsAsync().GetAwaiter().GetResult();

        public async Task<List<Product>> GetAllProductsAsync()
        {
            var dtos = await ApiClient.Instance.GetAsync<List<ProductDto>>("products");
            return dtos?.Select(MapToProduct).ToList() ?? new List<Product>();
        }

        /// <summary>Kiểm tra điều kiện lọc hợp lệ rồi tìm sản phẩm khớp các tiêu chí qua API.</summary>
        public List<Product> SearchProducts(ProductFilter filter) =>
            SearchProductsAsync(filter).GetAwaiter().GetResult();

        public async Task<List<Product>> SearchProductsAsync(ProductFilter filter)
        {
            ArgumentNullException.ThrowIfNull(filter);
            if (filter.CategoryId is <= 0)
                throw new ArgumentOutOfRangeException(nameof(filter.CategoryId));
            if (filter.MinimumPrice is < 0)
                throw new ArgumentOutOfRangeException(nameof(filter.MinimumPrice), "Giá tối thiểu không được âm.");
            if (filter.MaximumPrice is < 0)
                throw new ArgumentOutOfRangeException(nameof(filter.MaximumPrice), "Giá tối đa không được âm.");
            if (filter.MinimumPrice.HasValue && filter.MaximumPrice.HasValue &&
                filter.MinimumPrice.Value > filter.MaximumPrice.Value)
                throw new ArgumentException("Giá tối thiểu không được lớn hơn giá tối đa.", nameof(filter));

            var query = new StringBuilder("products?");
            if (!string.IsNullOrWhiteSpace(filter.Keyword))
                query.Append($"keyword={Uri.EscapeDataString(filter.Keyword.Trim())}&");
            if (filter.CategoryId.HasValue)
                query.Append($"categoryId={filter.CategoryId.Value}&");
            if (filter.MinimumPrice.HasValue)
                query.Append($"minPrice={filter.MinimumPrice.Value}&");
            if (filter.MaximumPrice.HasValue)
                query.Append($"maxPrice={filter.MaximumPrice.Value}&");
            if (filter.IsActive.HasValue)
                query.Append($"isActive={filter.IsActive.Value}&");

            string endpoint = query.ToString().TrimEnd('&', '?');
            var dtos = await ApiClient.Instance.GetAsync<List<ProductDto>>(endpoint);
            return dtos?.Select(MapToProduct).ToList() ?? new List<Product>();
        }

        /// <summary>Lấy danh mục đang hoạt động để điền vào biểu mẫu sản phẩm qua API.</summary>
        public List<CategoryOption> GetCategories(int? includeCategoryId = null) =>
            GetCategoriesAsync(includeCategoryId).GetAwaiter().GetResult();

        public async Task<List<CategoryOption>> GetCategoriesAsync(int? includeCategoryId = null)
        {
            string endpoint = includeCategoryId.HasValue
                ? $"products/categories?includeCategoryId={includeCategoryId.Value}"
                : "products/categories";

            try
            {
                var dtos = await ApiClient.Instance.GetAsync<List<CategoryOptionDto>>(endpoint);
                if (dtos != null && dtos.Count > 0)
                {
                    return dtos.Select(d => new CategoryOption
                    {
                        CategoryId = d.CategoryId,
                        Name = d.Name,
                        IsActive = d.IsActive
                    }).ToList();
                }
            }
            catch (ApiException ex) when (ex.StatusCode is 401 or 403)
            {
                throw;
            }
            catch
            {
                // Fallback nếu API categories tạm thời chưa nạp
                if (_fallbackRepository != null)
                {
                    return _fallbackRepository.GetCategories(includeCategoryId);
                }
            }

            return new List<CategoryOption>();
        }

        /// <summary>Chuẩn hóa, kiểm tra và lưu sản phẩm qua API; danh sách rỗng nghĩa là thành công.</summary>
        public List<string> SaveProduct(Product product) =>
            SaveProductAsync(product).GetAwaiter().GetResult();

        public async Task<List<string>> SaveProductAsync(Product product)
        {
            ProductValidator.Normalize(product);
            List<string> errors = ProductValidator.Validate(product);
            if (errors.Count > 0)
                return errors;

            try
            {
                if (product.ProductId == 0)
                {
                    var req = new CreateProductRequest
                    {
                        CategoryId = product.CategoryId,
                        Name = product.Name,
                        Brand = product.Brand,
                        Description = product.Description,
                        Price = product.Price,
                        ImageUrl = product.ImageUrl,
                        IsActive = product.IsActive
                    };

                    var created = await ApiClient.Instance.PostAsync<CreateProductRequest, ProductDto>("products", req);
                    if (created != null)
                    {
                        product.ProductId = created.ProductId;
                    }
                }
                else
                {
                    var req = new UpdateProductRequest
                    {
                        CategoryId = product.CategoryId,
                        Name = product.Name,
                        Brand = product.Brand,
                        Description = product.Description,
                        Price = product.Price,
                        ImageUrl = product.ImageUrl,
                        IsActive = product.IsActive
                    };

                    await ApiClient.Instance.PutAsync<UpdateProductRequest, ProductDto>($"products/{product.ProductId}", req);
                }
                return errors;
            }
            catch (ApiException ex)
            {
                errors.Add(!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message);
                return errors;
            }
            catch (Exception ex)
            {
                errors.Add(ex.Message);
                return errors;
            }
        }

        /// <summary>Chuyển trạng thái đang bán/ngưng bán qua API mà không xóa dữ liệu sản phẩm.</summary>
        public bool SetProductActive(int productId, bool isActive) =>
            SetProductActiveAsync(productId, isActive).GetAwaiter().GetResult();

        public async Task<bool> SetProductActiveAsync(int productId, bool isActive)
        {
            if (productId <= 0)
                throw new ArgumentOutOfRangeException(nameof(productId));

            try
            {
                // Đổi tình trạng sản phẩm luôn đi qua PUT /api/products/{id}/status (InventoryStaff: Admin, Manager, Warehouse)
                await ApiClient.Instance.PutAsync($"products/{productId}/status", new SetStatusRequest { IsActive = isActive });
                return true;
            }
            catch (ApiException ex) when (ex.StatusCode == 404)
            {
                return false;
            }
        }

        #endregion

        #region Biến thể (Variants)

        /// <summary>Lấy các biến thể thuộc một sản phẩm qua API.</summary>
        public List<ProductVariant> GetVariants(int productId) =>
            GetVariantsAsync(productId).GetAwaiter().GetResult();

        public async Task<List<ProductVariant>> GetVariantsAsync(int productId)
        {
            var dtos = await ApiClient.Instance.GetAsync<List<ProductVariantDto>>($"products/{productId}/variants");
            return dtos?.Select(MapToProductVariant).ToList() ?? new List<ProductVariant>();
        }

        /// <summary>Chuẩn hóa và kiểm tra SKU, size, màu trước khi lưu biến thể qua API.</summary>
        public List<string> SaveVariant(ProductVariant variant) =>
            SaveVariantAsync(variant).GetAwaiter().GetResult();

        public async Task<List<string>> SaveVariantAsync(ProductVariant variant)
        {
            ProductVariantValidator.Normalize(variant);
            List<string> errors = ProductVariantValidator.Validate(variant);
            if (errors.Count > 0)
                return errors;

            try
            {
                if (variant.VariantId == 0)
                {
                    var req = new CreateVariantRequest
                    {
                        Sku = variant.Sku,
                        Size = variant.Size,
                        Color = variant.Color
                    };
                    var created = await ApiClient.Instance.PostAsync<CreateVariantRequest, ProductVariantDto>($"products/{variant.ProductId}/variants", req);
                    if (created != null)
                    {
                        variant.VariantId = created.VariantId;
                    }
                }
                else
                {
                    var req = new UpdateVariantRequest
                    {
                        Sku = variant.Sku,
                        Size = variant.Size,
                        Color = variant.Color
                    };
                    await ApiClient.Instance.PutAsync<UpdateVariantRequest, ProductVariantDto>($"products/{variant.ProductId}/variants/{variant.VariantId}", req);
                }
                return errors;
            }
            catch (ApiException ex)
            {
                errors.Add(!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message);
                return errors;
            }
            catch (Exception ex)
            {
                errors.Add(ex.Message);
                return errors;
            }
        }

        /// <summary>Xóa biến thể qua API (chặn nếu đã phát sinh giao dịch hoặc lịch sử kho).</summary>
        public VariantDeleteResult DeleteVariant(int productId, int variantId) =>
            DeleteVariantAsync(productId, variantId).GetAwaiter().GetResult();

        public async Task<VariantDeleteResult> DeleteVariantAsync(int productId, int variantId)
        {
            if (productId <= 0)
                throw new ArgumentOutOfRangeException(nameof(productId));
            if (variantId <= 0)
                throw new ArgumentOutOfRangeException(nameof(variantId));

            try
            {
                await ApiClient.Instance.DeleteAsync($"products/{productId}/variants/{variantId}");
                return VariantDeleteResult.Deleted;
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode is 401 or 403) throw;
                if (ex.StatusCode == 404) return VariantDeleteResult.NotFound;
                if (ex.StatusCode == 400) return VariantDeleteResult.InUse;
                throw;
            }
            catch
            {
                return VariantDeleteResult.InUse;
            }
        }

        #endregion

        #region Tồn kho (Inventory)

        /// <summary>Tìm biến thể phục vụ quản lý tồn qua API.</summary>
        public List<InventoryItem> GetInventoryItems(string keyword = "") =>
            GetInventoryItemsAsync(keyword).GetAwaiter().GetResult();

        public async Task<List<InventoryItem>> GetInventoryItemsAsync(string keyword = "")
        {
            string endpoint = string.IsNullOrWhiteSpace(keyword)
                ? "inventory"
                : $"inventory?keyword={Uri.EscapeDataString(keyword.Trim())}";

            var dtos = await ApiClient.Instance.GetAsync<List<InventoryItemDto>>(endpoint);
            return dtos?.Select(MapToInventoryItem).ToList() ?? new List<InventoryItem>();
        }

        /// <summary>Lấy các biến thể đang bán có tồn thấp hơn ngưỡng cảnh báo qua API.</summary>
        public List<InventoryItem> GetLowStockItems(int threshold) =>
            GetLowStockItemsAsync(threshold).GetAwaiter().GetResult();

        public async Task<List<InventoryItem>> GetLowStockItemsAsync(int threshold)
        {
            if (threshold < 0)
                throw new ArgumentOutOfRangeException(nameof(threshold), "Ngưỡng tồn không được âm.");

            var dtos = await ApiClient.Instance.GetAsync<List<InventoryItemDto>>($"products/low-stock?threshold={threshold}");
            return dtos?.Select(MapToInventoryItem).ToList() ?? new List<InventoryItem>();
        }

        /// <summary>Lấy lịch sử biến động kho mới nhất qua API.</summary>
        public List<StockMovement> GetStockMovements(int? variantId = null, int limit = 100) =>
            GetStockMovementsAsync(variantId, limit).GetAwaiter().GetResult();

        public async Task<List<StockMovement>> GetStockMovementsAsync(int? variantId = null, int limit = 100)
        {
            string endpoint = variantId.HasValue
                ? $"inventory/movements?variantId={variantId.Value}&limit={limit}"
                : $"inventory/movements?limit={limit}";

            var dtos = await ApiClient.Instance.GetAsync<List<StockMovementDto>>(endpoint);
            return dtos?.Select(MapToStockMovement).ToList() ?? new List<StockMovement>();
        }

        /// <summary>Cộng số lượng nhập vào tồn kho qua API.</summary>
        public int ReceiveStock(int variantId, int quantity, string? note) =>
            ReceiveStockAsync(variantId, quantity, note).GetAwaiter().GetResult();

        public async Task<int> ReceiveStockAsync(int variantId, int quantity, string? note)
        {
            var req = new ReceiveStockRequest
            {
                VariantId = variantId,
                Quantity = quantity,
                Note = note
            };
            var res = await ApiClient.Instance.PostAsync<ReceiveStockRequest, StockOperationResultDto>("inventory/receive", req);
            return res?.NewStockQuantity ?? 0;
        }

        /// <summary>Đặt tồn kho theo số đếm thực tế qua API.</summary>
        public int AdjustStock(int variantId, int targetStock, string? note) =>
            AdjustStockAsync(variantId, targetStock, note).GetAwaiter().GetResult();

        public async Task<int> AdjustStockAsync(int variantId, int targetStock, string? note)
        {
            var req = new AdjustStockRequest
            {
                VariantId = variantId,
                TargetStock = targetStock,
                Note = note
            };
            var res = await ApiClient.Instance.PostAsync<AdjustStockRequest, StockOperationResultDto>("inventory/adjust", req);
            return res?.NewStockQuantity ?? targetStock;
        }

        #endregion

        #region Tương thích ngược với IProductService (Đơn hàng giữa kỳ & Fallback)

        /// <summary>Tìm biến thể phục vụ chọn hàng khi tạo đơn.</summary>
        public List<VariantInfo> SearchVariants(string keyword) =>
            SearchVariantsAsync(keyword).GetAwaiter().GetResult();

        public async Task<List<VariantInfo>> SearchVariantsAsync(string keyword)
        {
            string endpoint = string.IsNullOrWhiteSpace(keyword)
                ? "inventory"
                : $"inventory?keyword={Uri.EscapeDataString(keyword.Trim())}";
            var items = await ApiClient.Instance.GetAsync<List<InventoryItemDto>>(endpoint);
            return items?.Select(i => new VariantInfo
            {
                Id = i.VariantId,
                ProductName = i.ProductName,
                Size = i.Size,
                Color = i.Color,
                Price = i.Price,
                Stock = i.StockQuantity,
                IsActive = i.IsActive,
                ImageUrl = i.ImageUrl
            }).ToList() ?? new List<VariantInfo>();
        }

        /// <summary>Lấy thông tin hiện tại của một biến thể theo mã.</summary>
        public VariantInfo? GetVariant(int variantId) =>
            GetVariantAsync(variantId).GetAwaiter().GetResult();

        public async Task<VariantInfo?> GetVariantAsync(int variantId)
        {
            try
            {
                var dto = await ApiClient.Instance.GetAsync<ProductVariantDto>($"variants/{variantId}");
                if (dto != null)
                {
                    return new VariantInfo
                    {
                        Id = dto.VariantId,
                        ProductName = dto.ProductName ?? string.Empty,
                        Size = dto.Size,
                        Color = dto.Color,
                        Price = dto.Price ?? 0,
                        Stock = dto.StockQuantity,
                        IsActive = true,
                        ImageUrl = null
                    };
                }
            }
            catch (ApiException ex) when (ex.StatusCode is 401 or 403)
            {
                throw;
            }
            catch
            {
                // Fallback nếu có repository
                if (_fallbackRepository != null)
                {
                    return _fallbackRepository.GetVariant(variantId);
                }
            }

            return null;
        }

        /// <summary>
        /// Trừ tồn trong transaction tạo đơn hàng.
        /// Chú ý: Ở cuối kỳ (T16), luồng này chạy hoàn toàn trên server API qua IInventoryTransactionService.
        /// Hàm này giữ lại để tương thích ngược với luồng client cũ nếu có.
        /// </summary>
        public int DeductStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId)
        {
            if (_fallbackRepository != null)
            {
                return _fallbackRepository.DeductStock(connection, transaction, variantId, quantity, orderId);
            }
            throw new NotSupportedException("Thao tác trừ tồn kho trong transaction đã được chuyển lên server qua IInventoryTransactionService (Task T16).");
        }

        /// <summary>
        /// Hoàn tồn trong transaction hủy đơn hàng.
        /// Chú ý: Ở cuối kỳ (T17), luồng này chạy hoàn toàn trên server API qua IInventoryTransactionService.
        /// Hàm này giữ lại để tương thích ngược với luồng client cũ nếu có.
        /// </summary>
        public int RestoreStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId)
        {
            if (_fallbackRepository != null)
            {
                return _fallbackRepository.RestoreStock(connection, transaction, variantId, quantity, orderId);
            }
            throw new NotSupportedException("Thao tác hoàn tồn kho trong transaction đã được chuyển lên server qua IInventoryTransactionService (Task T17).");
        }

        #endregion

        #region Helpers Mapping

        private static Product MapToProduct(ProductDto dto)
        {
            return new Product
            {
                ProductId = dto.ProductId,
                CategoryId = dto.CategoryId,
                CategoryName = dto.CategoryName,
                Name = dto.Name,
                Brand = dto.Brand,
                Description = dto.Description,
                Price = dto.Price,
                ImageUrl = dto.ImageUrl,
                IsActive = dto.IsActive
            };
        }

        private static ProductVariant MapToProductVariant(ProductVariantDto dto)
        {
            return new ProductVariant
            {
                VariantId = dto.VariantId,
                ProductId = dto.ProductId,
                Sku = dto.Sku,
                Size = dto.Size,
                Color = dto.Color,
                StockQuantity = dto.StockQuantity
            };
        }

        private static InventoryItem MapToInventoryItem(InventoryItemDto dto)
        {
            return new InventoryItem
            {
                VariantId = dto.VariantId,
                ProductId = dto.ProductId,
                ProductName = dto.ProductName,
                Sku = dto.Sku,
                Size = dto.Size,
                Color = dto.Color,
                StockQuantity = dto.StockQuantity
            };
        }

        private static StockMovement MapToStockMovement(StockMovementDto dto)
        {
            return new StockMovement
            {
                MovementId = dto.MovementId,
                VariantId = dto.VariantId,
                ProductName = dto.ProductName,
                Sku = dto.Sku,
                Size = dto.Size,
                Color = dto.Color,
                ChangeQuantity = dto.ChangeQuantity,
                Reason = dto.Reason,
                Note = dto.Note,
                CreatedAt = dto.CreatedAt
            };
        }

        #endregion
    }
}
