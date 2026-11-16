using System;

namespace catstume.Core.DTOs.Reports
{
    /// <summary>
    /// Thống kê chỉ số KPI tổng quan cửa hàng.
    /// </summary>
    public class SummaryKpiDto
    {
        /// <summary>Doanh thu thực tế (chỉ tính đơn Hoàn thành - Completed)</summary>
        public decimal CompletedRevenue { get; set; }

        /// <summary>Doanh thu tạm tính (tất cả các đơn trừ đơn Đã hủy - Cancelled)</summary>
        public decimal TotalRevenue { get; set; }

        /// <summary>Tổng số lượng tất cả các đơn hàng</summary>
        public int TotalOrders { get; set; }

        /// <summary>Số đơn đã hoàn thành</summary>
        public int CompletedOrders { get; set; }

        /// <summary>Số đơn đang xử lý (Pending + Confirmed + Shipping)</summary>
        public int ProcessingOrders { get; set; }

        /// <summary>Số đơn đã hủy</summary>
        public int CancelledOrders { get; set; }

        /// <summary>Số khách hàng đang hoạt động</summary>
        public int TotalCustomers { get; set; }

        /// <summary>Số biến thể tồn kho &lt;= 5</summary>
        public int LowStockCount { get; set; }

        public string CompletedRevenueFormatted => string.Format("{0:N0} đ", CompletedRevenue);
        public string TotalRevenueFormatted => string.Format("{0:N0} đ", TotalRevenue);
    }

    /// <summary>
    /// Thống kê doanh thu theo ngày.
    /// </summary>
    public class DailyRevenueDto
    {
        public string DateString { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public string RevenueFormatted => string.Format("{0:N0} đ", Revenue);
    }

    /// <summary>
    /// Thống kê doanh thu theo tháng.
    /// </summary>
    public class MonthlyRevenueDto
    {
        public string MonthString { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public string RevenueFormatted => string.Format("{0:N0} đ", Revenue);
    }

    /// <summary>
    /// Thống kê top sản phẩm bán chạy nhất.
    /// </summary>
    public class TopSellingProductDto
    {
        public int Rank { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
        public string RevenueFormatted => string.Format("{0:N0} đ", TotalRevenue);
    }

    /// <summary>
    /// Thống kê số lượng và tổng tiền đơn hàng theo trạng thái.
    /// </summary>
    public class OrderStatusStatDto
    {
        public string Status { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        public string TotalAmountFormatted => string.Format("{0:N0} đ", TotalAmount);
        public string BadgeBackground { get; set; } = "#F1F5F9";
        public string BadgeForeground { get; set; } = "#475569";
    }
}
