using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using catstume.Api.Data;
using catstume.Core.Enums;

namespace catstume.Api.Services.Ai.Tools
{
    /// <summary>
    /// D13 - Tool AI truy vấn báo cáo doanh số, KPI tổng quan, doanh thu theo ngày/tháng và top sản phẩm bán chạy.
    /// Tích hợp vào AI Core K14, kiểm tra phân quyền chặt chẽ theo JWT Role:
    /// - Admin, Manager: Toàn quyền xem báo cáo toàn hệ thống (kpi, daily, monthly, best_selling, my_sales).
    /// - Sales: Được phép xem doanh số cá nhân (my_sales) và top sản phẩm bán chạy (best_selling);
    ///          nếu hỏi doanh thu toàn quán (kpi, daily, monthly) sẽ bị từ chối quyền (denied).
    /// - Warehouse: Bị chặn tại Server RBAC Gate (không có trong AllowedRoles).
    /// </summary>
    public sealed class GetSalesReportTool : IAiTool
    {
        private static readonly UserRole[] Roles = { UserRole.Admin, UserRole.Manager, UserRole.Sales };

        private readonly IDbConnectionFactory _factory;

        public GetSalesReportTool(IDbConnectionFactory factory)
        {
            _factory = factory;
        }

        public string Name => "get_sales_report";

        public string Description =>
            "Truy vấn báo cáo kinh doanh của cửa hàng gồm: KPI doanh thu tổng quan ('kpi'), doanh thu theo ngày ('revenue_daily'), " +
            "doanh thu theo tháng ('revenue_monthly'), top sản phẩm bán chạy ('best_selling') hoặc doanh số của chính nhân viên ('my_sales'). " +
            "Phân quyền: Admin và Manager xem được toàn bộ. Nhân viên Sales chỉ xem được doanh số cá nhân ('my_sales') hoặc top sản phẩm bán chạy ('best_selling') để tư vấn khách; " +
            "nếu Sales yêu cầu doanh thu toàn quán sẽ bị từ chối quyền. Warehouse không có quyền dùng công cụ này.";

        public IReadOnlyCollection<UserRole> AllowedRoles => Roles;
        public bool IsProposalOnly => false;

        public object ParametersSchema => new
        {
            type = "object",
            properties = new
            {
                reportType = new
                {
                    type = "string",
                    description = "Loại báo cáo cần lấy: 'kpi' (tổng quan doanh thu và số đơn), 'revenue_daily' (theo ngày), 'revenue_monthly' (theo tháng), 'best_selling' (top bán chạy), 'my_sales' (doanh số cá nhân của nhân viên). Mặc định là 'kpi'.",
                    @enum = new[] { "kpi", "revenue_daily", "revenue_monthly", "best_selling", "my_sales" }
                },
                days = new { type = "integer", description = "Số ngày gần nhất cho báo cáo revenue_daily (mặc định 7, từ 1 đến 90)." },
                months = new { type = "integer", description = "Số tháng gần nhất cho báo cáo revenue_monthly (mặc định 12, từ 1 đến 36)." },
                limit = new { type = "integer", description = "Số lượng sản phẩm bán chạy tối đa cho best_selling (mặc định 5, từ 1 đến 20)." }
            }
        };

