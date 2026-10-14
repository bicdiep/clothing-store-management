using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace catstume.Customers
{
    public sealed partial class CustomerPage : Page
    {
        private readonly CustomerService _service = new CustomerService();
        private int _editingId = 0; // 0 = đang thêm mới

        public CustomerPage()
        {
            InitializeComponent();
            Loaded += async (s, e) => await LoadDataAsync();
        }

        // ---------- Hộp thoại (WinUI không có MessageBox) ----------

        private async Task ShowMessageAsync(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                CloseButtonText = "OK",
                XamlRoot = this.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async Task<bool> ConfirmAsync(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                PrimaryButtonText = "Đồng ý",
                CloseButtonText = "Hủy",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.XamlRoot
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }

        // ---------- Dữ liệu ----------

        /// <summary>Tải danh sách theo ô tìm kiếm và bộ lọc trạng thái hiện tại.</summary>
        private async Task LoadDataAsync()
        {
            string keyword = txtSearch.Text;
            bool? isActive = cboStatus.SelectedIndex switch
            {
                1 => true,   // Đang hoạt động
                2 => false,  // Ngưng
                _ => null    // Tất cả
            };

            try
            {
                var list = await Task.Run(() => _service.Search(keyword, isActive));
                lvCustomers.ItemsSource = list;
                txtResultCount.Text = $"{list.Count} khách hàng";
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Lỗi", "Không tải được danh sách khách hàng:\n" + ex.Message);
            }
        }

        private void ClearForm()
        {
            _editingId = 0;
            txtName.Text = txtPhone.Text = txtEmail.Text = txtAddress.Text = "";
            chkActive.IsChecked = true;
            lvCustomers.SelectedItem = null;
            txtName.Focus(FocusState.Programmatic);
        }

        private void lvCustomers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvCustomers.SelectedItem is Customer c)
            {
                _editingId = c.CustomerId;
                txtName.Text = c.FullName;
                txtPhone.Text = c.Phone;
                txtEmail.Text = c.Email;
                txtAddress.Text = c.Address;
                chkActive.IsChecked = c.IsActive;
            }
        }

        // ---------- Nút bấm ----------

        private void btnNew_Click(object sender, RoutedEventArgs e) => ClearForm();

        private async void btnReload_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

        // ---------- Tìm kiếm ----------

        private async void btnSearch_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async void txtSearch_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter) await LoadDataAsync();
        }

        private async void cboStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Sự kiện này chạy cả lúc trang đang khởi tạo, khi đó chưa cần tải
            if (!IsLoaded) return;
            await LoadDataAsync();
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            var c = new Customer
            {
                CustomerId = _editingId,
                FullName = txtName.Text,
                Phone = txtPhone.Text,
                Email = txtEmail.Text,
                Address = txtAddress.Text,
                IsActive = chkActive.IsChecked == true
            };

            try
            {
                var errors = await Task.Run(() => _service.Save(c));
                if (errors.Count > 0)
                {
                    await ShowMessageAsync("Dữ liệu chưa hợp lệ", string.Join("\n", errors));
                    return;
                }
                await LoadDataAsync();
                ClearForm();
                await ShowMessageAsync("Thành công", "Đã lưu khách hàng.");
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Lỗi", "Lỗi khi lưu:\n" + ex.Message);
            }
        }

        private async void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_editingId == 0)
            {
                await ShowMessageAsync("Thông báo", "Hãy chọn một khách hàng trong danh sách.");
                return;
            }

            try
            {
                int id = _editingId;
                bool hasOrders = await Task.Run(() => _service.HasOrders(id));
                string question = hasOrders
                    ? "Khách này đã có đơn hàng nên không thể xóa hẳn.\nChuyển sang trạng thái NGƯNG?"
                    : "Xóa khách hàng này? Thao tác không thể hoàn tác.";

                if (!await ConfirmAsync("Xác nhận", question)) return;

                var result = await Task.Run(() => _service.Delete(id));
                await LoadDataAsync();
                ClearForm();
                await ShowMessageAsync("Thành công",
                    result == DeleteResult.Deleted
                        ? "Đã xóa khách hàng."
                        : "Đã chuyển khách sang trạng thái ngưng.");
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Lỗi", "Lỗi khi xóa:\n" + ex.Message);
            }
        }
    }
}