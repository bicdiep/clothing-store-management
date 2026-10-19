using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Npgsql;
using catstume.Core;
using catstume.Orders.Models;

namespace catstume.Reports
{
    /// <summary>
    /// Repository tổng hợp dữ liệu báo cáo và thống kê từ CSDL PostgreSQL (Supabase).
    /// Đồng bộ 100% quy tắc trạng thái và định dạng với module Orders (OrdersPage & OrderStatusHelper).
    /// </summary>
    public class ReportRepository
    {
        private static NpgsqlConnection CreateConnection() => Database.CreateConnection();

        /// <summary>
        /// Lấy các chỉ số tổng quan (KPIs) của cửa hàng (Bất đồng bộ).
        /// </summary>
        public async Task<SummaryKpi> GetSummaryKpiAsync()
        {
            var kpi = new SummaryKpi();
            using var conn = CreateConnection();
            await conn.OpenAsync();

            // 1. Doanh thu đơn đã hoàn thành (tiền thực thu)
            using (var cmd = new NpgsqlCommand("SELECT COALESCE(SUM(total_amount), 0) FROM orders WHERE status = 'Completed'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.CompletedRevenue = Convert.ToDecimal(val ?? 0);
            }

            // 2. Tổng doanh số dự kiến (không tính đơn đã hủy: gồm Pending, Confirmed, Shipping, Completed)
            using (var cmd = new NpgsqlCommand("SELECT COALESCE(SUM(total_amount), 0) FROM orders WHERE status <> 'Cancelled'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.TotalRevenue = Convert.ToDecimal(val ?? 0);
            }

            // 3. Tổng số đơn hàng trong bảng orders
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.TotalOrders = Convert.ToInt32(val ?? 0);
            }

            // 4. Số đơn hoàn thành (Completed)
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders WHERE status = 'Completed'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.CompletedOrders = Convert.ToInt32(val ?? 0);
            }

            // 5. Số đơn đang xử lý (Pending + Confirmed + Shipping)
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders WHERE status IN ('Pending', 'Confirmed', 'Shipping')", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.ProcessingOrders = Convert.ToInt32(val ?? 0);
            }

            // 6. Số đơn đã hủy (Cancelled)
            using (var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM orders WHERE status = 'Cancelled'", conn))
            {
                var val = await cmd.ExecuteScalarAsync();
                kpi.CancelledOrders = Convert.ToInt32(val ?? 0);
            }

            // 7. Tổng số khách hàng hoạt động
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

            return kpi;
        }

        /// <summary>
        /// Thống kê doanh thu theo ngày (lấy các ngày có phát sinh đơn gần nhất, không bị giới hạn cứng 7 ngày).
        /// </summary>
        public async Task<List<DailyRevenue>> GetRevenueByDayAsync(int limitDays = 15)
        {
            var list = new List<DailyRevenue>();
            using var conn = CreateConnection();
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
            cmd.Parameters.AddWithValue("limit", limitDays);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new DailyRevenue
                {
                    DateString = reader.GetString(0),
                    Revenue = Convert.ToDecimal(reader.GetValue(1)),
                    OrderCount = Convert.ToInt32(reader.GetValue(2))
                });
            }

