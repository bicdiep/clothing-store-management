using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;
using Windows.Graphics;
using Windows.Graphics.Imaging;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinRT.Interop;
using catstume.Categories;
using catstume.Core;
using catstume.Customers;
using catstume.Orders;
using catstume.Orders.UI;
using catstume.Products;
using catstume.Reports;
using catstume.Services;
using catstume.Shared;
using catstume.UI;
using catstume.Core.DTOs;

namespace catstume
{
    public sealed partial class MainWindow : Window
    {
        public static new MainWindow? Current { get; private set; }

        /// <summary>Hiển thị thông báo lỗi dạng thanh trên vùng nội dung dùng chung.</summary>
        public void ShowErrorNotification(string title, string message)
        {
            void Show()
            {
                _errorNotificationTimer.Stop();
                GlobalNotificationBar.Title = string.IsNullOrWhiteSpace(title)
                    ? "Thao tác chưa hoàn tất"
                    : title;
                GlobalNotificationBar.Message = message;
                GlobalNotificationBar.IsOpen = true;
                _errorNotificationTimer.Start();
            }

            if (DispatcherQueue.HasThreadAccess)
                Show();
            else
                DispatcherQueue.TryEnqueue(Show);
        }

        private Button? _activeNavButton;
        private readonly List<Button> _navButtons = new();
        private readonly DispatcherQueueTimer _errorNotificationTimer;
        private bool _suppressSearchEvent;

        public MainWindow()
        {
            Current = this;
            InitializeComponent();
            _errorNotificationTimer = DispatcherQueue.CreateTimer();
            _errorNotificationTimer.Interval = TimeSpan.FromSeconds(3);
            _errorNotificationTimer.IsRepeating = false;
            _errorNotificationTimer.Tick += (_, _) => GlobalNotificationBar.IsOpen = false;
            try
            {
                StoreCatalogService.EnsureInitialized();
                StoreCatalogService.StateChanged += OnStoreStateChanged;
            }
            catch (Exception ex)
            {
                File.WriteAllText("catalog_init_error.txt", ex.ToString());
            }

            try
            {
                IntPtr hWnd = WindowNative.GetWindowHandle(this);
                WindowId windowId = Win32Interop.GetWindowIdFromWindow(hWnd);
                AppWindow appWindow = AppWindow.GetFromWindowId(windowId);
                var displayArea = DisplayArea.GetFromWindowId(windowId, DisplayAreaFallback.Primary);
                int w = Math.Min(1780, displayArea.WorkArea.Width);
                int h = Math.Min(1040, displayArea.WorkArea.Height);
                appWindow?.MoveAndResize(new RectInt32(
                    displayArea.WorkArea.X + (displayArea.WorkArea.Width - w) / 2,
                    displayArea.WorkArea.Y + (displayArea.WorkArea.Height - h) / 2,
                    w,
                    h));
            }
            catch
            {
                // Fallback to default desktop window size
            }

            RootGrid.Loaded += RootGrid_Loaded;
        }

        /// <summary>Khởi tạo điều hướng và dữ liệu giao diện sau khi cửa sổ đã được nạp.</summary>
        private async void RootGrid_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _navButtons.AddRange(new[] {
                    NavDashboard, NavCategories, NavProducts, NavCustomers, NavOrders, NavInventory, NavReports, NavUsers,
                    NavHome, NavCategory, NavDiscount
                });
                _activeNavButton = NavDashboard;

                // Attach iOS Clean Glass elevation shadows (Moderate Depth)
                ProductCardFactory.AttachGlassElevation(HeaderGlassBorder, 8f);
                ProductCardFactory.AttachGlassElevation(SearchGlassBorder, 6f);
                ProductCardFactory.AttachGlassElevation(SidebarGlassBorder, 8f);
                ProductCardFactory.AttachGlassElevation(CartDrawerGlassPanel, 16f);

