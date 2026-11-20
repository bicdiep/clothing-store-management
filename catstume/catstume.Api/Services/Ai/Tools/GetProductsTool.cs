using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Products;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// Tool AI tra cứu danh sách sản phẩm (lọc đa tiêu chí) hoặc chi tiết sản phẩm kèm biến thể.
    /// Gọi lại trực tiếp IProductRepository (không truy vấn DB đường tắt). Quyền: AllRoles.
    /// </summary>
    public sealed class GetProductsTool : IAiTool
    {
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Sales, UserRole.Warehouse };

        private readonly IProductRepository _productRepository;

        public GetProductsTool(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        public string Name => "get_products";

        public string Description =>
            "Tra cứu danh sách sản phẩm trong cửa hàng Catstume theo từ khóa (tên, thương hiệu, SKU), danh mục, khoảng giá (VND), size, màu sắc, trạng thái mở bán; hoặc truyền productId để xem chi tiết sản phẩm kèm danh sách các biến thể (SKU, size, màu, tồn kho). Dùng cho mọi câu hỏi về mẫu mã, giá bán, danh mục sản phẩm.";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;
        public bool IsProposalOnly => false;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                productId = new { type = "integer", description = "Mã sản phẩm cụ thể để lấy chi tiết kèm danh sách biến thể." },
                keyword = new { type = "string", description = "Từ khóa tìm kiếm theo tên sản phẩm, thương hiệu hoặc mã SKU." },
                categoryId = new { type = "integer", description = "Mã danh mục sản phẩm." },
                categoryName = new { type = "string", description = "Tên danh mục sản phẩm (ví dụ: Áo thun, Quần jean, Váy)." },
                minPrice = new { type = "number", description = "Giá tối thiểu (VND)." },
                maxPrice = new { type = "number", description = "Giá tối đa (VND)." },
                size = new { type = "string", description = "Kích cỡ biến thể (ví dụ: S, M, L, XL)." },
                color = new { type = "string", description = "Màu sắc biến thể (ví dụ: Đen, Trắng, Xanh)." },
                isActive = new { type = "boolean", description = "true = đang mở bán (mặc định), false = đã ngưng bán." },
                limit = new { type = "integer", description = "Số lượng kết quả tối đa trả về (mặc định 20, tối đa 50)." }
            }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            int? productId = AiToolArgumentParser.GetInt(arguments, "productId");
            if (productId.HasValue)
            {
                if (productId.Value <= 0)
                {
                    throw new ArgumentException("Mã sản phẩm (productId) phải là số nguyên dương.");
                }

                var detail = await _productRepository.GetByIdAsync(productId.Value);
                if (detail == null)
                {
                    return AiToolExecutionResult.Ok(
                        new { found = false, productId = productId.Value, message = $"Không tìm thấy sản phẩm mã #{productId.Value}." },
                        $"Không tìm thấy sản phẩm #{productId.Value}.");
                }

                var payload = new
                {
                    found = true,
                    product = new
                    {
                        detail.ProductId,
                        detail.Name,
                        detail.CategoryName,
                        detail.Brand,
                        detail.Description,
                        detail.Price,
                        detail.IsActive,
                        variants = detail.Variants.Select(v => new
                        {
                            v.VariantId,
                            v.Sku,
                            v.Size,
                            v.Color,
                            v.StockQuantity
                        }).ToList()
                    }
                };

                return AiToolExecutionResult.Ok(
                    payload,
                    $"Tìm thấy sản phẩm #{detail.ProductId} ({detail.Name}) với {detail.Variants.Count} biến thể.");
            }

            int? categoryId = AiToolArgumentParser.GetInt(arguments, "categoryId");
            string? categoryName = AiToolArgumentParser.GetString(arguments, "categoryName");
            if (!categoryId.HasValue && !string.IsNullOrWhiteSpace(categoryName))
            {
                var categories = await _productRepository.GetCategoriesAsync();
                var matchedCategory = categories.FirstOrDefault(c =>
                    c.Name.Contains(categoryName, StringComparison.OrdinalIgnoreCase));

                if (matchedCategory != null)
                {
                    categoryId = matchedCategory.CategoryId;
                }
                else
                {
                    return AiToolExecutionResult.Ok(
                        new
                        {
                            totalMatched = 0,
                            returnedCount = 0,
                            truncated = false,
                            items = Array.Empty<object>(),
                            availableCategories = categories.Select(c => new { c.CategoryId, c.Name }).ToList()
                        },
                        $"Không tìm thấy danh mục '{categoryName}'.");
                }
            }

            decimal? minPrice = AiToolArgumentParser.GetDecimal(arguments, "minPrice");
            decimal? maxPrice = AiToolArgumentParser.GetDecimal(arguments, "maxPrice");
            if (minPrice.HasValue && minPrice.Value < 0) throw new ArgumentException("Giá tối thiểu không được âm.");
            if (maxPrice.HasValue && maxPrice.Value < 0) throw new ArgumentException("Giá tối đa không được âm.");

            int limit = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "limit") ?? 20, 1, 50);

            var filter = new ProductFilterQuery
            {
                Keyword = AiToolArgumentParser.GetString(arguments, "keyword"),
                CategoryId = categoryId,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                Size = AiToolArgumentParser.GetString(arguments, "size"),
                Color = AiToolArgumentParser.GetString(arguments, "color"),
                IsActive = AiToolArgumentParser.GetBool(arguments, "isActive") ?? true
            };

            var products = await _productRepository.SearchAsync(filter);
            var trimmed = products.Take(limit).Select(p => new
            {
                p.ProductId,
                p.Name,
                p.CategoryName,
                p.Brand,
                p.Price,
                p.IsActive
            }).ToList();

            var listPayload = new
            {
                totalMatched = products.Count,
                returnedCount = trimmed.Count,
                truncated = products.Count > trimmed.Count,
                items = trimmed
            };

            return AiToolExecutionResult.Ok(
                listPayload,
                $"Tìm thấy {products.Count} sản phẩm (trả về {trimmed.Count}).");
        }
    }
}
