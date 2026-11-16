using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using catstume.Api.Data;
using catstume.Core.DTOs.Reports;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        /// <summary>
        /// Lấy các chỉ số KPI tổng quan của cửa hàng phục vụ Dashboard & Báo cáo.
        /// Đồng bộ 100% công thức tính toán với phiên bản giữa kỳ.
        /// </summary>
        [HttpGet("kpi")]
        public async Task<ActionResult<SummaryKpiDto>> GetSummaryKpi()
        {
            var kpi = new SummaryKpiDto();
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
        [HttpGet("revenue/daily")]
        public async Task<ActionResult<List<DailyRevenueDto>>> GetRevenueByDay([FromQuery] int days = 7)
        {
            var list = new List<DailyRevenueDto>();
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
        [HttpGet("revenue/monthly")]
        public async Task<ActionResult<List<MonthlyRevenueDto>>> GetRevenueByMonth([FromQuery] int months = 12)
        {
            var list = new List<MonthlyRevenueDto>();
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
        /// Lấy Top sản phẩm bán chạy nhất (mặc định top 4 cho Dashboard).
        /// </summary>
        [HttpGet("products/top")]
        public async Task<ActionResult<List<TopSellingProductDto>>> GetTopProducts([FromQuery] int limit = 4)
        {
            var list = new List<TopSellingProductDto>();
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
        [HttpGet("orders/status")]
        public async Task<ActionResult<List<OrderStatusStatDto>>> GetOrderStatusStats()
        {
            var rawList = new Dictionary<string, (int Count, decimal Total)>(StringComparer.OrdinalIgnoreCase);

            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
    }
}
