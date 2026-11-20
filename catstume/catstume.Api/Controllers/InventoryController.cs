using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Api.Authorization;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Inventory;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public class InventoryController : ControllerBase
    {
        private readonly IInventoryRepository _inventoryRepository;

        public InventoryController(IInventoryRepository inventoryRepository)
        {
            _inventoryRepository = inventoryRepository;
        }

        /// <summary>
        /// Tra cứu danh sách tồn kho của các biến thể (hỗ trợ tìm kiếm theo tên SP, SKU, size, màu).
        /// </summary>
        [HttpGet]
        [Authorize(Policy = AuthPolicies.AllRoles)]
        [ProducesResponseType(typeof(List<InventoryItemDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetInventory([FromQuery] string? keyword = null)
        {
            var items = await _inventoryRepository.GetItemsAsync(keyword);
            return Ok(items);
        }

        /// <summary>
        /// Nhập kho: Tăng số lượng tồn kho và ghi nhận lịch sử biến động (reason = 'Import'). (Admin, Manager, Warehouse; Sales nhận 403)
        /// </summary>
        [HttpPost("receive")]
        [Authorize(Policy = AuthPolicies.InventoryStaff)]
        [ProducesResponseType(typeof(StockOperationResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ReceiveStock([FromBody] ReceiveStockRequest request)
        {
            int newStock = await _inventoryRepository.ReceiveStockAsync(request.VariantId, request.Quantity, request.Note);
            return Ok(new StockOperationResultDto
            {
                VariantId = request.VariantId,
                NewStockQuantity = newStock,
                Message = $"Đã nhập kho thành công {request.Quantity} sản phẩm. Tồn kho mới: {newStock}."
            });
        }

        /// <summary>
        /// Điều chỉnh tồn kho: Đặt số lượng tồn thực tế sau kiểm kê và ghi nhận phần chênh lệch (reason = 'Adjustment'). (Admin, Manager, Warehouse; Sales nhận 403)
        /// </summary>
        [HttpPost("adjust")]
        [Authorize(Policy = AuthPolicies.InventoryStaff)]
        [ProducesResponseType(typeof(StockOperationResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AdjustStock([FromBody] AdjustStockRequest request)
        {
            int newStock = await _inventoryRepository.AdjustStockAsync(request.VariantId, request.TargetStock, request.Note);
            return Ok(new StockOperationResultDto
            {
                VariantId = request.VariantId,
                NewStockQuantity = newStock,
                Message = $"Đã điều chỉnh tồn kho thành công về {newStock}."
            });
        }

        /// <summary>
        /// Tra cứu lịch sử biến động kho (nhập hàng, bán hàng, hủy đơn, điều chỉnh).
        /// </summary>
        [HttpGet("movements")]
        [Authorize(Policy = AuthPolicies.AllRoles)]
        [ProducesResponseType(typeof(List<StockMovementDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMovements([FromQuery] int? variantId = null, [FromQuery] int limit = 100)
        {
            var movements = await _inventoryRepository.GetMovementsAsync(variantId, limit);
            return Ok(movements);
        }
    }
}
