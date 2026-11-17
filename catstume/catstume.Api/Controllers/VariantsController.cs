using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Products;
using catstume.Core.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/products/{productId:int}/variants")]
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
        [ProducesResponseType(typeof(List<ProductVariantDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetVariants(int productId)
        {
            var variants = await _variantRepository.GetByProductIdAsync(productId);
            return Ok(variants);
        }

        /// <summary>
        /// Thêm biến thể mới cho sản phẩm (Khởi tạo tồn kho bằng 0).
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ProductVariantDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateVariant(int productId, [FromBody] CreateVariantRequest request)
        {
            var created = await _variantRepository.CreateAsync(productId, request);
            return CreatedAtAction(nameof(GetVariants), new { productId }, created);
        }

        /// <summary>
        /// Cập nhật thông tin biến thể (SKU, size, màu). Tồn kho giữ nguyên.
        /// </summary>
        [HttpPut("{variantId:int}")]
        [ProducesResponseType(typeof(ProductVariantDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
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
        /// Xóa biến thể nếu chưa phát sinh giao dịch đơn hàng hoặc lịch sử kho.
        /// </summary>
        [HttpDelete("{variantId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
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
