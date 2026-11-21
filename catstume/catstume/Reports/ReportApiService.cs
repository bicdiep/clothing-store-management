using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Core.DTOs.Reports;
using catstume.Services;

namespace catstume.Reports
{
    /// <summary>
    /// Service giao tiếp với Web API Reports dành cho WinUI Client.
    /// Giúp Dashboard và các màn hình Báo cáo lấy số liệu qua Web API.
    /// </summary>
    public class ReportApiService
    {
        private readonly IApiClient _apiClient;

        public ReportApiService(IApiClient? apiClient = null)
        {
            _apiClient = apiClient ?? ApiClient.Instance;
        }

        /// <summary>
        /// Lấy các chỉ số KPI tổng quan từ Web API.
        /// </summary>
        public async Task<SummaryKpiDto?> GetSummaryKpiAsync()
        {
            return await _apiClient.GetAsync<SummaryKpiDto>("reports/kpi");
        }

        /// <summary>
        /// Lấy doanh thu theo ngày từ Web API (mặc định 7 ngày gần nhất).
        /// </summary>
        public async Task<List<DailyRevenueDto>> GetRevenueByDayAsync(int days = 7)
        {
            var res = await _apiClient.GetAsync<List<DailyRevenueDto>>($"reports/revenue/daily?days={days}");
            return res ?? new List<DailyRevenueDto>();
        }

        /// <summary>
        /// Lấy doanh thu theo tháng từ Web API.
        /// </summary>
        public async Task<List<MonthlyRevenueDto>> GetRevenueByMonthAsync(int months = 12)
        {
            var res = await _apiClient.GetAsync<List<MonthlyRevenueDto>>($"reports/revenue/monthly?months={months}");
            return res ?? new List<MonthlyRevenueDto>();
        }

        /// <summary>
        /// Lấy Top sản phẩm bán chạy nhất từ Web API (mặc định top 4).
        /// </summary>
        public async Task<List<TopSellingProductDto>> GetTopSellingProductsAsync(int limit = 4)
        {
            var res = await _apiClient.GetAsync<List<TopSellingProductDto>>($"reports/best-selling?limit={limit}");
            return res ?? new List<TopSellingProductDto>();
        }

        /// <summary>
        /// Lấy thống kê số lượng đơn và tổng tiền theo 5 trạng thái từ Web API.
        /// </summary>
        public async Task<List<OrderStatusStatDto>> GetOrderStatusStatsAsync()
        {
            var res = await _apiClient.GetAsync<List<OrderStatusStatDto>>("reports/orders/status");
            return res ?? new List<OrderStatusStatDto>();
        }

        /// <summary>
        /// Lấy thống kê doanh thu và số lượng đơn theo phương thức thanh toán từ Web API.
        /// </summary>
        public async Task<List<PaymentMethodStatDto>> GetPaymentMethodStatsAsync()
        {
            var res = await _apiClient.GetAsync<List<PaymentMethodStatDto>>("reports/payment-methods");
            return res ?? new List<PaymentMethodStatDto>();
        }

        /// <summary>
        /// Lấy thống kê doanh số theo nhân viên từ Web API (Admin, Manager).
        /// </summary>
        public async Task<List<StaffSalesDto>> GetStaffSalesAsync()
        {
            var res = await _apiClient.GetAsync<List<StaffSalesDto>>("reports/staff-sales");
            return res ?? new List<StaffSalesDto>();
        }

        /// <summary>
        /// Lấy báo cáo doanh số cá nhân của nhân viên đang đăng nhập từ Web API (Sales).
        /// Hỗ trợ lọc theo khoảng thời gian tùy chọn.
        /// </summary>
        public async Task<MySalesSummaryDto?> GetMySalesAsync(System.DateTime? fromDate = null, System.DateTime? toDate = null)
        {
            var query = new List<string>();
            if (fromDate.HasValue) query.Add($"fromDate={fromDate.Value:yyyy-MM-ddTHH:mm:ss}");
            if (toDate.HasValue) query.Add($"toDate={toDate.Value:yyyy-MM-ddTHH:mm:ss}");

            var endpoint = "reports/my-sales";
            if (query.Count > 0)
            {
                endpoint += "?" + string.Join("&", query);
            }

            return await _apiClient.GetAsync<MySalesSummaryDto>(endpoint);
        }
    }
}
