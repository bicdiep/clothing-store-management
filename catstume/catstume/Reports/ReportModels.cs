using System;

namespace catstume.Reports
{
    /// <summary>
    /// Thống kê doanh thu theo ngày.
    /// </summary>
    public class DailyRevenue
    {
        public string DateString { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public string RevenueFormatted => string.Format("{0:N0} đ", Revenue);
    }

    /// <summary>
    /// Thống kê doanh thu theo tháng.
    /// </summary>
    public class MonthlyRevenue
    {
        public string MonthString { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
        public string RevenueFormatted => string.Format("{0:N0} đ", Revenue);
    }

    /// <summary>
    /// Thống kê top sản phẩm bán chạy nhất.
    /// </summary>
    public class TopSellingProduct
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
    /// Thống kê số lượng đơn hàng theo trạng thái.
    /// </summary>
    public class OrderStatusStatistic
    {
        public string Status { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        public string TotalAmountFormatted => string.Format("{0:N0} đ", TotalAmount);
        public string BadgeBackground { get; set; } = "#F1F5F9";
        public string BadgeForeground { get; set; } = "#475569";
    }

    /// <summary>
    /// Thống kê theo phương thức thanh toán.
    /// </summary>
    public class PaymentMethodStatistic
    {
        public string Method { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal TotalAmount { get; set; }
        public string TotalAmountFormatted => string.Format("{0:N0} đ", TotalAmount);
        public string BadgeBackground { get; set; } = "#F1F5F9";
        public string BadgeForeground { get; set; } = "#475569";
    }

    /// <summary>
    /// Chỉ số tổng quan (KPIs) của cửa hàng.
    /// </summary>
    public class SummaryKpi
    {
        /// <summary>Doanh thu thực tế (chỉ tính các đơn Hoàn thành - Completed)</summary>
        public decimal CompletedRevenue { get; set; }

        /// <summary>Tổng doanh số dự kiến (tất cả đơn trừ đơn Đã hủy - Cancelled)</summary>
        public decimal TotalRevenue { get; set; }

        /// <summary>Tổng số lượng tất cả các đơn hàng</summary>
        public int TotalOrders { get; set; }

        /// <summary>Số đơn đã hoàn thành</summary>
        public int CompletedOrders { get; set; }

        /// <summary>Số đơn đang xử lý (Chờ xác nhận, Đã xác nhận, Đang giao)</summary>
        public int ProcessingOrders { get; set; }

        /// <summary>Số đơn đã hủy</summary>
        public int CancelledOrders { get; set; }

        /// <summary>Số khách hàng đang hoạt động</summary>
        public int TotalCustomers { get; set; }

        /// <summary>Số biến thể sản phẩm tồn kho &lt;= 5</summary>
        public int LowStockCount { get; set; }

        public string CompletedRevenueFormatted => string.Format("{0:N0} đ", CompletedRevenue);
        public string TotalRevenueFormatted => string.Format("{0:N0} đ", TotalRevenue);
    }
}
