using System;
using catstume.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Windows.System;

namespace catstume.UI
{
    public sealed partial class LoginPage : Page
    {
        public LoginPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            // Tự động nạp thông tin đăng nhập đã lưu trong DPAPI nếu có
            var (savedUser, savedPass) = CredentialStorage.GetSavedCredentials();
            if (!string.IsNullOrWhiteSpace(savedUser))
            {
                UsernameBox.Text = savedUser;
                RememberMeCheckBox.IsChecked = true;

                if (!string.IsNullOrWhiteSpace(savedPass))
                {
                    PasswordBox.Password = savedPass;
                }
            }
        }

        private async void OnLoginBtnClick(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text.Trim();
            string password = PasswordBox.Password;
            bool rememberMe = RememberMeCheckBox.IsChecked == true;

            if (string.IsNullOrWhiteSpace(username))
            {
                ShowError("Vui lòng nhập tên đăng nhập.");
                UsernameBox.Focus(FocusState.Programmatic);
                return;
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                ShowError("Vui lòng nhập mật khẩu.");
                PasswordBox.Focus(FocusState.Programmatic);
                return;
            }

            SetLoading(true);
            ErrorInfoBar.IsOpen = false;

            try
            {
                var (success, errorMessage, user) = await AuthService.Instance.LoginAsync(username, password, rememberMe);

                if (!success)
                {
                    ShowError(errorMessage ?? "Đăng nhập thất bại. Vui lòng kiểm tra lại thông tin.");
                    return;
                }

                // Thông báo cửa sổ chính xử lý đăng nhập thành công
                if (MainWindow.Current != null && user != null)
                {
                    MainWindow.Current.OnLoginSuccess(user);
                }
                else
                {
                    Frame.Navigate(typeof(DashboardPage));
                }
            }
            catch (Exception ex)
            {
                ShowError($"Đã xảy ra sự cố khi đăng nhập: {ex.Message}");
            }
            finally
            {
                SetLoading(false);
            }
        }

        private void OnInputKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                OnLoginBtnClick(LoginBtn, new RoutedEventArgs());
            }
        }

        private void OnDemoAdminClick(object sender, RoutedEventArgs e)
        {
            UsernameBox.Text = "admin";
            PasswordBox.Password = "Admin@123";
            ErrorInfoBar.IsOpen = false;
        }

        private void OnDemoManagerClick(object sender, RoutedEventArgs e)
        {
            UsernameBox.Text = "manager";
            PasswordBox.Password = "Manager@123";
            ErrorInfoBar.IsOpen = false;
        }

        private void OnDemoSalesClick(object sender, RoutedEventArgs e)
        {
            UsernameBox.Text = "staff";
            PasswordBox.Password = "Staff@123";
            ErrorInfoBar.IsOpen = false;
        }

        private void OnDemoWarehouseClick(object sender, RoutedEventArgs e)
        {
            UsernameBox.Text = "warehouse";
            PasswordBox.Password = "Warehouse@123";
            ErrorInfoBar.IsOpen = false;
        }

        private void ShowError(string message)
        {
            ErrorInfoBar.Message = message;
            ErrorInfoBar.IsOpen = true;
        }

        private void TogglePasswordReveal_Click(object sender, RoutedEventArgs e)
        {
            if (PasswordBox.PasswordRevealMode == PasswordRevealMode.Visible)
            {
                PasswordBox.PasswordRevealMode = PasswordRevealMode.Hidden;
                PasswordRevealIcon.Glyph = "\uED1A"; // Icon mắt mở (bấm để xem)
                ToolTipService.SetToolTip(TogglePasswordRevealBtn, "Hiện mật khẩu");
            }
            else
            {
                PasswordBox.PasswordRevealMode = PasswordRevealMode.Visible;
                PasswordRevealIcon.Glyph = "\uED1B"; // Icon mắt gạch chéo (bấm để ẩn)
                ToolTipService.SetToolTip(TogglePasswordRevealBtn, "Ẩn mật khẩu");
            }
        }

        private void SetLoading(bool isLoading)
        {
            LoginBtn.Visibility = isLoading ? Visibility.Collapsed : Visibility.Visible;
            LoadingRing.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
            LoadingRing.IsActive = isLoading;

            UsernameBox.IsEnabled = !isLoading;
            PasswordBox.IsEnabled = !isLoading;
            RememberMeCheckBox.IsEnabled = !isLoading;
            TogglePasswordRevealBtn.IsEnabled = !isLoading;
        }
    }
}
