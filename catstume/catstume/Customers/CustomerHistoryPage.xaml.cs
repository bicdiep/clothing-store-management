using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using catstume.Orders.Models;
using catstume.Shared;
using catstume.UI;

namespace catstume.Customers
{
    /// <summary>Lịch sử mua hàng và tổng chi tiêu của một khách. Điều hướng với tham số là CustomerId (int).</summary>
    public sealed partial class CustomerHistoryPage : Page
    {
        private readonly CustomerService _customerService = new CustomerService();
        private readonly CustomerHistoryService _historyService = new CustomerHistoryService();
        private int _customerId;

        public CustomerHistoryPage()
        {
            InitializeComponent();
            Loaded += async (s, e) =>
            {
                ProductCardFactory.AttachGlassElevation(listCard, 8f);
                ProductCardFactory.AttachGlassElevation(cardTotal, 6f);
                ProductCardFactory.AttachGlassElevation(cardValid, 6f);
                ProductCardFactory.AttachGlassElevation(cardCancelled, 6f);
                ProductCardFactory.AttachGlassElevation(cardLast, 6f);
                ProductCardFactory.AttachTactilePress(btnReload, 2.2, 6f);
                await LoadDataAsync();
            };
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is int id) _customerId = id;
        }

        private async Task LoadDataAsync()
        {
            if (_customerId == 0)
            {
                await DialogHelper.ShowInfoAsync("Hãy chọn một khách hàng để xem lịch sử mua.", "Thông báo", XamlRoot);
                return;
            }

            try
            {
                int id = _customerId;
                var customer = await _customerService.GetByIdAsync(id);
                if (customer == null)
                {
                    await DialogHelper.ShowInfoAsync($"Không tìm thấy khách hàng với mã #{id} (có thể đã bị xóa).", "Thông báo", XamlRoot);
                    return;
                }

                txtCustomerName.Text = customer.FullName;
                txtCustomerCode.Text = "Mã KH #" + customer.CustomerId;
                txtCustomerContact.Text = string.IsNullOrWhiteSpace(customer.Email)
                    ? customer.Phone
                    : customer.Phone + "  •  " + customer.Email;

                // Hai request độc lập: chạy song song để giảm thời gian tải
                var ordersTask = _historyService.GetOrdersAsync(id);
                var spendingTask = _historyService.GetSpendingAsync(id);
                await Task.WhenAll(ordersTask, spendingTask);
                var orders = ordersTask.Result;
                var spending = spendingTask.Result;

                txtTotalSpent.Text = Money.Format(spending.TotalSpent);
                txtValidCount.Text = spending.ValidOrderCount.ToString();
                txtCancelledCount.Text = spending.CancelledOrderCount.ToString();
                txtLastOrder.Text = spending.LastOrderDate?.ToString("dd/MM/yyyy") ?? "—";

                // STT 1..n theo thứ tự hiển thị (đơn mới nhất trước)
                lvOrders.ItemsSource = orders.Select((o, i) => new CustomerOrderRow(o, i + 1)).ToList();
                emptyState.Visibility = orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (catstume.Services.ApiException ex) when (ex.StatusCode == 401)
            {
                // MainWindow đã báo "Phiên làm việc hết hạn" và đưa về trang đăng nhập
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync("Không tải được lịch sử mua hàng:\n" + (ex is catstume.Services.ApiException api ? api.Detail : ex.Message), "Đã xảy ra lỗi", XamlRoot);
            }
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private async void btnReload_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();
    }
}
