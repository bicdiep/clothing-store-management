using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI;
using WinRT.Interop;

namespace catstume
{
    /// <summary>
    /// MainWindow - Cửa sổ chính của ứng dụng Catstume.
    /// Quản lý navigation sidebar và frame content.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        private Button? _activeNavButton;
        private readonly List<Button> _navButtons = new();

        public MainWindow()
        {
            try
            {
                InitializeComponent();

                // Set minimum window size
                var hWnd = WindowNative.GetWindowHandle(this);
                var windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
                var appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);
                if (appWindow != null)
                {
                    appWindow.Resize(new Windows.Graphics.SizeInt32(1400, 900));
                    appWindow.Title = "Catstume - Luxury Fashion Store";
                }

                // Initialize nav buttons list for state management
                RootGrid.Loaded += RootGrid_Loaded;
            }
            catch (Exception ex)
            {
                File.WriteAllText("mainwindow_init_error.txt", ex.ToString());
            }
        }

        private void RootGrid_Loaded(object sender, RoutedEventArgs e)
        {
            RootGrid.Loaded -= RootGrid_Loaded;

            try
            {
                // Collect nav buttons
                _navButtons.AddRange(new[] { NavHome, NavCategory, NavDiscount, NavOrder, NavFavorite });
                _activeNavButton = NavHome;

                // Navigate to HomePage
                ContentFrame.Navigate(typeof(Shared.HomePage));
            }
            catch (Exception ex)
            {
                File.WriteAllText("navigation_error.txt", ex.ToString());
            }
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clickedButton) return;

            // Update active states
            SetActiveNavButton(clickedButton);

            // Navigate based on tag
            var tag = clickedButton.Tag?.ToString();
            switch (tag)
            {
                case "Home":
                    ContentFrame.Navigate(typeof(Shared.HomePage));
                    break;
                case "Category":
                    ContentFrame.Navigate(typeof(Shared.CategoryPage));
                    break;
                case "Discount":
                    ContentFrame.Navigate(typeof(Shared.DiscountPage));
                    break;
                case "Order":
                    ContentFrame.Navigate(typeof(Shared.OrderPage));
                    break;
                case "Favorite":
                    ContentFrame.Navigate(typeof(Shared.FavoritePage));
                    break;
            }
        }

        private void SetActiveNavButton(Button activeButton)
        {
            foreach (var btn in _navButtons)
            {
                if (btn == activeButton)
                {
                    btn.Style = (Style)Application.Current.Resources["CatstumeNavButtonActive"];
                    _activeNavButton = btn;
                }
                else
                {
                    btn.Style = (Style)Application.Current.Resources["CatstumeNavButton"];
                }
            }
        }
    }
}