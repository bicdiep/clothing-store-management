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
    /// Tool AI cảnh báo các mặt hàng (biến thể) sắp hết tồn kho.
    /// Gọi lại IInventoryRepository.GetLowStockAsync.
    /// Quyền: InventoryStaff (Admin, Manager, Warehouse) — Sales bị từ chối tại Server RBAC Gate (khớp GET /api/products/low-stock).
    /// </summary>
    public sealed class GetLowStockTool : IAiTool
    {
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Warehouse };

        private readonly IInventoryRepository _inventoryRepository;

        public GetLowStockTool(IInventoryRepository inventoryRepository)
        {
            _inventoryRepository = inventoryRepository;
        }

        public string Name => "get_low_stock";

        public string Description =>
            "Lấy danh sách cảnh báo các mặt hàng (biến thể đang mở bán) có số lượng tồn kho thấp hơn hoặc bằng ngưỡng cảnh báo (mặc định 10). Chỉ dành cho Admin, Manager và Warehouse (nhân viên Sales không có quyền dùng chức năng cảnh báo tồn kho thấp).";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;
        public bool IsProposalOnly => false;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                threshold = new { type = "integer", description = "Ngưỡng tồn kho cảnh báo (mặc định 10, từ 0 đến 1000)." },
                limit = new { type = "integer", description = "Số dòng tối đa trả về (mặc định 20, tối đa 50)." }
            }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            int threshold = AiToolArgumentParser.GetInt(arguments, "threshold") ?? 10;
            if (threshold < 0 || threshold > 1000)
            {
                throw new ArgumentException("Ngưỡng tồn kho cảnh báo (threshold) phải nằm trong khoảng 0 đến 1000.");
            }

            int limit = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "limit") ?? 20, 1, 50);

            var lowStockItems = await _inventoryRepository.GetLowStockAsync(threshold);
            var trimmed = lowStockItems.Take(limit).Select(i => new
            {
                i.VariantId,
                i.ProductId,
                i.ProductName,
                i.Sku,
                i.Size,
                i.Color,
                i.Price,
                i.StockQuantity
            }).ToList();

            var payload = new
            {
                threshold,
                totalMatched = lowStockItems.Count,
                returnedCount = trimmed.Count,
                truncated = lowStockItems.Count > trimmed.Count,
                items = trimmed
            };

            return AiToolExecutionResult.Ok(
                payload,
                $"Tìm thấy {lowStockItems.Count} mặt hàng tồn <= {threshold} (trả về {trimmed.Count}).");
        }
    }
}
