using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Inventory;
using catstume.Core.DTOs.Products;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _productRepository;
        private readonly IInventoryRepository _inventoryRepository;

        public ProductsController(IProductRepository productRepository, IInventoryRepository inventoryRepository)
        {
            _productRepository = productRepository;
            _inventoryRepository = inventoryRepository;
        }

        /// <summary>
        /// Lấy danh sách sản phẩm, hỗ trợ tìm kiếm và lọc đa tiêu chí (danh mục, khoảng giá, size, màu, trạng thái).
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<ProductDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetProducts([FromQuery] ProductFilterQuery filter)
        {
            var products = await _productRepository.SearchAsync(filter);
            return Ok(products);
        }

        /// <summary>
        /// Lấy chi tiết sản phẩm kèm danh sách các biến thể theo ID.
        /// </summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ProductDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetProductById(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null)
            {
                return NotFound(new { detail = $"Không tìm thấy sản phẩm với mã {id}." });
            }
            return Ok(product);
        }

        /// <summary>
        /// Thêm mới sản phẩm thời trang.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
        {
            var created = await _productRepository.CreateAsync(request);
            return CreatedAtAction(nameof(GetProductById), new { id = created.ProductId }, created);
        }

        /// <summary>
        /// Cập nhật thông tin mẫu sản phẩm.
        /// </summary>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] UpdateProductRequest request)
        {
            var updated = await _productRepository.UpdateAsync(id, request);
            if (updated == null)
            {
                return NotFound(new { detail = $"Không tìm thấy sản phẩm với mã {id} để cập nhật." });
            }
            return Ok(updated);
        }

        /// <summary>
        /// Ngưng bán sản phẩm (Soft delete: status = 'Inactive').
        /// </summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            bool success = await _productRepository.DeleteAsync(id);
            if (!success)
            {
                return NotFound(new { detail = $"Không tìm thấy sản phẩm với mã {id} để ngưng bán." });
            }
            return NoContent();
        }

        /// <summary>
        /// Cập nhật trạng thái mở bán / ngưng bán của sản phẩm.
        /// </summary>
        [HttpPut("{id:int}/status")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetProductStatus(int id, [FromBody] SetStatusRequest request)
        {
            bool success = await _productRepository.SetActiveAsync(id, request.IsActive);
            if (!success)
            {
                return NotFound(new { detail = $"Không tìm thấy sản phẩm với mã {id} để đổi trạng thái." });
            }
            return Ok(new { productId = id, isActive = request.IsActive, message = request.IsActive ? "Đã mở bán sản phẩm." : "Đã ngưng bán sản phẩm." });
        }

        /// <summary>
        /// Lấy danh sách danh mục phục vụ chọn danh mục cho sản phẩm.
        /// </summary>
        [HttpGet("categories")]
        [ProducesResponseType(typeof(List<CategoryOptionDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategories([FromQuery] int? includeCategoryId = null)
        {
            var categories = await _productRepository.GetCategoriesAsync(includeCategoryId);
            return Ok(categories);
        }

        /// <summary>
        /// Danh sách các mặt hàng (biến thể) có tồn kho thấp hơn hoặc bằng ngưỡng cảnh báo.
        /// </summary>
        [HttpGet("low-stock")]
        [ProducesResponseType(typeof(List<InventoryItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetLowStock([FromQuery] int threshold = 10)
        {
            var lowStockItems = await _inventoryRepository.GetLowStockAsync(threshold);
            return Ok(lowStockItems);
        }
    }
}
