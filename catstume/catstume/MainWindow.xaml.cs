using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Windows.Foundation;
using Windows.Foundation.Collections;
using catstume.Core; // Đã thêm thư viện Core của project bạn

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace catstume
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            RootGrid.Loaded += RootGrid_Loaded; // Đã thêm gọi hàm kiểm tra lúc mở app
            this.Content = new catstume.Customers.CustomerPage();
        }

        // Đã thêm hàm xử lý hiển thị lỗi kết nối database
        private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
        {
            RootGrid.Loaded -= RootGrid_Loaded;   // chỉ kiểm tra một lần
            var (ok, message) = await Database.TestConnectionAsync();
            if (!ok)
            {
                var dialog = new ContentDialog
                {
                    Title = "Không kết nối được cơ sở dữ liệu",
                    Content = message,
                    CloseButtonText = "Đóng",
                    XamlRoot = RootGrid.XamlRoot
                };
                await dialog.ShowAsync();
            }
        }
    }
}