using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core.DTOs;
using catstume.Services;
using catstume.Shared;
using catstume.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace catstume.Users
{
    /// <summary>
    /// U13 - Màn hình quản lý người dùng (chỉ Admin): danh sách, thêm, khóa/mở, đặt lại mật khẩu, gán vai trò.
    /// Ẩn menu chỉ là UX; server vẫn trả 403 cho vai trò khác (trang hiển thị thông báo không có quyền).
    /// </summary>
    public sealed partial class UsersPage : Page
    {
        private readonly UserService _service = new UserService();
        private UserDto? _selected;     // null = đang ở chế độ thêm mới
        private bool _isBusy = false;   // đang chờ API: chặn bấm đúp gửi 2 request

        public UsersPage()
        {
            InitializeComponent();
            foreach (string role in UserService.Roles)
            {
                cboNewRole.Items.Add(new ComboBoxItem { Content = UserService.RoleDisplayName(role), Tag = role });
                cboEditRole.Items.Add(new ComboBoxItem { Content = UserService.RoleDisplayName(role), Tag = role });
            }

            Loaded += async (s, e) =>
            {
                ProductCardFactory.AttachGlassElevation(listCard, 8f);
                ProductCardFactory.AttachGlassElevation(formCard, 8f);
                ProductCardFactory.AttachTactilePress(btnAddNew, 2.2, 6f);
                ProductCardFactory.AttachTactilePress(btnSearch, 2.2, 6f);
                ProductCardFactory.AttachTactilePress(btnCreate, 2.2, 6f);
                ShowCreateMode();
                await LoadDataAsync();
            };
        }

        private static Guid? CurrentUserId => AuthService.Instance.CurrentUser?.Id;
        private bool SelectedIsSelf => _selected != null && _selected.Id == CurrentUserId;

        // ---------- Lỗi chung ----------

        private static string ErrorText(Exception ex) => ex is ApiException api ? api.Detail : ex.Message;

        /// <summary>401: MainWindow đã đưa về trang đăng nhập, không báo thêm.</summary>
        private static bool IsUnauthorized(Exception ex) => ex is ApiException { StatusCode: 401 };

        private Task ShowErrorAsync(string prefix, Exception ex)
        {
            if (ex is ApiException { StatusCode: 403 })
                return DialogHelper.ShowErrorAsync("Bạn không có quyền truy cập chức năng này.", "Truy cập bị từ chối", XamlRoot);
            return DialogHelper.ShowErrorAsync(prefix + "\n" + ErrorText(ex), "Lỗi", XamlRoot);
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            btnCreate.IsEnabled = !busy;
            btnResetPassword.IsEnabled = !busy && !SelectedIsSelf;
            btnSaveRole.IsEnabled = !busy && !SelectedIsSelf;
            btnToggleLock.IsEnabled = !busy && !SelectedIsSelf;
        }

        // ---------- Dữ liệu ----------

        /// <summary>
        /// Tải danh sách theo bộ lọc. Sau khi tải, chọn lại tài khoản reselectId (mặc định: tài khoản đang chọn)
        /// để bảng bên phải luôn khớp danh sách; nếu tài khoản đó không còn trong kết quả thì quay về form thêm mới.
        /// </summary>
        private async Task LoadDataAsync(Guid? reselectId = null)
        {
            reselectId ??= _selected?.Id;
            string? role = (cboRoleFilter.SelectedItem as ComboBoxItem)?.Tag as string;
            bool? isActive = cboStatus.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            try
            {
                var list = await _service.SearchAsync(txtSearch.Text, role, isActive);
                var rows = list.Select((u, i) => new UserRow(u, i + 1, u.Id == CurrentUserId)).ToList();
                lvUsers.ItemsSource = rows;
                txtResultCount.Text = $"{list.Count} tài khoản";
                txtEmptyTitle.Text = "Không tìm thấy tài khoản nào";
                txtEmptyHint.Text = "Thử đổi từ khóa hoặc bộ lọc";
                emptyState.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

                if (reselectId != null)
                {
                    lvUsers.SelectedItem = rows.FirstOrDefault(r => r.User.Id == reselectId);
                    if (lvUsers.SelectedItem == null) ShowCreateMode();
                }
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                if (ex is ApiException { StatusCode: 403 })
                {
                    // Không phải Admin: không hiện dữ liệu, khóa toàn bộ thao tác
                    lvUsers.ItemsSource = null;
                    txtResultCount.Text = "0 tài khoản";
                    txtEmptyTitle.Text = "Bạn không có quyền truy cập chức năng này";
                    txtEmptyHint.Text = "Chỉ Quản trị viên (Admin) được quản lý người dùng.";
                    emptyState.Visibility = Visibility.Visible;
                    formCard.Visibility = Visibility.Collapsed;
                    btnAddNew.IsEnabled = false;
                    return;
                }
                await ShowErrorAsync("Không tải được danh sách tài khoản:", ex);
            }
        }

        // ---------- Chế độ bảng bên phải ----------

        private void ShowCreateMode()
        {
            _selected = null;
            lvUsers.SelectedItem = null;
            txtUsername.Text = txtFullName.Text = txtEmail.Text = "";
            pwdPassword.Password = pwdConfirm.Password = "";
            cboNewRole.SelectedIndex = Array.IndexOf(UserService.Roles, "Sales");

            txtFormTitle.Text = "Thêm tài khoản mới";
            txtFormHint.Text = "Nhập thông tin rồi bấm Tạo tài khoản";
            iconForm.Glyph = "";
            createPanel.Visibility = Visibility.Visible;
            managePanel.Visibility = Visibility.Collapsed;
        }

        private void ShowManageMode(UserDto u)
        {
            _selected = u;
            bool self = SelectedIsSelf;

            txtFormTitle.Text = u.FullName;
            txtFormHint.Text = "@" + u.Username + " · " + UserService.RoleDisplayName(u.Role);
            iconForm.Glyph = "";
            txtInfoEmail.Text = "Email: " + (string.IsNullOrEmpty(u.Email) ? "—" : u.Email);
            txtInfoCreated.Text = "Tạo lúc: " + u.CreatedAt.ToString("dd/MM/yyyy HH:mm");
            txtInfoLastLogin.Text = "Đăng nhập gần nhất: " + (u.LastLoginAt?.ToString("dd/MM/yyyy HH:mm") ?? "chưa đăng nhập");
            txtInfoStatus.Text = "Trạng thái: " + (u.IsActive ? "Hoạt động" : "Đã khóa");

            cboEditRole.SelectedIndex = Array.IndexOf(UserService.Roles, u.Role);
            txtToggleLock.Text = u.IsActive ? "Khóa tài khoản" : "Mở khóa tài khoản";
            iconToggleLock.Glyph = u.IsActive ? "" : "";

            txtSelfNotice.Visibility = self ? Visibility.Visible : Visibility.Collapsed;
            cboEditRole.IsEnabled = !self;
            SetBusy(_isBusy); // cập nhật bật/tắt các nút theo self

            createPanel.Visibility = Visibility.Collapsed;
            managePanel.Visibility = Visibility.Visible;
        }

        private void lvUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lvUsers.SelectedItem is UserRow row) ShowManageMode(row.User);
        }

        // ---------- Tìm kiếm ----------

        private void btnNew_Click(object sender, RoutedEventArgs e) => ShowCreateMode();

        private async void btnReload_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async void btnSearch_Click(object sender, RoutedEventArgs e) => await LoadDataAsync();

        private async void txtSearch_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter) await LoadDataAsync();
        }

        private async void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Sự kiện này chạy cả lúc trang đang khởi tạo, khi đó chưa cần tải
            if (!IsLoaded) return;
            await LoadDataAsync();
        }

        // ---------- Thêm tài khoản ----------

        private async void btnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy) return;

            string username = txtUsername.Text.Trim();
            string fullName = txtFullName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string? role = (cboNewRole.SelectedItem as ComboBoxItem)?.Tag as string;

            var errors = UserService.ValidateNew(username, fullName, email, pwdPassword.Password, pwdConfirm.Password, role);
            if (errors.Count > 0)
            {
                await DialogHelper.ShowErrorAsync(string.Join("\n", errors), "Dữ liệu chưa hợp lệ", XamlRoot);
                return;
            }

            SetBusy(true);
            try
            {
                var (created, error) = await _service.CreateAsync(username, fullName, email, pwdPassword.Password, role!);
                if (error != null)
                {
                    await DialogHelper.ShowErrorAsync(error, "Không tạo được tài khoản", XamlRoot);
                    return;
                }
                await LoadDataAsync(created?.Id);
                await DialogHelper.ShowSuccessAsync($"Đã tạo tài khoản @{username}.", "Thành công", XamlRoot);
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                await ShowErrorAsync("Lỗi khi tạo tài khoản:", ex);
            }
            finally
            {
                SetBusy(false);
            }
        }

        // ---------- Gán vai trò ----------

        private async void btnSaveRole_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _selected == null || SelectedIsSelf) return;
            var user = _selected;
            string? role = (cboEditRole.SelectedItem as ComboBoxItem)?.Tag as string;
            if (role == null) return;
            if (role == user.Role)
            {
                await DialogHelper.ShowInfoAsync("Vai trò chưa thay đổi.", "Thông báo", XamlRoot);
                return;
            }

            bool ok = await DialogHelper.ShowConfirmAsync(
                $"Đổi vai trò của @{user.Username} từ {UserService.RoleDisplayName(user.Role)} sang {UserService.RoleDisplayName(role)}?\n" +
                "Người này sẽ phải đăng nhập lại để dùng quyền mới.",
                "Xác nhận đổi vai trò", "Đổi vai trò", "Hủy", XamlRoot);
            if (!ok) return;

            await RunUserActionAsync(user, () => _service.SetRoleAsync(user.Id, role), "Đã cập nhật vai trò.");
        }

        // ---------- Khóa / mở khóa ----------

        private async void btnToggleLock_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _selected == null || SelectedIsSelf) return;
            var user = _selected;
            bool lockIt = user.IsActive;

            bool ok = await DialogHelper.ShowConfirmAsync(
                lockIt
                    ? $"Khóa tài khoản @{user.Username}?\nNgười này sẽ bị đăng xuất ngay và không đăng nhập được cho tới khi được mở khóa."
                    : $"Mở khóa tài khoản @{user.Username}?",
                lockIt ? "Xác nhận khóa" : "Xác nhận mở khóa",
                lockIt ? "Khóa" : "Mở khóa", "Hủy", XamlRoot);
            if (!ok) return;

            await RunUserActionAsync(user, () => _service.SetActiveAsync(user.Id, !lockIt),
                lockIt ? "Đã khóa tài khoản." : "Đã mở khóa tài khoản.");
        }

        /// <summary>Gọi API đổi vai trò / trạng thái, rồi tải lại danh sách và giữ dòng đang chọn.</summary>
        private async Task RunUserActionAsync(UserDto user, Func<Task<(UserDto? User, string? Error)>> action, string successMessage)
        {
            SetBusy(true);
            try
            {
                var (_, error) = await action();
                if (error != null)
                {
                    await DialogHelper.ShowErrorAsync(error, "Không thực hiện được", XamlRoot);
                    return;
                }
                await LoadDataAsync(user.Id);
                await DialogHelper.ShowSuccessAsync(successMessage, "Thành công", XamlRoot);
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                await ShowErrorAsync("Lỗi khi cập nhật tài khoản:", ex);
            }
            finally
            {
                SetBusy(false);
            }
        }

        // ---------- Đặt lại mật khẩu ----------

        private async void btnResetPassword_Click(object sender, RoutedEventArgs e)
        {
            if (_isBusy || _selected == null || SelectedIsSelf) return;
            var user = _selected;

            string? newPassword = await PromptNewPasswordAsync(user);
            if (newPassword == null) return;

            SetBusy(true);
            try
            {
                string? error = await _service.ResetPasswordAsync(user.Id, newPassword);
                if (error != null)
                {
                    await DialogHelper.ShowErrorAsync(error, "Không đặt lại được mật khẩu", XamlRoot);
                    return;
                }
                await DialogHelper.ShowSuccessAsync(
                    $"Đã đặt lại mật khẩu cho @{user.Username}. Hãy báo mật khẩu mới cho nhân viên và nhắc họ đổi lại sau khi đăng nhập.",
                    "Thành công", XamlRoot);
            }
            catch (Exception ex)
            {
                if (IsUnauthorized(ex)) return;
                await ShowErrorAsync("Lỗi khi đặt lại mật khẩu:", ex);
            }
            finally
            {
                SetBusy(false);
            }
        }

        /// <summary>Hộp thoại nhập mật khẩu mới 2 lần; kiểm tra ngay trong hộp thoại. Trả null nếu hủy.</summary>
        private async Task<string?> PromptNewPasswordAsync(UserDto user)
        {
            var pwd = new PasswordBox { Header = "Mật khẩu mới", PlaceholderText = "Ít nhất 6 ký tự", MaxLength = 72 };
            var confirm = new PasswordBox { Header = "Nhập lại mật khẩu mới", MaxLength = 72 };
            var errorText = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                FontSize = 12.5,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["RedCrimsonBrush"],
                Visibility = Visibility.Collapsed
            };

            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = $"Đặt lại mật khẩu cho @{user.Username}",
                Content = new StackPanel { Spacing = 10, MinWidth = 320, Children = { pwd, confirm, errorText } },
                PrimaryButtonText = "Đặt lại",
                CloseButtonText = "Hủy",
                DefaultButton = ContentDialogButton.Primary
            };
            dialog.PrimaryButtonClick += (s, args) =>
            {
                var errors = UserService.ValidatePassword(pwd.Password, confirm.Password);
                if (errors.Count > 0)
                {
                    errorText.Text = string.Join("\n", errors);
                    errorText.Visibility = Visibility.Visible;
                    args.Cancel = true; // giữ hộp thoại mở để sửa
                }
            };

            var result = await dialog.ShowAsync();
            return result == ContentDialogResult.Primary ? pwd.Password : null;
        }
    }
}
