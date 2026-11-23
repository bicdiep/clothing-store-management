using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using catstume.Api.Repositories;
using catstume.Core.DTOs.Customers;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// U16 - Tool AI xem lịch sử mua và tổng chi tiêu của một khách hàng.
    /// Gọi lại ICustomerRepository (cùng truy vấn với GET /api/customers/{id}/orders và /spending).
    /// Quyền: OrderStaff (Admin, Manager, Sales) - Warehouse không có quyền khách hàng nên bị chặn tại Server RBAC Gate.
    /// Phạm vi: Sales chỉ thấy các đơn do chính mình lập cho khách đó.
    /// </summary>
    public sealed class GetCustomerOrdersTool : IAiTool
    {
        private const int MaxCandidates = 10;
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Sales };

        private readonly ICustomerRepository _customerRepository;

        public GetCustomerOrdersTool(ICustomerRepository customerRepository)
        {
            _customerRepository = customerRepository;
        }

        public string Name => "get_customer_orders";

        public string Description =>
            "Xem lịch sử mua hàng và tổng chi tiêu của một khách hàng, xác định khách bằng customerId hoặc từ khóa (tên/số điện thoại). " +
            "Nếu từ khóa khớp nhiều khách, tool trả danh sách để hỏi lại người dùng chọn đúng khách. " +
            "Chỉ dành cho Admin, Manager và Sales (Warehouse không có quyền khách hàng); Sales chỉ thấy các đơn do chính mình lập (scope = \"own\").";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;
        public bool IsProposalOnly => false;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                customerId = new { type = "integer", description = "Mã khách hàng." },
                keyword = new { type = "string", description = "Tên hoặc số điện thoại khách hàng (dùng khi chưa biết customerId)." },
                limit = new { type = "integer", description = "Số đơn gần nhất tối đa trả về (mặc định 20, tối đa 50)." }
            }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            Guid? createdBy = user.OrderScopeUserId;
            string scope = createdBy.HasValue ? "own" : "all";

            int? customerId = AiToolArgumentParser.GetInt(arguments, "customerId");
            string? keyword = AiToolArgumentParser.GetString(arguments, "keyword");
            int limit = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "limit") ?? 20, 1, 50);

            CustomerDto? customer;
            if (customerId.HasValue)
            {
                if (customerId.Value <= 0)
                {
                    throw new ArgumentException("Mã khách hàng (customerId) phải là số nguyên dương.");
                }
                customer = await _customerRepository.GetByIdAsync(customerId.Value, ct);
                if (customer == null)
                {
                    return AiToolExecutionResult.Ok(
                        new { found = false, customerId = customerId.Value, message = $"Không tìm thấy khách hàng mã #{customerId.Value}." },
                        $"Không tìm thấy khách hàng #{customerId.Value}.");
                }
            }
            else if (!string.IsNullOrWhiteSpace(keyword))
            {
                if (keyword.Length > 100) keyword = keyword.Substring(0, 100);

                var matches = await _customerRepository.SearchAsync(keyword, null, MaxCandidates + 1, ct);
                if (matches.Count == 0)
                {
                    return AiToolExecutionResult.Ok(
                        new { found = false, keyword, message = $"Không tìm thấy khách hàng nào khớp '{keyword}'." },
                        $"Không tìm thấy khách hàng khớp '{keyword}'.");
                }
                if (matches.Count > 1)
                {
                    // Không tự đoán khách: trả danh sách để LLM hỏi lại người dùng
                    return AiToolExecutionResult.Ok(
                        new
                        {
                            found = false,
                            needsClarification = true,
                            keyword,
                            message = "Có nhiều khách hàng khớp từ khóa, hãy hỏi người dùng chọn đúng khách (theo mã khách).",
                            candidates = matches.Take(MaxCandidates).Select(c => new { c.CustomerId, c.FullName, c.Phone, c.IsActive }).ToList(),
                            truncated = matches.Count > MaxCandidates
                        },
                        $"Có nhiều khách hàng khớp '{keyword}', cần chọn lại.");
                }
                customer = matches[0];
            }
            else
            {
                throw new ArgumentException("Cần truyền customerId hoặc keyword (tên/số điện thoại khách hàng).");
            }

            var orders = await _customerRepository.GetOrdersAsync(customer.CustomerId, createdBy, ct);
            var spending = await _customerRepository.GetSpendingAsync(customer.CustomerId, createdBy, ct);

            var trimmed = orders.Take(limit).Select(o => new
            {
                o.OrderId,
                o.OrderDate,
                o.Status,
                o.PaymentMethod,
                o.TotalAmount,
                o.ItemCount
            }).ToList();

            var payload = new
            {
                found = true,
                scope,
                customer = new
                {
                    customer.CustomerId,
                    customer.FullName,
                    customer.Phone,
                    customer.IsActive
                },
                spending = new
                {
                    spending.TotalSpent,
                    spending.ValidOrderCount,
                    spending.CancelledOrderCount,
                    spending.LastOrderDate
                },
                totalOrders = orders.Count,
                returnedCount = trimmed.Count,
                truncated = orders.Count > trimmed.Count,
                orders = trimmed
            };

            string scopeText = createdBy.HasValue ? " do bạn lập" : string.Empty;
            return AiToolExecutionResult.Ok(
                payload,
                $"Khách #{customer.CustomerId} ({customer.FullName}) có {orders.Count} đơn{scopeText}, chi tiêu {spending.TotalSpent:N0}đ.");
        }
    }
}
