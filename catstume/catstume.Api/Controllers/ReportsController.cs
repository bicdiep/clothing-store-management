using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using catstume.Api.Authorization;
using catstume.Api.Data;
using catstume.Core.DTOs.Reports;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly IDbConnectionFactory _factory;

        public ReportsController(IDbConnectionFactory factory)
        {
            _factory = factory;
        }

        /// <summary>
        /// Lấy các chỉ số KPI tổng quan của cửa hàng phục vụ Dashboard & Báo cáo.
        /// Đồng bộ 100% công thức tính toán với phiên bản giữa kỳ.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("kpi")]
        public async Task<ActionResult<SummaryKpiDto>> GetSummaryKpi()
        {
            var kpi = new SummaryKpiDto();
            await using var conn = await _factory.OpenConnectionAsync();

            // 1. Doanh thu hoàn thành (Completed)
            using (var cmd = new NpgsqlCommand("SELECT COALESCE(SUM(total_amount), 0) FROM orders WHERE status = 'Completed'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.CompletedRevenue = Convert.ToDecimal(val ?? 0);
            }

            // 2. Doanh thu tạm tính (tất cả đơn trừ Cancelled)
            using (var cmd = new NpgsqlCommand("SELECT COALESCE(SUM(total_amount), 0) FROM orders WHERE status <> 'Cancelled'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.TotalRevenue = Convert.ToDecimal(val ?? 0);
            }

            // 3. Tổng số đơn hàng
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.TotalOrders = Convert.ToInt32(val ?? 0);
            }

            // 4. Số đơn hoàn thành
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders WHERE status = 'Completed'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.CompletedOrders = Convert.ToInt32(val ?? 0);
            }

            // 5. Số đơn đang xử lý (Pending, Confirmed, Shipping)
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders WHERE status IN ('Pending', 'Confirmed', 'Shipping')", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.ProcessingOrders = Convert.ToInt32(val ?? 0);
            }

            // 6. Số đơn đã hủy
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders WHERE status = 'Cancelled'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.CancelledOrders = Convert.ToInt32(val ?? 0);
            }

            // 7. Tổng số khách hàng đang hoạt động
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM customers WHERE is_active = TRUE", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.TotalCustomers = Convert.ToInt32(val ?? 0);
            }

            // 8. Số biến thể tồn kho <= 5
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM product_variants WHERE stock_qty <= 5", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.LowStockCount = Convert.ToInt32(val ?? 0);
            }

            return Ok(kpi);
        }

        /// <summary>
        /// Thống kê doanh thu theo ngày (mặc định 7 ngày gần nhất cho Dashboard).
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("revenue/daily")]
        public async Task<ActionResult<List<DailyRevenueDto>>> GetRevenueByDay([FromQuery] int days = 7)
        {
            if (days <= 0) days = 7;
            if (days > 365) days = 365;

            var list = new List<DailyRevenueDto>();
            await using var conn = await _factory.OpenConnectionAsync();

            string sql = @"
                SELECT TO_CHAR(order_date, 'DD/MM/YYYY') AS report_date,
                       COALESCE(SUM(total_amount), 0) AS revenue,
                       COUNT(order_id) AS orders_count
                FROM orders
                WHERE status <> 'Cancelled'
                GROUP BY TO_CHAR(order_date, 'DD/MM/YYYY'), CAST(order_date AS DATE)
                ORDER BY CAST(order_date AS DATE) DESC
                LIMIT @limit";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("limit", days);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new DailyRevenueDto
                {
                    DateString = reader.GetString(0),
                    Revenue = Convert.ToDecimal(reader.GetValue(1)),
                    OrderCount = Convert.ToInt32(reader.GetValue(2))
                });
            }

            return Ok(list);
        }

        /// <summary>
        /// Thống kê doanh thu theo tháng (mặc định 12 tháng).
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("revenue/monthly")]
        public async Task<ActionResult<List<MonthlyRevenueDto>>> GetRevenueByMonth([FromQuery] int months = 12)
        {
            if (months <= 0) months = 12;
            if (months > 120) months = 120;

            var list = new List<MonthlyRevenueDto>();
            await using var conn = await _factory.OpenConnectionAsync();

            string sql = @"
                SELECT TO_CHAR(order_date, 'MM/YYYY') AS report_month,
                       COALESCE(SUM(total_amount), 0) AS revenue,
                       COUNT(order_id) AS orders_count
                FROM orders
                WHERE status <> 'Cancelled'
                GROUP BY TO_CHAR(order_date, 'MM/YYYY'), TO_CHAR(order_date, 'YYYY-MM')
                ORDER BY TO_CHAR(order_date, 'YYYY-MM') DESC
                LIMIT @limit";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("limit", months);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new MonthlyRevenueDto
                {
                    MonthString = reader.GetString(0),
                    Revenue = Convert.ToDecimal(reader.GetValue(1)),
                    OrderCount = Convert.ToInt32(reader.GetValue(2))
                });
            }

            return Ok(list);
        }

        /// <summary>
        /// Lấy Top sản phẩm bán chạy nhất (mặc định top 4 cho Dashboard, hoặc top N cho Báo cáo).
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("products/top")]
        [HttpGet("best-selling")]
        public async Task<ActionResult<List<TopSellingProductDto>>> GetTopProducts([FromQuery] int limit = 4)
        {
            if (limit <= 0) limit = 4;
            if (limit > 100) limit = 100;

            var list = new List<TopSellingProductDto>();
            await using var conn = await _factory.OpenConnectionAsync();

            string sql = @"
                SELECT p.product_id,
                       p.name,
                       COALESCE(c.name, 'Chưa phân loại') AS category_name,
                       COALESCE(SUM(oi.quantity), 0) AS total_qty,
                       COALESCE(SUM(oi.quantity * oi.unit_price), 0) AS total_revenue
                FROM order_items oi
                JOIN orders o ON oi.order_id = o.order_id
                JOIN product_variants pv ON oi.variant_id = pv.variant_id
                JOIN products p ON pv.product_id = p.product_id
                LEFT JOIN categories c ON p.category_id = c.category_id
                WHERE o.status <> 'Cancelled'
                GROUP BY p.product_id, p.name, c.name
                ORDER BY total_qty DESC, total_revenue DESC
                LIMIT @limit";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("limit", limit);

            using var reader = await cmd.ExecuteReaderAsync();
            int rank = 1;
            while (await reader.ReadAsync())
            {
                list.Add(new TopSellingProductDto
                {
                    Rank = rank++,
                    ProductId = Convert.ToInt32(reader.GetValue(0)),
                    ProductName = reader.GetString(1),
                    CategoryName = reader.GetString(2),
                    TotalQuantity = Convert.ToInt32(reader.GetValue(3)),
                    TotalRevenue = Convert.ToDecimal(reader.GetValue(4))
                });
            }

            return Ok(list);
        }

        /// <summary>
        /// Thống kê số lượng đơn hàng và tổng tiền theo 5 trạng thái đơn hàng.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("orders/status")]
        public async Task<ActionResult<List<OrderStatusStatDto>>> GetOrderStatusStats()
        {
            var rawList = new Dictionary<string, (int Count, decimal Total)>(StringComparer.OrdinalIgnoreCase);
            await using var conn = await _factory.OpenConnectionAsync();

            string sql = @"
                SELECT status, 
                       COUNT(*) AS count, 
                       COALESCE(SUM(total_amount), 0) AS total_amount
                FROM orders
                GROUP BY status";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string status = reader.GetString(0);
                int count = Convert.ToInt32(reader.GetValue(1));
                decimal total = Convert.ToDecimal(reader.GetValue(2));
                rawList[status] = (count, total);
            }

            var orderedStatuses = new[]
            {
                ("Pending",   "Chờ xác nhận", "#FFF3DC", "#D97706"),
                ("Confirmed", "Đã xác nhận",  "#F1EAFF", "#7C4DFF"),
                ("Shipping",  "Đang giao",    "#E0F2FE", "#0284C7"),
                ("Completed", "Hoàn thành",   "#DCFCE7", "#16A34A"),
                ("Cancelled", "Đã hủy",       "#FEE2E2", "#DC2626")
            };

            var result = new List<OrderStatusStatDto>();
            foreach (var (status, displayName, bg, fg) in orderedStatuses)
            {
                int count = rawList.TryGetValue(status, out var val) ? val.Count : 0;
                decimal total = rawList.TryGetValue(status, out var val2) ? val2.Total : 0;

                result.Add(new OrderStatusStatDto
                {
                    Status = status,
                    DisplayName = displayName,
                    Count = count,
                    TotalAmount = total,
                    BadgeBackground = bg,
                    BadgeForeground = fg
                });
            }

            return Ok(result);
        }

        /// <summary>
        /// Thống kê doanh thu và số lượng đơn theo phương thức thanh toán.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("payment-methods")]
        public async Task<ActionResult<List<PaymentMethodStatDto>>> GetPaymentMethodStats()
        {
            var list = new List<PaymentMethodStatDto>();
            await using var conn = await _factory.OpenConnectionAsync();

            string sql = @"
                SELECT payment_method, 
                       COUNT(*) AS count, 
                       COALESCE(SUM(total_amount), 0) AS total_amount
                FROM orders
                WHERE status <> 'Cancelled'
                GROUP BY payment_method
                ORDER BY total_amount DESC";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string method = reader.GetString(0);
                int count = Convert.ToInt32(reader.GetValue(1));
                decimal total = Convert.ToDecimal(reader.GetValue(2));

                string displayName = method switch
                {
                    "Cash" => "Tiền mặt",
                    "Transfer" => "Chuyển khoản",
                    "Card" => "Thẻ / POS",
                    _ => method
                };

                string bg = method switch
                {
                    "Cash" => "#FEF3C7",     // Amber
                    "Transfer" => "#E0E7FF", // Indigo
                    "Card" => "#E0F2FE",     // Sky
                    _ => "#F1F5F9"
                };

                string fg = method switch
                {
                    "Cash" => "#B45309",
                    "Transfer" => "#4338CA",
                    "Card" => "#0369A1",
                    _ => "#475569"
                };

                list.Add(new PaymentMethodStatDto
                {
                    Method = method,
                    DisplayName = displayName,
                    Count = count,
                    TotalAmount = total,
                    BadgeBackground = bg,
                    BadgeForeground = fg
                });
            }

            return Ok(list);
        }

        /// <summary>
        /// Báo cáo doanh số theo từng nhân viên (Chỉ Admin và Manager).
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpGet("staff-sales")]
        public async Task<ActionResult<List<StaffSalesDto>>> GetStaffSales()
        {
            var list = new List<StaffSalesDto>();
            await using var conn = await _factory.OpenConnectionAsync();

            string sql = @"
                SELECT u.id, u.full_name, u.username, u.role,
                       COUNT(o.order_id) AS total_orders,
                       COUNT(CASE WHEN o.status = 'Completed' THEN 1 END) AS completed_orders,
                       COALESCE(SUM(CASE WHEN o.status <> 'Cancelled' THEN o.total_amount ELSE 0 END), 0) AS total_revenue,
                       COALESCE(SUM(CASE WHEN o.status = 'Completed' THEN o.total_amount ELSE 0 END), 0) AS completed_revenue
                FROM users u
                LEFT JOIN orders o ON o.created_by = u.id
                WHERE u.is_active = TRUE
                GROUP BY u.id, u.full_name, u.username, u.role
                ORDER BY completed_revenue DESC, total_orders DESC";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new StaffSalesDto
                {
                    UserId = reader.GetGuid(0),
                    FullName = reader.GetString(1),
                    Username = reader.GetString(2),
                    Role = reader.GetString(3),
                    TotalOrders = Convert.ToInt32(reader.GetValue(4)),
                    CompletedOrders = Convert.ToInt32(reader.GetValue(5)),
                    TotalRevenue = Convert.ToDecimal(reader.GetValue(6)),
                    CompletedRevenue = Convert.ToDecimal(reader.GetValue(7))
                });
            }

            return Ok(list);
        }

        /// <summary>
        /// Báo cáo doanh số cá nhân của nhân viên đang đăng nhập (Sales, Manager, Admin).
        /// Có hỗ trợ lọc theo khoảng thời gian tùy chọn.
        /// </summary>
        [Authorize(Policy = AuthPolicies.OrderStaff)]
        [HttpGet("my-sales")]
        public async Task<ActionResult<MySalesSummaryDto>> GetMySales(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var userId = User.GetUserId();
            if (userId == null)
            {
                return Unauthorized(new ProblemDetails
                {
                    Status = 401,
                    Title = "Chưa xác thực",
                    Detail = "Không xác định được danh tính nhân viên từ token."
                });
            }

            var summary = new MySalesSummaryDto
            {
                UserId = userId.Value,
                SellerName = User.Identity?.Name ?? "Nhân viên"
            };

            await using var conn = await _factory.OpenConnectionAsync();

            // Xử lý toDate: nếu toDate chỉ có phần ngày (00:00:00), lấy hết cả ngày đó (order_date < toDate + 1 ngày)
            bool isDateOnly = toDate.HasValue && toDate.Value.TimeOfDay == TimeSpan.Zero;
            DateTime? toDateParam = isDateOnly ? toDate!.Value.Date.AddDays(1) : toDate;

            // 1. Thống kê số đơn và doanh thu cá nhân (kèm lọc thời gian nếu có)
            string kpiSql = @"
                SELECT 
                    COUNT(order_id) AS total_orders,
                    COUNT(CASE WHEN status = 'Completed' THEN 1 END) AS completed_orders,
                    COUNT(CASE WHEN status IN ('Pending', 'Confirmed', 'Shipping') THEN 1 END) AS processing_orders,
                    COUNT(CASE WHEN status = 'Cancelled' THEN 1 END) AS cancelled_orders,
                    COALESCE(SUM(CASE WHEN status = 'Completed' THEN total_amount ELSE 0 END), 0) AS completed_revenue,
                    COALESCE(SUM(CASE WHEN status <> 'Cancelled' THEN total_amount ELSE 0 END), 0) AS total_revenue
                FROM orders
                WHERE created_by = @userId
                  AND (CAST(@fromDate AS TIMESTAMP) IS NULL OR order_date >= CAST(@fromDate AS TIMESTAMP))
                  AND (CAST(@toDate AS TIMESTAMP) IS NULL OR 
                       (@isDateOnly = TRUE AND order_date < CAST(@toDate AS TIMESTAMP)) OR
                       (@isDateOnly = FALSE AND order_date <= CAST(@toDate AS TIMESTAMP)))";

            using (var cmd = new NpgsqlCommand(kpiSql, conn))
            {
                cmd.Parameters.AddWithValue("userId", userId.Value);
                cmd.Parameters.AddWithValue("fromDate", (object?)fromDate ?? DBNull.Value);
                cmd.Parameters.AddWithValue("toDate", (object?)toDateParam ?? DBNull.Value);
                cmd.Parameters.AddWithValue("isDateOnly", isDateOnly);

                using var reader = await cmd.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    summary.TotalOrders = Convert.ToInt32(reader.GetValue(0));
                    summary.CompletedOrders = Convert.ToInt32(reader.GetValue(1));
                    summary.ProcessingOrders = Convert.ToInt32(reader.GetValue(2));
                    summary.CancelledOrders = Convert.ToInt32(reader.GetValue(3));
                    summary.CompletedRevenue = Convert.ToDecimal(reader.GetValue(4));
                    summary.TotalRevenue = Convert.ToDecimal(reader.GetValue(5));
                }
            }

            // Lấy tên đầy đủ từ bảng users nếu có
            using (var nameCmd = new NpgsqlCommand("SELECT full_name FROM users WHERE id = @userId", conn))
            {
                nameCmd.Parameters.AddWithValue("userId", userId.Value);
                var fn = await nameCmd.ExecuteScalarAsync();
                if (fn != null && fn != DBNull.Value)
                {
                    summary.SellerName = fn.ToString()!;
                }
            }

            // 2. Danh sách 10 đơn gần nhất do nhân viên này lập (kèm lọc thời gian nếu có)
            string ordersSql = @"
                SELECT o.order_id, o.order_date, COALESCE(c.full_name, 'Khách vãng lai') AS customer_name,
                       o.total_amount, o.status, o.payment_method
                FROM orders o
                LEFT JOIN customers c ON o.customer_id = c.customer_id
                WHERE o.created_by = @userId
                  AND (CAST(@fromDate AS TIMESTAMP) IS NULL OR o.order_date >= CAST(@fromDate AS TIMESTAMP))
                  AND (CAST(@toDate AS TIMESTAMP) IS NULL OR 
                       (@isDateOnly = TRUE AND o.order_date < CAST(@toDate AS TIMESTAMP)) OR
                       (@isDateOnly = FALSE AND o.order_date <= CAST(@toDate AS TIMESTAMP)))
                ORDER BY o.order_date DESC
                LIMIT 10";

            using (var listCmd = new NpgsqlCommand(ordersSql, conn))
            {
                listCmd.Parameters.AddWithValue("userId", userId.Value);
                listCmd.Parameters.AddWithValue("fromDate", (object?)fromDate ?? DBNull.Value);
                listCmd.Parameters.AddWithValue("toDate", (object?)toDateParam ?? DBNull.Value);
                listCmd.Parameters.AddWithValue("isDateOnly", isDateOnly);

                using var reader = await listCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    summary.RecentOrders.Add(new MyRecentOrderDto
                    {
                        OrderId = reader.GetInt32(0),
                        OrderCode = $"#CAT-{reader.GetInt32(0):D4}",
                        OrderDate = reader.GetDateTime(1),
                        CustomerName = reader.GetString(2),
                        TotalAmount = reader.GetDecimal(3),
                        Status = reader.GetString(4),
                        PaymentMethod = reader.GetString(5)
                    });
                }
            }

            return Ok(summary);
        }
    }
}
