using catstume.Api.Authorization;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Orders;
using catstume.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    /// <summary>
    /// T16 - Đơn hàng qua API. Mọi quyền kiểm ở server:
    /// xem danh sách/chi tiết: mọi vai trò (Sales chỉ thấy đơn do mình lập); tạo đơn và đổi trạng thái: Admin, Manager, Sales;
    /// hủy đơn: chỉ Admin, Manager. Warehouse chỉ xem.
    /// Giá, tổng tiền và người tạo do server tự lấy/tính, không nhận từ client.
    /// </summary>
    [ApiController]
    [Route("api/orders")]
    [Authorize(Policy = AuthPolicies.AllRoles)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderRepository _repo;

        public OrdersController(IOrderRepository repo) => _repo = repo;

        /// <summary>Danh sách đơn, tìm theo mã/tên/SĐT, lọc trạng thái và khoảng ngày (tối đa 300 dòng). Sales chỉ thấy đơn của mình.</summary>
        [HttpGet]
        [ProducesResponseType(typeof(List<OrderSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetAll([FromQuery] string? keyword, [FromQuery] string? status,
            [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate, CancellationToken ct)
        {
            if (!TryGetScope(out Guid? createdBy)) return Forbid();

            string? normalizedStatus = null;
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (!OrderStatusRules.TryParse(status, out var parsed))
                    return Problem400("Trạng thái lọc không hợp lệ (Pending, Confirmed, Shipping, Completed, Cancelled).");
                normalizedStatus = parsed.ToString();
            }
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
                return Problem400("Ngày bắt đầu không được sau ngày kết thúc.");

            return Ok(await _repo.SearchAsync(keyword, normalizedStatus, fromDate, toDate, createdBy, ct));
        }

        /// <summary>Chi tiết đơn kèm các dòng sản phẩm. Sales xem đơn của người khác nhận 404.</summary>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id, CancellationToken ct)
        {
            if (!TryGetScope(out Guid? createdBy)) return Forbid();
            var order = await _repo.GetByIdAsync(id, createdBy, ct);
            return order == null ? NotFound404(id) : Ok(order);
        }

        /// <summary>Lập đơn mới tại quầy trong một transaction (đơn bắt đầu ở trạng thái Pending, trừ tồn kho).</summary>
        [HttpPost]
        [Authorize(Policy = AuthPolicies.OrderStaff)]
        [ProducesResponseType(typeof(CreateOrderResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken ct)
        {
            Guid? userId = User.GetUserId();
            if (userId == null) return Unauthorized();

            var created = await _repo.CreateAsync(request, userId.Value, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.OrderId }, created);
        }

        /// <summary>Đổi trạng thái: Pending → Confirmed → Shipping → Completed. Hủy đơn dùng endpoint riêng.</summary>
        [HttpPut("{id:int}/status")]
        [Authorize(Policy = AuthPolicies.OrderStaff)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct)
        {
            if (!TryGetScope(out Guid? createdBy)) return Forbid();
            if (!OrderStatusRules.TryParse(request.Status, out var target))
                return Problem400("Trạng thái mới không hợp lệ (Confirmed, Shipping hoặc Completed).");
            if (target == OrderStatus.Cancelled)
                return Problem400("Hủy đơn phải dùng POST /api/orders/{id}/cancel (chỉ Admin, Manager).");

            bool found = await _repo.UpdateStatusAsync(id, target, createdBy, ct);
            return found ? NoContent() : NotFound404(id);
        }

        /// <summary>Hủy đơn và hoàn tồn kho (chỉ Admin, Manager).</summary>
        [HttpPost("{id:int}/cancel")]
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Cancel(int id, [FromBody] CancelOrderRequest? request, CancellationToken ct)
        {
            bool found = await _repo.CancelAsync(id, request?.Reason, ct);
            return found ? NoContent() : NotFound404(id);
        }

        /// <summary>
        /// Admin, Manager, Warehouse: không lọc (null). Sales: chỉ đơn do chính mình lập.
        /// Trả false nếu Sales nhưng token không có id hợp lệ (không được rơi về "xem tất cả").
        /// </summary>
        private bool TryGetScope(out Guid? createdBy)
        {
            createdBy = null;
            if (!User.IsInRole(RoleNames.Sales)) return true;
            createdBy = User.GetUserId();
            return createdBy != null;
        }

        private ObjectResult Problem400(string detail) =>
            Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest,
                    title: "Dữ liệu không hợp lệ", instance: HttpContext.Request.Path);

        private ObjectResult NotFound404(int id) =>
            Problem(detail: $"Không tìm thấy đơn hàng với mã #{id}.",
                    statusCode: StatusCodes.Status404NotFound, title: "Không tìm thấy đơn hàng",
                    instance: HttpContext.Request.Path);
    }
}
