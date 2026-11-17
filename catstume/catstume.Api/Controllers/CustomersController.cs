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
    /// U12 - Khách hàng qua API. Admin, Manager, Sales được thêm/sửa/xóa/xem (theo ma trận phân quyền); Warehouse nhận 403.
    /// Lịch sử mua / tổng chi tiêu: Sales chỉ thấy đơn do chính mình lập (created_by).
    /// Xóa khách đã có đơn là soft delete (is_active = false).
    /// </summary>
    [ApiController]
    [Route("api/customers")]
    [Authorize(Policy = AuthPolicies.OrderStaff)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public class CustomersController : ControllerBase
    {
        /// <summary>Số dòng tối đa một lần gọi danh sách; limit lớn hơn sẽ bị giới hạn về mức này.</summary>
        public const int MaxLimit = 500;

        private readonly ICustomerRepository _repo;

        public CustomersController(ICustomerRepository repo) => _repo = repo;

        /// <summary>Danh sách khách, tìm theo tên/SĐT/mã; lọc trạng thái; giới hạn số dòng (tối đa 500).</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<CustomerDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetAll([FromQuery] string? keyword, [FromQuery] bool? isActive, [FromQuery] int? limit, CancellationToken ct)
        {
            if (limit is <= 0) return Problem400("Tham số limit phải lớn hơn 0.");
            int effectiveLimit = Math.Min(limit ?? MaxLimit, MaxLimit);
            return Ok(await _repo.SearchAsync(keyword, isActive, effectiveLimit, ct));
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
        {
            var c = await _repo.GetByIdAsync(id, ct);
            return c == null ? NotFound404(id) : Ok(c);
        }

        [HttpPost]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request, CancellationToken ct)
        {
            var c = CustomerValidator.Normalize(request.FullName, request.Phone, request.Email, request.Address, request.IsActive);
            var errors = CustomerValidator.Validate(c);
            if (errors.Count > 0) return Problem400(string.Join(" ", errors));

            CustomerDto created;
            try
            {
                created = await _repo.InsertAsync(c, ct);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return DuplicatePhone();
            }
            return CreatedAtAction(nameof(GetById), new { id = created.CustomerId }, created);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCustomerRequest request, CancellationToken ct)
        {
            var c = CustomerValidator.Normalize(request.FullName, request.Phone, request.Email, request.Address, request.IsActive, id);
            var errors = CustomerValidator.Validate(c);
            if (errors.Count > 0) return Problem400(string.Join(" ", errors));

            try
            {
                var updated = await _repo.UpdateAsync(c, ct);
                return updated == null ? NotFound404(id) : Ok(updated);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return DuplicatePhone();
            }
        }

        /// <summary>Khách chưa có đơn: xóa hẳn. Khách đã có đơn: soft delete (is_active = false).</summary>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(CustomerDeleteResultDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            bool? deleted = await _repo.DeleteOrDeactivateAsync(id, ct);
            if (deleted == null) return NotFound404(id);
            return Ok(new CustomerDeleteResultDto { Deleted = deleted.Value });
        }

        /// <summary>Lịch sử mua (mới nhất trước, gồm cả đơn hủy). Sales chỉ thấy đơn do mình lập.</summary>
        [HttpGet("{id:int}/orders")]
        [ProducesResponseType(typeof(List<CustomerOrderDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetOrders(int id, CancellationToken ct)
        {
            if (!TryGetCreatedByFilter(out Guid? createdBy)) return Forbid();
            if (!await _repo.ExistsAsync(id, ct)) return NotFound404(id);
            return Ok(await _repo.GetOrdersAsync(id, createdBy, ct));
        }

        /// <summary>Tổng chi tiêu của khách (không tính đơn hủy). Sales chỉ tính đơn do mình lập.</summary>
        [HttpGet("{id:int}/spending")]
        [ProducesResponseType(typeof(CustomerSpendingDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetSpending(int id, CancellationToken ct)
        {
            if (!TryGetCreatedByFilter(out Guid? createdBy)) return Forbid();
            if (!await _repo.ExistsAsync(id, ct)) return NotFound404(id);
            return Ok(await _repo.GetSpendingAsync(id, createdBy, ct));
        }

        /// <summary>
        /// Admin/Manager: không lọc (null). Sales: lọc theo id của chính mình.
        /// Trả false nếu Sales nhưng token không có id hợp lệ (không được rơi về "xem tất cả").
        /// </summary>
        private bool TryGetCreatedByFilter(out Guid? createdBy)
        {
            createdBy = null;
            if (User.CanViewAllData()) return true;
            createdBy = User.GetUserId();
            return createdBy != null;
        }

        private ObjectResult Problem400(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest,
                    title: "Dữ liệu không hợp lệ", instance: HttpContext.Request.Path);

        private ObjectResult DuplicatePhone() =>
            Problem(detail: "Số điện thoại này đã thuộc về một khách hàng khác.",
                    statusCode: StatusCodes.Status409Conflict, title: "Trùng số điện thoại",
                    instance: HttpContext.Request.Path);

        private ObjectResult NotFound404(int id) =>
            Problem(detail: $"Không tìm thấy khách hàng với mã #{id}.",
                    statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy khách hàng",
                    instance: HttpContext.Request.Path);
    }
}
