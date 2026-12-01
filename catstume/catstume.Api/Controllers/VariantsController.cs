using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Api.Authorization;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Products;
using catstume.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/products/{productId:int}/variants")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public class VariantsController : ControllerBase
    {
        private readonly IVariantRepository _variantRepository;

        public VariantsController(IVariantRepository variantRepository)
        {
            _variantRepository = variantRepository;
        }

        /// <summary>
        /// Lấy thông tin một biến thể cụ thể theo ID.
        /// </summary>
        [HttpGet("/api/variants/{variantId:int}")]
        [Authorize(Policy = AuthPolicies.AllRoles)]
        [ProducesResponseType(typeof(ProductVariantDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetVariantById(int variantId)
        {
            var variant = await _variantRepository.GetByIdAsync(variantId);
            if (variant == null)
            {
                return NotFound(new { detail = $"Không tìm thấy biến thể với mã {variantId}." });
            }
            return Ok(variant);
        }

        /// <summary>
        /// Lấy danh sách các biến thể (size, màu, tồn kho) của sản phẩm.
        /// </summary>
        [HttpGet]
        [Authorize(Policy = AuthPolicies.AllRoles)]
        [ProducesResponseType(typeof(List<ProductVariantDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetVariants(int productId)
        {
            var variants = await _variantRepository.GetByProductIdAsync(productId);
            return Ok(variants);
        }

        /// <summary>
        /// Thêm biến thể mới cho sản phẩm (Khởi tạo tồn kho bằng 0). (Chỉ Admin, Manager)
        /// </summary>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [ProducesResponseType(typeof(ProductVariantDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CreateVariant(int productId, [FromBody] CreateVariantRequest request)
        {
            var created = await _variantRepository.CreateAsync(productId, request);
            return CreatedAtAction(nameof(GetVariants), new { productId }, created);
        }

        /// <summary>
        /// Cập nhật thông tin biến thể (SKU, size, màu). Tồn kho giữ nguyên. (Chỉ Admin, Manager)
        /// </summary>
        [HttpPut("{variantId:int}")]
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [ProducesResponseType(typeof(ProductVariantDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateVariant(int productId, int variantId, [FromBody] UpdateVariantRequest request)
        {
            var updated = await _variantRepository.UpdateAsync(productId, variantId, request);
            if (updated == null)
            {
                return NotFound(new { detail = $"Không tìm thấy biến thể {variantId} thuộc sản phẩm {productId}." });
            }
            return Ok(updated);
        }

        /// <summary>
        /// Xóa biến thể nếu chưa phát sinh giao dịch đơn hàng hoặc lịch sử kho. (Chỉ Admin, Manager)
        /// </summary>
        [HttpDelete("{variantId:int}")]
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteVariant(int productId, int variantId)
        {
            var result = await _variantRepository.DeleteAsync(productId, variantId);
            return result switch
            {
                VariantDeleteResult.Deleted => NoContent(),
                VariantDeleteResult.NotFound => NotFound(new { detail = $"Không tìm thấy biến thể {variantId}." }),
                VariantDeleteResult.InUse => BadRequest(new { detail = "Biến thể đã phát sinh giao dịch đơn hàng hoặc lịch sử kho, không thể xóa." }),
                _ => BadRequest(new { detail = "Không thể xóa biến thể." })
            };
        }
    }
}
