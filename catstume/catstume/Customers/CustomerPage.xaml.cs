using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using catstume.Services;
using catstume.Shared;
using catstume.UI;

namespace catstume.Customers
{
    public sealed partial class CustomerPage : Page
    {
        private readonly CustomerService _service = new CustomerService();
        private int _editingId = 0; // 0 = đang thêm mới
        private int _newCustomerId = 0; // khách vừa thêm: ghim lên đầu danh sách + icon NEW
        private bool _isBusy = false;   // đang chờ API Lưu/Xóa: chặn bấm đúp gửi 2 request

        public CustomerPage()
        {
            InitializeComponent();
            Loaded += async (s, e) =>
            {
                ProductCardFactory.AttachGlassElevation(listCard, 8f);
                ProductCardFactory.AttachGlassElevation(formCard, 8f);
                ProductCardFactory.AttachTactilePress(btnAddNew, 2.2, 6f);
                ProductCardFactory.AttachTactilePress(btnSearch, 2.2, 6f);
                ProductCardFactory.AttachTactilePress(btnSave, 2.2, 6f);
                await LoadDataAsync();
            };
        }

        // ---------- Hộp thoại (qua DialogHelper) ----------

        private Task ShowMessageAsync(string title, string message) =>
            DialogHelper.ShowSuccessAsync(message, title, XamlRoot);

        private Task<bool> ConfirmAsync(string title, string message) =>
            DialogHelper.ShowConfirmAsync(message, title, "Đồng ý", "Hủy", XamlRoot);

        /// <summary>Lấy nội dung lỗi dễ hiểu: lỗi từ API (401/403/404/500/mất mạng) dùng Detail của server.</summary>
        private static string ErrorText(Exception ex) => ex is ApiException api ? api.Detail : ex.Message;

        /// <summary>
        /// 401: MainWindow đã báo "Phiên làm việc hết hạn" và đưa về trang đăng nhập, không báo lỗi thêm.
        /// Phải bắt rồi return (không dùng catch ... when) để lỗi không thoát ra async void làm crash app.
        /// </summary>
        private static bool IsUnauthorized(Exception ex) => ex is ApiException { StatusCode: 401 };

        /// <summary>Bật/tắt nút Lưu, Xóa trong lúc chờ API.</summary>
        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            btnSave.IsEnabled = !busy;
            btnDelete.IsEnabled = !busy && _editingId != 0;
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
                var list = await _service.SearchAsync(keyword, isActive);
                lvCustomers.ItemsSource = BuildRows(list);
                txtResultCount.Text = $"{list.Count} khách hàng";
                emptyState.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                await DialogHelper.ShowErrorAsync("Không tải được danh sách khách hàng:\n" + ErrorText(ex), "Lỗi", XamlRoot);
            }
        }

        /// <summary>STT tăng dần 1..n theo mã; khách vừa thêm được đưa lên đầu kèm cờ NEW.</summary>
        private List<CustomerRow> BuildRows(List<Customer> list)
        {
            var rows = list.OrderBy(c => c.CustomerId)
                           .Select((c, i) => new CustomerRow(c, i + 1, c.CustomerId == _newCustomerId))
                           .ToList();
            var fresh = rows.FirstOrDefault(r => r.IsNew);
            if (fresh != null)
            {
                rows.Remove(fresh);
                rows.Insert(0, fresh);
            }
            return rows;
        }

        private void ClearForm()
        {
            _editingId = 0;
            txtName.Text = txtPhone.Text = txtEmail.Text = txtAddress.Text = "";
            chkActive.IsChecked = true;
            lvCustomers.SelectedItem = null;
            UpdateFormMode();
            txtName.Focus(FocusState.Programmatic);
        }

        private void lvCustomers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvCustomers.SelectedItem is CustomerRow row)
            {
                var c = row.Customer;
                _editingId = c.CustomerId;
                txtName.Text = c.FullName;
                txtPhone.Text = c.Phone;
                txtEmail.Text = c.Email;
                txtAddress.Text = c.Address;
                chkActive.IsChecked = c.IsActive;
                UpdateFormMode();
            }
        }

        /// <summary>Đổi tiêu đề form và bật/tắt nút Xóa theo chế độ thêm mới / chỉnh sửa.</summary>
        private void UpdateFormMode()
        {
            bool editing = _editingId != 0;
            txtFormTitle.Text = editing ? "Chỉnh sửa khách hàng" : "Thêm khách hàng mới";
            txtFormHint.Text = editing ? $"Mã khách hàng #{_editingId}" : "Nhập thông tin rồi bấm Lưu";
            iconForm.Glyph = editing ? "" : "";
            btnDelete.IsEnabled = editing && !_isBusy;
            btnHistory.IsEnabled = editing;
        }

        // ---------- Nút bấm ----------

        private void btnHistory_Click(object sender, RoutedEventArgs e)
        {
            if (_editingId != 0) Frame.Navigate(typeof(CustomerHistoryPage), _editingId);
        }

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
            if (_isBusy) return;

            var c = new Customer
            {
                CustomerId = _editingId,
                FullName = txtName.Text,
                Phone = txtPhone.Text,
                Email = txtEmail.Text,
                Address = txtAddress.Text,
                IsActive = chkActive.IsChecked == true
            };

            SetBusy(true);
            try
            {
                var errors = await _service.SaveAsync(c);
                if (errors.Count > 0)
                {
                    await DialogHelper.ShowErrorAsync(string.Join("\n", errors), "Dữ liệu chưa hợp lệ", XamlRoot);
                    return;
                }
                if (c.CustomerId != 0 && _editingId == 0) _newCustomerId = c.CustomerId;
                await LoadDataAsync();
                ClearForm();
                await ShowMessageAsync("Thành công", "Đã lưu khách hàng.");
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                await DialogHelper.ShowErrorAsync("Lỗi khi lưu:\n" + ErrorText(ex), "Lỗi", XamlRoot);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;
            if (_editingId == 0)
            {
                await ShowMessageAsync("Thông báo", "Hãy chọn một khách hàng trong danh sách.");
                return;
            }

            try
            {
                int id = _editingId;
                // Server tự quyết định: chưa có đơn thì xóa hẳn, đã có đơn thì chuyển sang NGƯNG (soft delete)
                string question = "Xóa khách hàng này?\nNếu khách đã có đơn hàng, khách sẽ được chuyển sang trạng thái NGƯNG thay vì xóa hẳn.";

                if (!await ConfirmAsync("Xác nhận", question)) return;

                SetBusy(true);
                var result = await _service.DeleteAsync(id);
                if (id == _newCustomerId) _newCustomerId = 0;
                await LoadDataAsync();
                ClearForm();
                await ShowMessageAsync("Thành công",
                    result == DeleteResult.Deleted
                        ? "Đã xóa khách hàng."
                        : "Đã chuyển khách sang trạng thái ngưng.");
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                await DialogHelper.ShowErrorAsync("Lỗi khi xóa:\n" + ErrorText(ex), "Lỗi", XamlRoot);
            }
            finally
            {
                if (_isBusy) SetBusy(false);
            }
        }
    }
}