            return list;
        }

        /// <summary>
        /// Thống kê doanh thu theo từng tháng trong bảng orders.
        /// </summary>
        public async Task<List<MonthlyRevenue>> GetRevenueByMonthAsync()
        {
            var list = new List<MonthlyRevenue>();
            using var conn = CreateConnection();
            await conn.OpenAsync();

            string sql = @"
                SELECT TO_CHAR(order_date, 'MM/YYYY') AS report_month,
                       COALESCE(SUM(total_amount), 0) AS revenue,
                       COUNT(order_id) AS orders_count
                FROM orders
                WHERE status <> 'Cancelled'
                GROUP BY TO_CHAR(order_date, 'MM/YYYY'), TO_CHAR(order_date, 'YYYY-MM')
                ORDER BY TO_CHAR(order_date, 'YYYY-MM') DESC
                LIMIT 12";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new MonthlyRevenue
                {
                    MonthString = reader.GetString(0),
                    Revenue = Convert.ToDecimal(reader.GetValue(1)),
                    OrderCount = Convert.ToInt32(reader.GetValue(2))
                });
            }

            return list;
        }

        /// <summary>
        /// Lấy Top sản phẩm bán chạy nhất từ order_items của các đơn không bị hủy.
        /// </summary>
        public async Task<List<TopSellingProduct>> GetTopSellingProductsAsync(int limit = 5)
        {
            var list = new List<TopSellingProduct>();
            using var conn = CreateConnection();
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
                list.Add(new TopSellingProduct
                {
                    Rank = rank++,
                    ProductId = Convert.ToInt32(reader.GetValue(0)),
                    ProductName = reader.GetString(1),
                    CategoryName = reader.GetString(2),
                    TotalQuantity = Convert.ToInt32(reader.GetValue(3)),
                    TotalRevenue = Convert.ToDecimal(reader.GetValue(4))
                });
            }

            return list;
        }

        /// <summary>
        /// Thống kê số lượng đơn hàng và tổng tiền theo từng trạng thái.
        /// Hiển thị đầy đủ 5 trạng thái chuẩn của OrderStatusHelper (Pending, Confirmed, Shipping, Completed, Cancelled).
        /// Khớp 100% với số đếm trên các Tab của trang Quản lý Đơn hàng (OrdersPage).
        /// </summary>
        public async Task<List<OrderStatusStatistic>> GetOrderStatusStatisticsAsync()
        {
            var rawList = new Dictionary<string, (int Count, decimal Total)>(StringComparer.OrdinalIgnoreCase);

            using var conn = CreateConnection();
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

            // Luôn hiển thị đầy đủ 5 trạng thái theo đúng thứ tự quy trình
            var orderedStatuses = new[]
            {
                (OrderStatusHelper.Pending,   "#FFF3DC", "#D97706"), // Chờ xác nhận
                (OrderStatusHelper.Confirmed, "#F1EAFF", "#7C4DFF"), // Đã xác nhận
                (OrderStatusHelper.Shipping,  "#E0F2FE", "#0284C7"), // Đang giao
                (OrderStatusHelper.Completed, "#DCFCE7", "#16A34A"), // Hoàn thành
                (OrderStatusHelper.Cancelled, "#FEE2E2", "#DC2626")  // Đã hủy
            };

            var result = new List<OrderStatusStatistic>();
            foreach (var (status, bg, fg) in orderedStatuses)
            {
                int count = rawList.TryGetValue(status, out var val) ? val.Count : 0;
                decimal total = rawList.TryGetValue(status, out var val2) ? val2.Total : 0;

                result.Add(new OrderStatusStatistic
                {
                    Status = status,
                    DisplayName = OrderStatusHelper.ToVietnamese(status),
                    Count = count,
                    TotalAmount = total,
                    BadgeBackground = bg,
                    BadgeForeground = fg
                });
            }

            return result;
        }

        /// <summary>
        /// Thống kê doanh thu và số lượng đơn theo từng phương thức thanh toán (Tiền mặt, Chuyển khoản, Thẻ).
        /// </summary>
        public async Task<List<PaymentMethodStatistic>> GetPaymentMethodStatisticsAsync()
        {
            var list = new List<PaymentMethodStatistic>();
            using var conn = CreateConnection();
            await conn.OpenAsync();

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

                list.Add(new PaymentMethodStatistic
                {
                    Method = method,
                    DisplayName = displayName,
                    Count = count,
                    TotalAmount = total,
                    BadgeBackground = bg,
                    BadgeForeground = fg
                });
            }

            return list;
        }
    }
}