        public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct = default)
        {
            string reportType = AiToolArgumentParser.GetString(arguments, "reportType")?.Trim().ToLowerInvariant() ?? "kpi";

            // Kiểm tra phân quyền chi tiết cho vai trò Sales
            if (user.Role == UserRole.Sales)
            {
                if (reportType != "my_sales" && reportType != "best_selling")
                {
                    string denyMsg = "Vai trò Sales chỉ được phép tra cứu doanh số bán hàng của chính mình (my_sales) hoặc danh sách sản phẩm bán chạy (best_selling). Bạn không có quyền truy cập báo cáo doanh thu toàn hệ thống.";
                    return AiToolExecutionResult.Denied(denyMsg);
                }
            }

            await using var conn = await _factory.OpenConnectionAsync();

            switch (reportType)
            {
                case "best_selling":
                {
                    int limit = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "limit") ?? 5, 1, 20);
                    const string sql = @"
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

                    var topProducts = new List<object>();
                    using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct))
                    {
                        topProducts.Add(new
                        {
                            productId = reader.GetInt32(0),
                            name = reader.GetString(1),
                            categoryName = reader.GetString(2),
                            totalQty = Convert.ToInt32(reader.GetValue(3)),
                            totalRevenue = Convert.ToDecimal(reader.GetValue(4))
                        });
                    }

                    var payload = new
                    {
                        reportType = "best_selling",
                        limit,
                        count = topProducts.Count,
                        topProducts
                    };

                    return AiToolExecutionResult.Ok(payload, $"Đã lấy danh sách top {topProducts.Count} sản phẩm bán chạy nhất.");
                }

                case "my_sales":
                {
                    if (user.UserId == Guid.Empty)
                    {
                        return AiToolExecutionResult.Denied("Không xác định được danh tính nhân viên từ token.");
                    }

                    const string sql = @"
                        SELECT 
                            COUNT(order_id) AS total_orders,
                            COUNT(CASE WHEN status = 'Completed' THEN 1 END) AS completed_orders,
                            COUNT(CASE WHEN status IN ('Pending', 'Confirmed', 'Shipping') THEN 1 END) AS processing_orders,
                            COUNT(CASE WHEN status = 'Cancelled' THEN 1 END) AS cancelled_orders,
                            COALESCE(SUM(CASE WHEN status = 'Completed' THEN total_amount ELSE 0 END), 0) AS completed_revenue,
                            COALESCE(SUM(CASE WHEN status <> 'Cancelled' THEN total_amount ELSE 0 END), 0) AS total_revenue
                        FROM orders
                        WHERE created_by = @userId";

                    using var cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("userId", user.UserId);

                    using var reader = await cmd.ExecuteReaderAsync(ct);
                    object mySales;
                    if (await reader.ReadAsync(ct))
                    {
                        mySales = new
                        {
                            userId = user.UserId,
                            userName = user.Username,
                            totalOrders = Convert.ToInt32(reader.GetValue(0)),
                            completedOrders = Convert.ToInt32(reader.GetValue(1)),
                            processingOrders = Convert.ToInt32(reader.GetValue(2)),
                            cancelledOrders = Convert.ToInt32(reader.GetValue(3)),
                            completedRevenue = Convert.ToDecimal(reader.GetValue(4)),
                            totalRevenue = Convert.ToDecimal(reader.GetValue(5))
                        };
                    }
                    else
                    {
                        mySales = new
                        {
                            userId = user.UserId,
                            userName = user.Username,
                            totalOrders = 0,
                            completedOrders = 0,
                            processingOrders = 0,
                            cancelledOrders = 0,
                            completedRevenue = 0m,
                            totalRevenue = 0m
                        };
                    }

                    return AiToolExecutionResult.Ok(new { reportType = "my_sales", mySales }, $"Đã lấy báo cáo doanh số cá nhân của {user.Username}.");
                }

                case "revenue_daily":
                {
                    int days = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "days") ?? 7, 1, 90);
                    const string sql = @"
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

                    var dailyList = new List<object>();
                    using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct))
                    {
                        dailyList.Add(new
                        {
                            reportDate = reader.GetString(0),
                            revenue = Convert.ToDecimal(reader.GetValue(1)),
                            ordersCount = Convert.ToInt32(reader.GetValue(2))
                        });
                    }

                    return AiToolExecutionResult.Ok(new { reportType = "revenue_daily", days, dailyRevenue = dailyList }, $"Đã lấy doanh thu theo {dailyList.Count} ngày gần nhất.");
                }

                case "revenue_monthly":
                {
                    int months = Math.Clamp(AiToolArgumentParser.GetInt(arguments, "months") ?? 12, 1, 36);
                    const string sql = @"
                        SELECT TO_CHAR(order_date, 'MM/YYYY') AS report_month,
                               COALESCE(SUM(total_amount), 0) AS revenue,
                               COUNT(order_id) AS orders_count
                        FROM orders
                        WHERE status <> 'Cancelled'
                        GROUP BY TO_CHAR(order_date, 'MM/YYYY'), DATE_TRUNC('month', order_date)
                        ORDER BY DATE_TRUNC('month', order_date) DESC
                        LIMIT @limit";

                    using var cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("limit", months);

                    var monthlyList = new List<object>();
                    using var reader = await cmd.ExecuteReaderAsync(ct);
                    while (await reader.ReadAsync(ct))
                    {
                        monthlyList.Add(new
                        {
                            reportMonth = reader.GetString(0),
                            revenue = Convert.ToDecimal(reader.GetValue(1)),
                            ordersCount = Convert.ToInt32(reader.GetValue(2))
                        });
                    }

                    return AiToolExecutionResult.Ok(new { reportType = "revenue_monthly", months, monthlyRevenue = monthlyList }, $"Đã lấy doanh thu theo {monthlyList.Count} tháng gần nhất.");
                }

                case "kpi":
                default:
                {
                    const string sql = @"
                        SELECT 
                            COALESCE(SUM(CASE WHEN status = 'Completed' THEN total_amount ELSE 0 END), 0) AS completed_revenue,
                            COALESCE(SUM(CASE WHEN status <> 'Cancelled' THEN total_amount ELSE 0 END), 0) AS total_revenue,
                            COUNT(order_id) AS total_orders,
                            COUNT(CASE WHEN status = 'Completed' THEN 1 END) AS completed_orders,
                            COUNT(CASE WHEN status IN ('Pending', 'Confirmed', 'Shipping') THEN 1 END) AS processing_orders,
                            COUNT(CASE WHEN status = 'Cancelled' THEN 1 END) AS cancelled_orders
                        FROM orders";

                    using var cmd = new NpgsqlCommand(sql, conn);
                    using var reader = await cmd.ExecuteReaderAsync(ct);

                    object kpi;
                    if (await reader.ReadAsync(ct))
                    {
                        kpi = new
                        {
                            completedRevenue = Convert.ToDecimal(reader.GetValue(0)),
                            totalRevenue = Convert.ToDecimal(reader.GetValue(1)),
                            totalOrders = Convert.ToInt32(reader.GetValue(2)),
                            completedOrders = Convert.ToInt32(reader.GetValue(3)),
                            processingOrders = Convert.ToInt32(reader.GetValue(4)),
                            cancelledOrders = Convert.ToInt32(reader.GetValue(5))
                        };
                    }
                    else
                    {
                        kpi = new
                        {
                            completedRevenue = 0m,
                            totalRevenue = 0m,
                            totalOrders = 0,
                            completedOrders = 0,
                            processingOrders = 0,
                            cancelledOrders = 0
                        };
                    }

                    return AiToolExecutionResult.Ok(new { reportType = "kpi", kpi }, "Đã lấy chỉ số KPI doanh thu tổng quan của cửa hàng.");
                }
            }
        }
    }
}
