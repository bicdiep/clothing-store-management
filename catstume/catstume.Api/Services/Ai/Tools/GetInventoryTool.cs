using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Repositories;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// Tool AI tra cứu số lượng tồn kho của các biến thể sản phẩm.
    /// Gọi lại IInventoryRepository.GetItemsAsync. Quyền: AllRoles (khớp GET /api/inventory).
    /// </summary>
    public sealed class GetInventoryTool : IAiTool
    {
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Sales, UserRole.Warehouse };

        private readonly IInventoryRepository _inventoryRepository;

        public GetInventoryTool(IInventoryRepository inventoryRepository)
        {
            _inventoryRepository = inventoryRepository;
        }

        public string Name => "get_inventory";

        public string Description =>
            "Tra cứu số lượng tồn kho hiện tại của các biến thể sản phẩm theo tên sản phẩm, SKU, productId, size hoặc màu sắc. CHÚ Ý: chỉ dùng để kiểm tra tồn kho sản phẩm cụ thể; KHÔNG dùng thay cho get_low_stock khi người dùng hỏi danh sách cảnh báo hàng sắp hết tồn kho.";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;
        public bool IsProposalOnly => false;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                keyword = new { type = "string", description = "Từ khóa tìm theo tên sản phẩm, mã SKU, size hoặc màu." },
                productId = new { type = "integer", description = "Lọc theo mã sản phẩm cụ thể." },
                size = new { type = "string", description = "Lọc theo kích cỡ (S, M, L, XL...)." },
                color = new { type = "string", description = "Lọc theo màu sắc." },
                sku = new { type = "string", description = "Lọc theo mã SKU cụ thể." },
                onlyActive = new { type = "boolean", description = "Chỉ lấy sản phẩm đang mở bán (mặc định true)." },
                limit = new { type = "integer", description = "Số dòng tối đa trả về (mặc định 20, tối đa 50)." }
            }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            string? keyword = AiToolArgumentParser.GetString(arguments, "keyword");
            int? productId = AiToolArgumentParser.GetInt(arguments, "productId");
            string? size = AiToolArgumentParser.GetString(arguments, "size");
            string? color = AiToolArgumentParser.GetString(arguments, "color");
            string? sku = AiToolArgumentParser.GetString(arguments, "sku");
            bool onlyActive = AiToolArgumentParser.GetBool(arguments, "onlyActive") ?? true;
            int limit = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "limit") ?? 20, 1, 50);

            var rawItems = await _inventoryRepository.GetItemsAsync(keyword);
            IEnumerable<catstume.Core.DTOs.Inventory.InventoryItemDto> query = rawItems;

            if (onlyActive)
            {
                query = query.Where(i => i.IsActive);
            }
            if (productId.HasValue)
            {
                query = query.Where(i => i.ProductId == productId.Value);
            }
            if (!string.IsNullOrWhiteSpace(size))
            {
                query = query.Where(i => string.Equals(i.Size, size, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(color))
            {
                query = query.Where(i => i.Color.Contains(color, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(sku))
            {
                query = query.Where(i => i.Sku.Contains(sku, StringComparison.OrdinalIgnoreCase));
            }

            var matched = query.ToList();
            var trimmed = matched.Take(limit).Select(i => new
            {
                i.VariantId,
                i.ProductId,
                i.ProductName,
                i.Sku,
                i.Size,
                i.Color,
                i.Price,
                i.StockQuantity,
                i.IsActive
            }).ToList();

            var payload = new
            {
                totalMatched = matched.Count,
                returnedCount = trimmed.Count,
                truncated = matched.Count > trimmed.Count,
                items = trimmed
            };

            return AiToolExecutionResult.Ok(
                payload,
                $"Tìm thấy {matched.Count} biến thể tồn kho (trả về {trimmed.Count}).");
        }
    }
}