                // Attach real 3D Tactile Push-Button mechanics (Moderate Elevation)
                ProductCardFactory.AttachTactilePress(HeaderVoucherBtn, 2.0, 6f);
                ProductCardFactory.AttachTactilePress(HeaderFavBtn, 1.8, 6f);
                ProductCardFactory.AttachTactilePress(HeaderCartButton, 2.2, 6f);
                ProductCardFactory.AttachTactilePress(HeaderNotifBtn, 1.8, 6f);
                ProductCardFactory.AttachTactilePress(HeaderProfileBtn, 2.0, 6f);
                ProductCardFactory.AttachTactilePress(AdminPreviewStoreBtn, 1.8, 6f);
                ProductCardFactory.AttachTactilePress(AdminProfileBtn, 2.0, 6f);
                ProductCardFactory.AttachTactilePress(TagHoodieBtn, 1.8, 4f);
                ProductCardFactory.AttachTactilePress(TagBabydollBtn, 1.8, 4f);
                ProductCardFactory.AttachTactilePress(CheckoutCartBtn, 2.4, 8f);
                ProductCardFactory.AttachTactilePress(CartCloseBtn, 1.8, 6f);

                RefreshHeaderAndCartDrawer();

                // Lắng nghe thay đổi trạng thái xác thực và phiên làm việc
                AuthService.Instance.CurrentUserChanged += user =>
                {
                    DispatcherQueue.TryEnqueue(() => UpdateUserProfileUI(user));
                };

