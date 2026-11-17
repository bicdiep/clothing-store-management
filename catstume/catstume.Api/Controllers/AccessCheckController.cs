using catstume.Api.Authorization;
using catstume.Core.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace catstume.Api.Controllers
{
    /// <summary>
    /// Endpoint chẩn đoán phân quyền (T15): dùng Postman/Swagger/integration test để kiểm tra
    /// mỗi nhóm vai trò nhận đúng 200 / 401 / 403. Không chứa nghiệp vụ.
    /// </summary>
    [ApiController]
    [Route("api/access-check")]
    public class AccessCheckController : ControllerBase
    {
        private IActionResult Result(string policy) => Ok(new
        {
            policy,
            userId = User.GetUserId(),
            role = User.GetRoleName(),
            canViewAllData = User.CanViewAllData()
        });

        [HttpGet("any-role")]
        [Authorize(Policy = AuthPolicies.AllRoles)]
        public IActionResult AnyRole() => Result(AuthPolicies.AllRoles);

        [HttpGet("admin-only")]
        [Authorize(Policy = AuthPolicies.AdminOnly)]
        public IActionResult AdminOnly() => Result(AuthPolicies.AdminOnly);

        [HttpGet("admin-manager")]
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        public IActionResult AdminManager() => Result(AuthPolicies.AdminOrManager);

        [HttpGet("order-staff")]
        [Authorize(Policy = AuthPolicies.OrderStaff)]
        public IActionResult OrderStaff() => Result(AuthPolicies.OrderStaff);

        [HttpGet("inventory-staff")]
        [Authorize(Policy = AuthPolicies.InventoryStaff)]
        public IActionResult InventoryStaff() => Result(AuthPolicies.InventoryStaff);

        /// <summary>Không gắn thuộc tính nào: chứng minh FallbackPolicy vẫn bắt buộc đăng nhập (401 nếu thiếu token).</summary>
        [HttpGet("no-attribute")]
        public IActionResult NoAttribute() => Result("FallbackPolicy");
    }
}
