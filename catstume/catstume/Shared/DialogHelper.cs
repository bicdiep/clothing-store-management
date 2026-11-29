using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace catstume.Shared
{
    /// <summary>
    /// Tiện ích hiển thị hộp thoại thông báo dùng chung cho cả nhóm (Diệp phụ trách - Mã D2).
    /// Hỗ trợ thông báo thành công, cảnh báo lỗi, thông tin và hộp thoại xác nhận hành động.
    /// </summary>
    public static class DialogHelper
    {
        private static readonly SemaphoreSlim _dialogSemaphore = new(1, 1);

        /// <summary>
        /// Lấy XamlRoot mặc định từ MainWindow nếu không truyền vào.
        /// </summary>
        public static XamlRoot? GetDefaultXamlRoot()
        {
            return MainWindow.Current?.Content?.XamlRoot;
        }

        /// <summary>
        /// Hiển thị thông báo thành công (dạng toast trên cửa sổ chính hoặc dialog).
        /// </summary>
        public static Task ShowSuccessAsync(string message, string title = "Thành công", XamlRoot? xamlRoot = null)
        {
            if (MainWindow.Current != null && xamlRoot == null)
            {
                MainWindow.Current.ShowSuccessNotification(title, message);
                return Task.CompletedTask;
            }
            return ShowMessageDialogAsync(title, message, "Đóng", xamlRoot);
        }

        /// <summary>
        /// Hiển thị lỗi trên thanh thông báo dùng chung của cửa sổ chính.
        /// </summary>
        public static Task ShowErrorAsync(string message, string title = "Đã xảy ra lỗi", XamlRoot? xamlRoot = null)
        {
            MainWindow.Current?.ShowErrorNotification(title, message);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Hiển thị hộp thoại thông tin / cảnh báo.
        /// </summary>
        public static async Task ShowInfoAsync(string message, string title = "Thông báo", XamlRoot? xamlRoot = null)
        {
            await ShowMessageDialogAsync(title, message, "Đóng", xamlRoot);
        }

        /// <summary>
        /// Hiển thị hộp thoại xác nhận (Ví dụ: xác nhận xóa dữ liệu, hủy đơn).
        /// Trả về true nếu người dùng chọn Đồng ý (PrimaryButton), false nếu Hủy (CloseButton).
        /// </summary>
        public static async Task<bool> ShowConfirmAsync(
            string message,
            string title = "Xác nhận thao tác",
            string confirmText = "Đồng ý",
            string cancelText = "Hủy bỏ",
            XamlRoot? xamlRoot = null)
        {
            XamlRoot? root = xamlRoot ?? GetDefaultXamlRoot();
            if (root == null)
            {
                return false;
            }

            await _dialogSemaphore.WaitAsync();
            try
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = root,
                    Title = title,
                    Content = message,
                    PrimaryButtonText = confirmText,
                    CloseButtonText = cancelText,
                    DefaultButton = ContentDialogButton.Close
                };

                var result = await dialog.ShowAsync();
                return result == ContentDialogResult.Primary;
            }
            catch
            {
                return false;
            }
            finally
            {
                _dialogSemaphore.Release();
            }
        }

        /// <summary>
        /// Hiển thị hộp thoại với nội dung giao diện tùy biến (ví dụ: chi tiết đơn hàng).
        /// </summary>
        public static async Task ShowContentAsync(object content, string title, string closeText = "Đóng", XamlRoot? xamlRoot = null)
        {
            XamlRoot? root = xamlRoot ?? GetDefaultXamlRoot();
            if (root == null)
            {
                return;
            }

            await _dialogSemaphore.WaitAsync();
            try
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = root,
                    Title = title,
                    Content = content,
                    CloseButtonText = closeText,
                    DefaultButton = ContentDialogButton.Close
                };

                await dialog.ShowAsync();
            }
            catch
            {
                // Tránh throw exception nếu một dialog khác đang hiển thị đồng thời
            }
            finally
            {
                _dialogSemaphore.Release();
            }
        }

        private static async Task ShowMessageDialogAsync(string title, string message, string closeText, XamlRoot? xamlRoot)
        {
            XamlRoot? root = xamlRoot ?? GetDefaultXamlRoot();
            if (root == null)
            {
                return;
            }

            await _dialogSemaphore.WaitAsync();
            try
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = root,
                    Title = title,
                    Content = message,
                    CloseButtonText = closeText,
                    DefaultButton = ContentDialogButton.Close
                };

                await dialog.ShowAsync();
            }
            catch
            {
                // Tránh throw exception nếu một dialog khác đang hiển thị đồng thời
            }
            finally
            {
                _dialogSemaphore.Release();
            }
        }
    }
}
