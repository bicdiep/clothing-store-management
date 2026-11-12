using System;
using catstume.Services;
using Microsoft.UI.Xaml.Controls;

namespace catstume.UI
{
    public sealed partial class ChangePasswordDialog : ContentDialog
    {
        public ChangePasswordDialog()
        {
            this.InitializeComponent();
            this.PrimaryButtonClick += OnPrimaryButtonClick;
        }

        private async void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
        {
            // Tạm dừng đóng dialog để gửi request API
            var deferral = args.GetDeferral();

            try
            {
                string currentPass = CurrentPasswordBox.Password;
                string newPass = NewPasswordBox.Password;
                string confirmPass = ConfirmPasswordBox.Password;

                if (string.IsNullOrWhiteSpace(currentPass))
                {
                    ShowError("Vui lòng nhập mật khẩu hiện tại.");
                    args.Cancel = true;
                    return;
                }

                if (string.IsNullOrWhiteSpace(newPass))
                {
                    ShowError("Vui lòng nhập mật khẩu mới.");
                    args.Cancel = true;
                    return;
                }

                if (newPass.Length < 6)
                {
                    ShowError("Mật khẩu mới phải có ít nhất 6 ký tự.");
                    args.Cancel = true;
                    return;
                }

                if (newPass != confirmPass)
                {
                    ShowError("Xác nhận mật khẩu mới không khớp.");
                    args.Cancel = true;
                    return;
                }

                if (newPass == currentPass)
                {
                    ShowError("Mật khẩu mới không được trùng với mật khẩu hiện tại.");
                    args.Cancel = true;
                    return;
                }

                SetLoading(true);

                var (success, errorMessage) = await AuthService.Instance.ChangePasswordAsync(currentPass, newPass, confirmPass);

                if (!success)
                {
                    ShowError(errorMessage ?? "Đổi mật khẩu thất bại.");
                    args.Cancel = true;
                }
                else
                {
                    MainWindow.Current?.ShowErrorNotification("Thành công", "Đổi mật khẩu tài khoản thành công!");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Đã xảy ra lỗi: {ex.Message}");
                args.Cancel = true;
            }
            finally
            {
                SetLoading(false);
                deferral.Complete();
            }
        }

        private void ShowError(string message)
        {
            ErrorInfoBar.Message = message;
            ErrorInfoBar.IsOpen = true;
        }

        private void SetLoading(bool isLoading)
        {
            IsPrimaryButtonEnabled = !isLoading;
            LoadingPanel.Visibility = isLoading ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;
            CurrentPasswordBox.IsEnabled = !isLoading;
            NewPasswordBox.IsEnabled = !isLoading;
            ConfirmPasswordBox.IsEnabled = !isLoading;
        }
    }
}
