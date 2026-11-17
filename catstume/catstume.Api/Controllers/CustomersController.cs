using catstume.Api.Authorization;
using catstume.Api.Repositories;
using catstume.Api.Services;
using catstume.Core.DTOs.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace catstume.Api.Controllers
{
    /// <summary>
    /// U12 - Khách hàng qua API. Chỉ Admin, Manager, Sales được dùng; Warehouse nhận 403.
    /// Xóa khách đã có đơn là soft delete (is_active = false).
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = AuthPolicies.OrderStaff)]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerRepository _repo;

        public CustomersController(ICustomerRepository repo) => _repo = repo;

        /// <summary>Danh sách khách, tìm theo tên/SĐT/mã; lọc trạng thái; giới hạn số dòng.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<CustomerDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll([FromQuery] string? keyword, [FromQuery] bool? isActive, [FromQuery] int? limit)
        {
            if (limit is <= 0) return Problem400("Tham số limit phải lớn hơn 0.");
            return Ok(await _repo.SearchAsync(keyword, isActive, limit));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var c = await _repo.GetByIdAsync(id);
            return c == null ? NotFound404(id) : Ok(c);
        }

        [HttpPost]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request)
        {
            var c = CustomerValidator.Normalize(request.FullName, request.Phone, request.Email, request.Address, request.IsActive);
            var errors = CustomerValidator.Validate(c);
            if (errors.Count > 0) return Problem400(string.Join(" ", errors));

            try
            {
                c.CustomerId = await _repo.InsertAsync(c);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return DuplicatePhone();
            }

            var created = await _repo.GetByIdAsync(c.CustomerId);
            return CreatedAtAction(nameof(GetById), new { id = c.CustomerId }, created);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerRequest request)
        {
            var c = CustomerValidator.Normalize(request.FullName, request.Phone, request.Email, request.Address, request.IsActive, id);
            var errors = CustomerValidator.Validate(c);
            if (errors.Count > 0) return Problem400(string.Join(" ", errors));

            try
            {
                if (!await _repo.UpdateAsync(c)) return NotFound404(id);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return DuplicatePhone();
            }
            return Ok(await _repo.GetByIdAsync(id));
        }

        /// <summary>Khách chưa có đơn: xóa hẳn. Khách đã có đơn: soft delete (is_active = false).</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(CustomerDeleteResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            bool? deleted = await _repo.DeleteOrDeactivateAsync(id);
            if (deleted == null) return NotFound404(id);
            return Ok(new CustomerDeleteResultDto { Deleted = deleted.Value });
        }

        /// <summary>Lịch sử mua (mới nhất trước, gồm cả đơn hủy).</summary>
        [HttpGet("{id:int}/orders")]
        [ProducesResponseType(typeof(List<CustomerOrderDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetOrders(int id)
        {
            if (!await _repo.ExistsAsync(id)) return NotFound404(id);
            return Ok(await _repo.GetOrdersAsync(id));
        }

        /// <summary>Tổng chi tiêu của khách (không tính đơn hủy).</summary>
        [HttpGet("{id:int}/spending")]
        [ProducesResponseType(typeof(CustomerSpendingDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetSpending(int id)
        {
            if (!await _repo.ExistsAsync(id)) return NotFound404(id);
            return Ok(await _repo.GetSpendingAsync(id));
        }

        private ObjectResult Problem400(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest, title: "Dữ liệu không hợp lệ");

        private ObjectResult DuplicatePhone() =>
            Problem(detail: "Số điện thoại này đã thuộc về một khách hàng khác.",
                    statusCode: StatusCodes.Status409Conflict, title: "Trùng số điện thoại");

        private ObjectResult NotFound404(int id) =>
            Problem(detail: $"Không tìm thấy khách hàng với mã #{id}.",
                    statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy khách hàng");
    }
}