                ApiClient.Instance.UnauthorizedOccurred += () =>
                {
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        ShowErrorNotification("Phiên làm việc hết hạn", "Mã xác thực không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.");
                        UpdateUserProfileUI(null);
                        NavigateToTag("Login");
                    });
                };

                ApiClient.Instance.ForbiddenOccurred += (detail) =>
                {
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        string message = string.IsNullOrWhiteSpace(detail)
                            ? "Bạn không có quyền thực hiện chức năng này theo chính sách bảo mật RBAC (403 Forbidden)."
                            : detail;
                        ShowErrorNotification("Từ chối truy cập (403)", message);
                    });
                };

                string? explicitPage = Environment.GetEnvironmentVariable("CATSTUME_PAGE");
                if (!string.IsNullOrWhiteSpace(explicitPage))
                {
                    NavigateToTag(explicitPage);
                }
                else
                {
                    // Thử tự động đăng nhập từ bộ nhớ an toàn DPAPI
                    bool autoLoggedIn = await AuthService.Instance.TryAutoLoginAsync();
                    if (autoLoggedIn && AuthService.Instance.CurrentUser != null)
                    {
                        UpdateUserProfileUI(AuthService.Instance.CurrentUser);
                        NavigateToTag("Dashboard");
                    }
                    else
                    {
                        UpdateUserProfileUI(null);
                        NavigateToTag("Login");
                    }
                }

                string? screenshotPath = Environment.GetEnvironmentVariable("CATSTUME_SCREENSHOT");
                if (!string.IsNullOrWhiteSpace(screenshotPath))
                {
                    string? scrollOffsetStr = Environment.GetEnvironmentVariable("CATSTUME_SCROLL");
                    string? openCartStr = Environment.GetEnvironmentVariable("CATSTUME_OPEN_CART");
                    await Task.Delay(900);
                    if (openCartStr == "1")
                    {
                        CartDrawerOverlay.Visibility = Visibility.Visible;
                    }
                    if (!string.IsNullOrWhiteSpace(scrollOffsetStr) && double.TryParse(scrollOffsetStr, out double offset))
                    {
                        if (ContentFrame.Content is HomePage hp)
                        {
                            hp.ScrollToOffset(offset);
                        }
                    }
                    await Task.Delay(700);
                    await CaptureWindowScreenshotAsync(screenshotPath);
                    Application.Current.Exit();
                }
            }
            catch (Exception ex)
            {
                File.WriteAllText("navigation_error.txt", ex.ToString());
            }
        }

        private async Task CaptureWindowScreenshotAsync(string outputPath)
        {
            try
            {
                var rtb = new RenderTargetBitmap();
                await rtb.RenderAsync(RootGrid);
                var pixelBuffer = await rtb.GetPixelsAsync();
                byte[] pixels = pixelBuffer.ToArray();

                string? dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                using var fileStream = File.Open(outputPath, FileMode.Create, FileAccess.ReadWrite);
                using var randomAccessStream = fileStream.AsRandomAccessStream();
                var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, randomAccessStream);
                encoder.SetPixelData(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied,
                    (uint)rtb.PixelWidth,
                    (uint)rtb.PixelHeight,
                    96.0,
                    96.0,
                    pixels);
                await encoder.FlushAsync();
            }
            catch (Exception ex)
            {
                File.WriteAllText("screenshot_error.txt", ex.ToString());
            }
        }

        private void OnStoreStateChanged()
        {
            DispatcherQueue.TryEnqueue(RefreshHeaderAndCartDrawer);
        }

        public void RefreshHeaderAndCartDrawer()
        {
            int cartCount = StoreCatalogService.TotalCartCount;
            int favCount = StoreCatalogService.TotalFavoriteCount;
            decimal finalTotal = StoreCatalogService.CartFinalTotal;

            HeaderCartBadgeText.Text = cartCount.ToString();
            NavCartCountText.Text = cartCount.ToString();
            HeaderCartTotalText.Text = ProductItem.FormatVnd(finalTotal);

            HeaderFavBadgeText.Text = favCount.ToString();
            NavFavCountText.Text = favCount.ToString();

            RebuildCartDrawerItems();
        }

        private void RebuildCartDrawerItems()
        {
            CartDrawerItemsPanel.Children.Clear();
            var items = StoreCatalogService.CartItems;
            int totalQty = StoreCatalogService.TotalCartCount;

            CartDrawerSubtitle.Text = totalQty > 0
                ? $"{totalQty} sản phẩm · Freeship"
                : "Giỏ hàng trống";

            var glassBrush = (Brush)Application.Current.Resources["GlassCardBrush"];
            var borderBrush = (Brush)Application.Current.Resources["Glass3DBorderBrush"];

            if (items.Count == 0)
            {
                var emptyCard = new Border
                {
                    Background = glassBrush,
                    BorderBrush = borderBrush,
                    BorderThickness = new Thickness(1.2, 1.2, 1.2, 3),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(20, 24, 20, 24),
                    Child = new StackPanel
                    {
                        Spacing = 6,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Children =
                        {
                            ProductCardFactory.CreateSvgIcon("bag_add.svg", 22),
                            new TextBlock
                            {
                                Text = "Chưa có sản phẩm",
                                FontSize = 13.5,
                                FontWeight = FontWeights.ExtraBold,
                                Foreground = ProductCardFactory.BrushFromHex("#181826"),
                                HorizontalAlignment = HorizontalAlignment.Center
                            }
                        }
                    }
                };
                CartDrawerItemsPanel.Children.Add(emptyCard);
            }
            else
            {
                foreach (var item in items)
                {
                    var rowBorder = new Border
                    {
                        Background = glassBrush,
                        BorderBrush = borderBrush,
                        BorderThickness = new Thickness(1.2, 1.2, 1.2, 3.0),
                        CornerRadius = new CornerRadius(16),
                        Padding = new Thickness(12, 10, 12, 10)
                    };
                    ProductCardFactory.AttachGlassElevation(rowBorder, 10f);

                    var rowGrid = new Grid { ColumnSpacing = 12 };
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(54) });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    // Mini garment preview
                    var thumbBorder = new Border
                    {
                        Width = 54,
                        Height = 54,
                        CornerRadius = new CornerRadius(12),
                        Background = ProductCardFactory.BrushFromHex(item.Product.StudioBgHex),
                        BorderBrush = new SolidColorBrush(Colors.White),
                        BorderThickness = new Thickness(1),
                        Child = new Viewbox
                        {
                            Width = 42,
                            Height = 42,
                            Child = ProductCardFactory.BuildGarmentIllustration(item.Product)
                        }
                    };
                    Grid.SetColumn(thumbBorder, 0);
                    rowGrid.Children.Add(thumbBorder);

                    // Concise Item details
                    var infoStack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                    infoStack.Children.Add(new TextBlock
                    {
                        Text = item.Product.Name,
                        FontSize = 12.5,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = ProductCardFactory.BrushFromHex("#181826"),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        MaxLines = 1
                    });
                    infoStack.Children.Add(new TextBlock
                    {
                        Text = $"{item.SelectedColor} · Size {item.SelectedSize}",
                        FontSize = 11,
                        Foreground = ProductCardFactory.BrushFromHex("#7C82A1")
                    });
                    infoStack.Children.Add(new TextBlock
                    {
                        Text = item.SubtotalFormatted,
                        FontSize = 13,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = ProductCardFactory.BrushFromHex("#D81B60")
                    });
                    Grid.SetColumn(infoStack, 1);
                    rowGrid.Children.Add(infoStack);

                    // Tactile 3D Quantity controls (- 1 +)
                    var qtyStack = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 6,
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    var minusBtn = new Button
                    {
                        Content = "−",
                        Width = 28,
                        Height = 28,
                        Padding = new Thickness(0),
                        CornerRadius = new CornerRadius(9),
                        Background = new SolidColorBrush(Colors.White),
                        BorderBrush = borderBrush,
                        BorderThickness = new Thickness(1, 1, 1, 2.5),
                        FontSize = 12,
                        FontWeight = FontWeights.ExtraBold
                    };
                    ProductCardFactory.AttachTactilePress(minusBtn, 2.5, 6f);
                    minusBtn.Click += (s, e) => StoreCatalogService.UpdateCartQuantity(item, -1);

                    var qtyText = new TextBlock
                    {
                        Text = item.Quantity.ToString(),
                        FontSize = 12.5,
                        FontWeight = FontWeights.ExtraBold,
                        VerticalAlignment = VerticalAlignment.Center
                    };

                    var plusBtn = new Button
                    {
                        Content = "+",
                        Width = 28,
                        Height = 28,
                        Padding = new Thickness(0),
                        CornerRadius = new CornerRadius(9),
                        Background = ProductCardFactory.BrushFromHex("#FFF0F5"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#FF94B8"),
                        BorderThickness = new Thickness(1, 1, 1, 2.5),
                        Foreground = ProductCardFactory.BrushFromHex("#D81B60"),
                        FontSize = 12,
                        FontWeight = FontWeights.ExtraBold
                    };
                    ProductCardFactory.AttachTactilePress(plusBtn, 2.5, 6f);
                    plusBtn.Click += (s, e) => StoreCatalogService.UpdateCartQuantity(item, 1);

                    qtyStack.Children.Add(minusBtn);
                    qtyStack.Children.Add(qtyText);
                    qtyStack.Children.Add(plusBtn);
                    Grid.SetColumn(qtyStack, 2);
                    rowGrid.Children.Add(qtyStack);

                    rowBorder.Child = rowGrid;
                    CartDrawerItemsPanel.Children.Add(rowBorder);
                }
            }

            decimal subtotal = StoreCatalogService.CartSubtotal;
            decimal discount = StoreCatalogService.CartDiscount;
            decimal finalTotal = StoreCatalogService.CartFinalTotal;

            CartDrawerSubtotalText.Text = ProductItem.FormatVnd(subtotal);
            CartDrawerFinalTotalText.Text = ProductItem.FormatVnd(finalTotal);
            CartDrawerVoucherText.Text = discount > 0
                ? $"{StoreCatalogService.AppliedVoucherCode} (-{ProductItem.FormatVnd(discount)})"
                : "Chưa áp dụng";
        }

        public void NavigateToTag(string tag, string? categoryCode = null)
        {
            if (!string.IsNullOrEmpty(categoryCode))
            {
                StoreCatalogService.CurrentCategoryCode = categoryCode;
            }

            // Kiểm tra phân quyền truy cập trang theo vai trò người dùng (RBAC UI Layer)
            string? currentRole = AuthService.Instance.CurrentUser?.Role;
            if (!CanUserAccessPage(currentRole, tag))
            {
                string roleText = !string.IsNullOrEmpty(currentRole) ? GetRoleDisplayName(currentRole) : "Khách vãng lai";
                ShowErrorNotification("Từ chối truy cập", $"Vai trò '{roleText}' không có quyền truy cập chức năng này.");
                return;
            }

            UpdateHeaderMode(tag);

            switch (tag)
            {
                case "Dashboard":
                    SetActiveNavButton(NavDashboard);
                    ContentFrame.Navigate(typeof(DashboardPage));
                    break;
                case "Categories":
                    SetActiveNavButton(NavCategories);
                    ContentFrame.Navigate(typeof(CategoriesPage));
                    break;
                case "Products":
                    SetActiveNavButton(NavProducts);
                    ContentFrame.Navigate(typeof(ProductPage));
                    break;
                case "Customers":
                    SetActiveNavButton(NavCustomers);
                    ContentFrame.Navigate(typeof(CustomerPage));
                    break;
                case "Orders":
                case "Order":
                case "OrderList":
                case "AdminOrders":
                    SetActiveNavButton(NavOrders);
                    ContentFrame.Navigate(typeof(OrdersPage));
                    break;
                case "CreateOrder":
                    SetActiveNavButton(NavOrders);
                    ContentFrame.Navigate(typeof(CreateOrderPage));
                    break;
                case "Inventory":
                    SetActiveNavButton(NavInventory);
                    ContentFrame.Navigate(typeof(InventoryPage));
                    break;
                case "Reports":
                    SetActiveNavButton(NavReports);
                    ContentFrame.Navigate(typeof(ReportsPage));
                    break;
                case "Users":
                    SetActiveNavButton(NavUsers);
                    ContentFrame.Navigate(typeof(catstume.Users.UsersPage));
                    break;
                case "Home":
                    SetActiveNavButton(NavHome);
                    ContentFrame.Navigate(typeof(HomePage));
                    break;
                case "Category":
                    SetActiveNavButton(NavCategory);
                    ContentFrame.Navigate(typeof(CategoryPage));
                    break;
                case "Discount":
                    SetActiveNavButton(NavDiscount);
                    ContentFrame.Navigate(typeof(DiscountPage));
                    break;
                case "Favorite":
                    ContentFrame.Navigate(typeof(FavoritePage));
                    break;
                case "Login":
                    SetActiveNavButton(null);
                    ContentFrame.Navigate(typeof(LoginPage));
                    break;
                default:
                    SetActiveNavButton(NavDashboard);
                    ContentFrame.Navigate(typeof(DashboardPage));
                    break;
            }
        }

        private void UpdateHeaderMode(string tag)
        {
            if (tag == "Login")
            {
                AdminDbStatusBadge.Visibility = Visibility.Collapsed;
                AdminPreviewStoreBtn.Visibility = Visibility.Collapsed;
                AdminProfileBtn.Visibility = Visibility.Collapsed;
                HeaderVoucherBtn.Visibility = Visibility.Collapsed;
                HeaderFavBtn.Visibility = Visibility.Collapsed;
                HeaderCartButton.Visibility = Visibility.Collapsed;
                HeaderProfileBtn.Visibility = Visibility.Collapsed;
                HeaderTrendTagsPanel.Visibility = Visibility.Collapsed;
                StorefrontPreviewNoticeBar.Visibility = Visibility.Collapsed;
                HeaderSearchBox.PlaceholderText = "Đăng nhập để tiếp tục...";
                return;
            }

            bool isStorefront = tag == "Home" || tag == "Category" || tag == "Discount" || tag == "Favorite";

            if (isStorefront)
            {
                // Giao diện người mua hàng (Storefront preview)
                AdminDbStatusBadge.Visibility = Visibility.Collapsed;
                AdminPreviewStoreBtn.Visibility = Visibility.Collapsed;
                AdminProfileBtn.Visibility = Visibility.Collapsed;

                HeaderVoucherBtn.Visibility = Visibility.Visible;
                HeaderCartButton.Visibility = Visibility.Visible;
                HeaderProfileBtn.Visibility = Visibility.Visible;
                HeaderTrendTagsPanel.Visibility = Visibility.Visible;

                StorefrontPreviewNoticeBar.Visibility = Visibility.Visible;
                HeaderSearchBox.PlaceholderText = "Tìm áo, váy, phụ kiện...";
            }
            else
            {
                // Giao diện quản trị viên (Admin workspace)
                AdminDbStatusBadge.Visibility = Visibility.Visible;
                AdminPreviewStoreBtn.Visibility = Visibility.Visible;
                AdminProfileBtn.Visibility = Visibility.Visible;

                HeaderVoucherBtn.Visibility = Visibility.Collapsed;
                HeaderFavBtn.Visibility = Visibility.Collapsed;
                HeaderCartButton.Visibility = Visibility.Collapsed;
                HeaderProfileBtn.Visibility = Visibility.Collapsed;
                HeaderTrendTagsPanel.Visibility = Visibility.Collapsed;

                StorefrontPreviewNoticeBar.Visibility = Visibility.Collapsed;
                HeaderSearchBox.PlaceholderText = "Tìm kiếm đơn hàng, khách hàng, mã SKU...";
            }
        }

        private void AdminPreviewStoreBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigateToTag("Home");
        }

        private void BackToDashboardBtn_Click(object sender, RoutedEventArgs e)
        {
            NavigateToTag("Dashboard");
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clickedButton) return;
            var tag = clickedButton.Tag?.ToString() ?? "Home";
            NavigateToTag(tag);
        }

        private void LogoButton_Click(object sender, RoutedEventArgs e)
        {
            SetSearchQuery(string.Empty);
            StoreCatalogService.CurrentCategoryCode = "all";
            NavigateToTag("Home");
        }

        public void SetSearchQuery(string query)
        {
            _suppressSearchEvent = true;
            HeaderSearchBox.Text = query;
            ClearSearchBtn.Visibility = string.IsNullOrWhiteSpace(query) ? Visibility.Collapsed : Visibility.Visible;
            _suppressSearchEvent = false;
            StoreCatalogService.CurrentSearchQuery = query;
            StoreCatalogService.NotifyStateChanged();
        }

        private void HeaderSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_suppressSearchEvent) return;
            string q = HeaderSearchBox.Text.Trim();
            ClearSearchBtn.Visibility = string.IsNullOrWhiteSpace(q) ? Visibility.Collapsed : Visibility.Visible;
            StoreCatalogService.CurrentSearchQuery = q;

            if (ContentFrame.Content is not HomePage && ContentFrame.Content is not CategoryPage)
            {
                NavigateToTag("Home");
            }
            else
            {
                StoreCatalogService.NotifyStateChanged();
            }
        }

        private void QuickSearchTag_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tagText)
            {
                SetSearchQuery(tagText);
                if (ContentFrame.Content is not HomePage && ContentFrame.Content is not CategoryPage)
                {
                    NavigateToTag("Home");
                }
            }
        }

        private void ClearSearchBtn_Click(object sender, RoutedEventArgs e)
        {
            SetSearchQuery(string.Empty);
        }

        private void VoucherQuick_Click(object sender, RoutedEventArgs e)
        {
            NavigateToTag("Discount");
        }

        private void FavoriteQuick_Click(object sender, RoutedEventArgs e)
        {
            NavigateToTag("Favorite");
        }

        public void ToggleCartDrawer(bool? forceOpen = null)
        {
            bool show = forceOpen ?? (CartDrawerOverlay.Visibility != Visibility.Visible);
            if (show) RefreshHeaderAndCartDrawer();
            CartDrawerOverlay.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        }

        private void CartDrawerToggle_Click(object sender, RoutedEventArgs e)
        {
            ToggleCartDrawer();
        }

        private void CartDrawerClose_Click(object sender, RoutedEventArgs e)
        {
            ToggleCartDrawer(false);
        }

        private void CartBackdrop_PointerReleased(object sender, PointerRoutedEventArgs e)
        {
            ToggleCartDrawer(false);
        }

        private async void CheckoutCartBtn_Click(object sender, RoutedEventArgs e)
        {
            if (StoreCatalogService.TotalCartCount == 0) return;

            var newOrder = StoreCatalogService.CheckoutCart("Nguyễn Minh Anh", "Transfer");
            ToggleCartDrawer(false);

            if (newOrder != null && RootGrid.XamlRoot != null)
            {
                var dlg = new ContentDialog
                {
                    XamlRoot = RootGrid.XamlRoot,
                    Title = "Đặt hàng thành công",
                    Content = $"Mã đơn {newOrder.OrderCode} ({newOrder.TotalFormatted}) đã được ghi nhận.",
                    PrimaryButtonText = "Xem đơn hàng",
                    CloseButtonText = "Đóng",
                    DefaultButton = ContentDialogButton.Primary
                };
                var res = await dlg.ShowAsync();
                if (res == ContentDialogResult.Primary)
                {
                    NavigateToTag("Order");
                }
            }
        }

        private async void SupportButton_Click(object sender, RoutedEventArgs e)
        {
            if (RootGrid.XamlRoot == null) return;
            var dlg = new ContentDialog
            {
                XamlRoot = RootGrid.XamlRoot,
                Title = "Hỗ trợ Catstume",
                Content = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock { Text = "Hotline: 1900 6868 (8:00 - 22:00)", FontWeight = FontWeights.Bold },
                        new TextBlock { Text = "Đổi size tận nhà miễn phí trong 15 ngày.", Foreground = ProductCardFactory.BrushFromHex("#4A4E69") }
                    }
                },
                CloseButtonText = "Đóng"
            };
            await dlg.ShowAsync();
        }

        private void SetActiveNavButton(Button? activeButton)
        {
            foreach (var btn in _navButtons)
            {
                if (activeButton != null && btn == activeButton)
                {
                    btn.Style = (Style)Application.Current.Resources["CatstumeNavButtonActive"];
                    _activeNavButton = btn;
                }
                else
                {
                    btn.Style = (Style)Application.Current.Resources["CatstumeNavButton"];
                }
            }

            if (activeButton == null)
            {
                _activeNavButton = null;
            }
        }

        public void OnLoginSuccess(UserDto user)
        {
            UpdateUserProfileUI(user);
            ShowErrorNotification("Đăng nhập thành công", $"Xin chào {user.FullName} ({user.Role})!");
            NavigateToTag("Dashboard");
        }

        public void UpdateUserProfileUI(UserDto? user)
        {
            // U13: menu Người dùng chỉ dành cho Admin (ẩn menu là UX; server vẫn trả 403 cho vai trò khác)
            NavUsers.Visibility = user?.Role == catstume.Core.Enums.RoleNames.Admin ? Visibility.Visible : Visibility.Collapsed;

            if (user != null)
            {
                string initials = GetInitials(user.FullName, user.Username);
                AdminAvatarInitials.Text = initials;
                AdminProfileName.Text = user.FullName;
                AdminProfileRole.Text = GetRoleDisplayName(user.Role);

                FlyoutFullName.Text = user.FullName;
                FlyoutUsername.Text = "@" + user.Username;
                FlyoutRole.Text = $"Vai trò: {GetRoleDisplayName(user.Role)} ({user.Role})";
                FlyoutChangePassBtn.Visibility = Visibility.Visible;
                FlyoutLogoutBtn.Visibility = Visibility.Visible;
                FlyoutLoginBtn.Visibility = Visibility.Collapsed;

                // Phân quyền hiển thị Menu Sidebar theo vai trò (D11 RBAC Menu)
                ApplyRoleBasedMenuVisibility(user.Role);
            }
            else
            {
                AdminAvatarInitials.Text = "?";
                AdminProfileName.Text = "Chưa đăng nhập";
                AdminProfileRole.Text = "Khách vãng lai";

                FlyoutFullName.Text = "Chưa đăng nhập";
                FlyoutUsername.Text = "Nhấn để đăng nhập";
                FlyoutRole.Text = "";
                FlyoutChangePassBtn.Visibility = Visibility.Collapsed;
                FlyoutLogoutBtn.Visibility = Visibility.Collapsed;
                FlyoutLoginBtn.Visibility = Visibility.Visible;

                // Ẩn menu nghiệp vụ nội bộ khi chưa đăng nhập
                ApplyRoleBasedMenuVisibility(null);
            }
        }

        /// <summary>
        /// Phân quyền ẩn / hiện các nút trên thanh Menu Sidebar theo ma trận 4 vai trò.
        /// </summary>
        private void ApplyRoleBasedMenuVisibility(string? role)
        {
            if (string.IsNullOrEmpty(role))
            {
                NavDashboard.Visibility = Visibility.Collapsed;
                NavCategories.Visibility = Visibility.Collapsed;
                NavProducts.Visibility = Visibility.Collapsed;
                NavCustomers.Visibility = Visibility.Collapsed;
                NavOrders.Visibility = Visibility.Collapsed;
                NavInventory.Visibility = Visibility.Collapsed;
                NavReports.Visibility = Visibility.Collapsed;
                return;
            }

            // Dashboard, Categories, Products, Orders: cả 4 vai trò đều thấy
            NavDashboard.Visibility = Visibility.Visible;
            NavCategories.Visibility = Visibility.Visible;
            NavProducts.Visibility = Visibility.Visible;
            NavOrders.Visibility = Visibility.Visible;

            // Khách hàng: Admin, Manager, Sales (Thủ kho Warehouse không có quyền -> Ẩn)
            NavCustomers.Visibility = (role == "Admin" || role == "Manager" || role == "Sales")
                ? Visibility.Visible : Visibility.Collapsed;

            // Tồn kho: Admin, Manager, Warehouse (Nhân viên Sales không quản lý kho -> Ẩn)
            NavInventory.Visibility = (role == "Admin" || role == "Manager" || role == "Warehouse")
                ? Visibility.Visible : Visibility.Collapsed;

            // Báo cáo / Thống kê: Admin, Manager, Sales (Sales xem báo cáo cá nhân; Thủ kho không có quyền -> Ẩn)
            NavReports.Visibility = (role == "Admin" || role == "Manager" || role == "Sales")
                ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// Kiểm tra quyền truy cập trang theo vai trò (Ngăn chặn điều hướng trái phép tại Client).
        /// </summary>
        public static bool CanUserAccessPage(string? role, string tag)
        {
            // Các trang dùng chung hoặc trang xác thực
            if (tag == "Login" || tag == "Home" || tag == "Category" || tag == "Discount" || tag == "Favorite")
            {
                return true;
            }

            if (string.IsNullOrEmpty(role))
            {
                return false;
            }

            return tag switch
            {
                "Dashboard" => true,
                "Categories" => true,
                "Products" => true,
                "Orders" or "Order" or "OrderList" or "AdminOrders" or "CreateOrder" => true,
                "Customers" => role == "Admin" || role == "Manager" || role == "Sales",
                "Inventory" => role == "Admin" || role == "Manager" || role == "Warehouse",
                "Reports" => role == "Admin" || role == "Manager" || role == "Sales",
                _ => true
            };
        }

        private static string GetInitials(string fullName, string username)
        {
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    return $"{char.ToUpper(parts[0][0])}{char.ToUpper(parts[^1][0])}";
                }
                else if (parts.Length == 1 && parts[0].Length > 0)
                {
                    return parts[0].Length >= 2
                        ? parts[0].Substring(0, 2).ToUpper()
                        : parts[0].ToUpper();
                }
            }

            if (!string.IsNullOrWhiteSpace(username))
            {
                return username.Length >= 2
                    ? username.Substring(0, 2).ToUpper()
                    : username.ToUpper();
            }

            return "CT";
        }

        private static string GetRoleDisplayName(string role)
        {
            return role switch
            {
                "Admin" => "Quản trị viên",
                "Manager" => "Quản lý cửa hàng",
                "Sales" => "Nhân viên bán hàng",
                "Warehouse" => "Nhân viên kho",
                _ => role
            };
        }

        private async void OnFlyoutChangePassClick(object sender, RoutedEventArgs e)
        {
            if (this.Content?.XamlRoot == null) return;

            var dialog = new ChangePasswordDialog
            {
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async void OnFlyoutLogoutClick(object sender, RoutedEventArgs e)
        {
            await AuthService.Instance.LogoutAsync();
            UpdateUserProfileUI(null);
            ShowErrorNotification("Đã đăng xuất", "Bạn đã đăng xuất khỏi hệ thống an toàn.");
            NavigateToTag("Login");
        }

        private void OnFlyoutLoginClick(object sender, RoutedEventArgs e)
        {
            NavigateToTag("Login");
        }
    }
}
