using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core;
using catstume.Orders.Models;
using catstume.Orders.Services;
using catstume.Shared;
using catstume.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace catstume.Orders
{
    public sealed partial class OrdersPage : Page
    {
        private readonly IOrderService _orders = OrderServices.Orders;
        private readonly DispatcherTimer _searchDebounceTimer;
        private int _searchSequence;
        private string _currentStatus = "";

        public OrdersPage()
        {
            InitializeComponent();
            _searchDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(250)
            };
            _searchDebounceTimer.Tick += async (s, e) =>
            {
                _searchDebounceTimer.Stop();
                await LoadOrdersAsync();
            };
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateTabSelection(_currentStatus);
            await LoadOrdersAsync();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchDebounceTimer.Stop();
            _searchDebounceTimer.Start();
        }

        private async void Search_Click(object sender, RoutedEventArgs e)
        {
            _searchDebounceTimer.Stop();
            await LoadOrdersAsync();
        }

        private async void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key != Windows.System.VirtualKey.Enter) return;
            e.Handled = true;
            _searchDebounceTimer.Stop();
            await LoadOrdersAsync();
        }

        private async void StatusTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                _currentStatus = btn.Tag?.ToString() ?? string.Empty;
                UpdateTabSelection(_currentStatus);
                _searchDebounceTimer.Stop();
                await LoadOrdersAsync();
            }
        }

        public void SelectStatusTab(string status)
        {
            _currentStatus = status ?? string.Empty;
            UpdateTabSelection(_currentStatus);
        }

        private void UpdateTabSelection(string selectedStatus)
        {
            var tabs = new (Button Button, TextBlock Text, string Status)[]
            {
                (TabAll, TextTabAll, ""),
                (TabPending, TextTabPending, OrderStatusHelper.Pending),
                (TabConfirmed, TextTabConfirmed, OrderStatusHelper.Confirmed),
                (TabShipping, TextTabShipping, OrderStatusHelper.Shipping),
                (TabCompleted, TextTabCompleted, OrderStatusHelper.Completed),
                (TabCancelled, TextTabCancelled, OrderStatusHelper.Cancelled)
            };

            var activeBg = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryGradientBrush"];
            var inactiveBg = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardSoftBrush"];
            var activeFg = ProductCardFactory.BrushFromHex("#FFFFFF");
            var inactiveFg = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"];
            var activeBorder = ProductCardFactory.BrushFromHex("#FF80AB");
            var inactiveBorder = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"];

            foreach (var (button, text, status) in tabs)
            {
                bool isSelected = string.Equals(status, selectedStatus, StringComparison.OrdinalIgnoreCase);
                button.Background = isSelected ? activeBg : inactiveBg;
                button.BorderBrush = isSelected ? activeBorder : inactiveBorder;
                button.BorderThickness = isSelected ? new Thickness(1.5, 1.5, 1.5, 2.5) : new Thickness(1, 1, 1, 1.5);
                text.Foreground = isSelected ? activeFg : inactiveFg;
            }
        }

        private async Task LoadOrdersAsync()
        {
            int currentSequence = ++_searchSequence;
            LoadingRing.IsActive = true;
            ErrorText.Visibility = Visibility.Collapsed;

            try
            {
                string keyword = SearchBox.Text?.Trim() ?? string.Empty;
                string activeStatus = _currentStatus;

                // Lấy toàn bộ đơn để cập nhật số đếm trên các tab theo từ khóa tìm kiếm
                List<OrderSummary> allOrders = await Task.Run(() => _orders.SearchOrders(keyword, string.Empty));

                // Nếu có thao tác tìm kiếm mới hơn được kích hoạt khi đang truy vấn, bỏ qua kết quả cũ
                if (currentSequence != _searchSequence)
                {
                    return;
                }

                // 1. Cập nhật số lượng trên các Tab trạng thái
                CountAllText.Text = allOrders.Count.ToString();
                CountPendingText.Text = allOrders.Count(o => o.Status == OrderStatusHelper.Pending).ToString();
                CountConfirmedText.Text = allOrders.Count(o => o.Status == OrderStatusHelper.Confirmed).ToString();
                CountShippingText.Text = allOrders.Count(o => o.Status == OrderStatusHelper.Shipping).ToString();
                CountCompletedText.Text = allOrders.Count(o => o.Status == OrderStatusHelper.Completed).ToString();
                CountCancelledText.Text = allOrders.Count(o => o.Status == OrderStatusHelper.Cancelled).ToString();

                // 2. Lọc danh sách hiển thị theo Tab trạng thái đang chọn
                List<OrderSummary> displayOrders = string.IsNullOrEmpty(activeStatus)
                    ? allOrders
                    : allOrders.Where(o => string.Equals(o.Status, activeStatus, StringComparison.OrdinalIgnoreCase)).ToList();

                OrdersPanel.Children.Clear();

                if (string.IsNullOrEmpty(keyword))
                {
                    ResultText.Text = string.IsNullOrEmpty(activeStatus)
                        ? $"Đang hiển thị {displayOrders.Count} đơn hàng (Tất cả trạng thái)."
                        : $"Danh sách đơn '{OrderStatusHelper.ToVietnamese(activeStatus)}': {displayOrders.Count} đơn hàng.";
                }
                else
                {
                    ResultText.Text = string.IsNullOrEmpty(activeStatus)
                        ? $"Tìm thấy {displayOrders.Count} đơn hàng phù hợp với \"{keyword}\"."
                        : $"Tìm thấy {displayOrders.Count} đơn hàng trong '{OrderStatusHelper.ToVietnamese(activeStatus)}' phù hợp với \"{keyword}\".";
                }

                if (displayOrders.Count == 0)
                {
                    string emptyMsg = !string.IsNullOrEmpty(keyword)
                        ? (string.IsNullOrEmpty(activeStatus)
                            ? $"Không tìm thấy đơn hàng nào khớp với từ khóa \"{keyword}\"."
                            : $"Không có đơn hàng nào trong trạng thái '{OrderStatusHelper.ToVietnamese(activeStatus)}' khớp với \"{keyword}\".")
                        : (string.IsNullOrEmpty(activeStatus)
                            ? "Chưa có đơn hàng phù hợp."
                            : $"Không có đơn hàng nào trong trạng thái '{OrderStatusHelper.ToVietnamese(activeStatus)}'.");

                    OrdersPanel.Children.Add(new TextBlock
                    {
                        Text = emptyMsg,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 28, 0, 28),
                        Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"],
                        FontSize = 13
                    });
                }
                else
                {
                    foreach (OrderSummary order in displayOrders)
                    {
                        OrdersPanel.Children.Add(CreateOrderCard(order));
                    }
                }
            }
            catch (Exception ex)
            {
                if (currentSequence == _searchSequence)
                {
                    ResultText.Text = string.Empty;
                    ErrorText.Text = "Không tải được danh sách đơn hàng: " + GetUserError(ex);
                    ErrorText.Visibility = Visibility.Visible;
                }
            }
            finally
            {
                if (currentSequence == _searchSequence)
                {
                    LoadingRing.IsActive = false;
                }
            }
        }

        private UIElement CreateOrderCard(OrderSummary order)
        {
            var card = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardBrush"],
                BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"],
                BorderThickness = new Thickness(1, 1, 1, 2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16)
            };

            var layout = new Grid { ColumnSpacing = 14 };
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var details = new StackPanel { Spacing = 5 };
            var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            heading.Children.Add(new TextBlock
            {
                Text = "Đơn hàng #" + order.OrderId,
                FontSize = 15,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"]
            });
            heading.Children.Add(new Border
            {
                Background = StatusBrush(order.Status),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 2, 8, 2),
                Child = new TextBlock
                {
                    Text = StatusLabel(order.Status),
                    FontSize = 11,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = StatusTextBrush(order.Status)
                }
            });
            details.Children.Add(heading);
            details.Children.Add(new TextBlock
            {
                Text = order.CustomerDisplay,
                FontSize = 12,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"]
            });
            details.Children.Add(new TextBlock
            {
                Text = order.OrderDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("vi-VN")) +
                       " · " + PaymentLabel(order.PaymentMethod) + " · " + order.ItemCount + " sản phẩm",
                FontSize = 11,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
            });
            Grid.SetColumn(details, 0);
            layout.Children.Add(details);

            var right = new StackPanel { Spacing = 7, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            right.Children.Add(new TextBlock
            {
                Text = Money.Format(order.TotalAmount),
                FontSize = 15,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"]
            });

            var actionsRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };

            actionsRow.Children.Add(CreateActionButton("", "Chi tiết", order, Details_Click));
            actionsRow.Children.Add(CreateActionButton("", "Xuất hóa đơn", order, ExportInvoice_Click));

            string? nextStatus = OrderStatusHelper.GetNextForwardStatus(order.Status);
            if (!string.IsNullOrEmpty(nextStatus))
            {
                actionsRow.Children.Add(CreateActionButton(
                    "",
                    OrderStatusHelper.GetNextActionLabel(order.Status),
                    (order.OrderId, nextStatus, order.Status),
                    NextStatus_Click,
                    primary: true));
            }

            if (OrderStatusHelper.CanCancel(order.Status))
            {
                actionsRow.Children.Add(CreateActionButton(
                    "", "Hủy đơn", order, CancelOrder_Click,
                    foreground: ProductCardFactory.BrushFromHex("#C92A2A")));
            }

            right.Children.Add(actionsRow);
            Grid.SetColumn(right, 1);
            layout.Children.Add(right);
            card.Child = layout;
            return card;
        }

        /// <summary>Nút hành động trên thẻ đơn hàng: pill kính (phụ) hoặc hồng kẹo (chính), có icon và hiệu ứng nhấn 3D.</summary>
        private static Button CreateActionButton(
            string glyph,
            string text,
            object tag,
            RoutedEventHandler onClick,
            bool primary = false,
            Microsoft.UI.Xaml.Media.Brush? foreground = null)
        {
            var content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            content.Children.Add(new FontIcon { Glyph = glyph, FontSize = 12 });
            content.Children.Add(new TextBlock { Text = text, FontSize = 12.5, FontWeight = Microsoft.UI.Text.FontWeights.Bold });

            var button = new Button
            {
                Content = content,
                Tag = tag,
                Height = 36,
                Padding = new Thickness(14, 0, 14, 0),
                CornerRadius = new CornerRadius(18),
                Style = (Style)Application.Current.Resources[primary ? "PrimaryButtonStyle" : "OutlineButtonStyle"]
            };
            if (foreground != null) button.Foreground = foreground;
            button.Click += onClick;
            ProductCardFactory.AttachTactilePress(button, primary ? 2.2 : 2.0, 6f);
            return button;
        }

        private async void NextStatus_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not ValueTuple<int, string, string> tagInfo) return;
            var (orderId, nextStatus, currentStatus) = tagInfo;

            bool confirmed = await DialogHelper.ShowConfirmAsync(
                $"Bạn có chắc chắn muốn chuyển đơn hàng #{orderId} từ '{OrderStatusHelper.ToVietnamese(currentStatus)}' sang '{OrderStatusHelper.ToVietnamese(nextStatus)}'?",
                "Xác nhận chuyển trạng thái đơn hàng",
                confirmText: "Xác nhận",
                cancelText: "Bỏ qua",
                xamlRoot: XamlRoot);

            if (!confirmed) return;

            try
            {
                await Task.Run(() => _orders.UpdateOrderStatus(orderId, nextStatus));
                await DialogHelper.ShowSuccessAsync(
                    $"Đơn hàng #{orderId} đã được chuyển sang danh sách '{OrderStatusHelper.ToVietnamese(nextStatus)}'.",
                    "Thành công",
                    XamlRoot);

                // TỰ ĐỘNG CHUYỂN TAB SANG DANH SÁCH ĐÚNG TRẠNG THÁI MỚI
                SelectStatusTab(nextStatus);
                await LoadOrdersAsync();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Lỗi đổi trạng thái", XamlRoot);
            }
        }

        private async void CancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not OrderSummary order) return;

            bool confirmed = await DialogHelper.ShowConfirmAsync(
                $"CẢNH BÁO: Bạn có chắc chắn muốn hủy đơn hàng #{order.OrderId}?\n\nToàn bộ {order.ItemCount} sản phẩm trong đơn sẽ được tự động HOÀN LẠI VÀO TỒN KHO của cửa hàng.",
                "Xác nhận hủy đơn hàng",
                confirmText: "Đồng ý hủy",
                cancelText: "Giữ lại đơn",
                xamlRoot: XamlRoot);

            if (!confirmed) return;

            try
            {
                await Task.Run(() => _orders.CancelOrder(order.OrderId, "Hủy đơn từ trang quản lý"));
                await DialogHelper.ShowSuccessAsync(
                    $"Đơn hàng #{order.OrderId} đã được hủy thành công và hoàn trả tồn kho.",
                    "Hủy đơn thành công",
                    XamlRoot);

                // TỰ ĐỘNG CHUYỂN TAB SANG DANH SÁCH ĐÃ HỦY
                SelectStatusTab(OrderStatusHelper.Cancelled);
                await LoadOrdersAsync();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Lỗi hủy đơn hàng", XamlRoot);
            }
        }

        private async void ExportInvoice_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not OrderSummary order) return;
            try
            {
                var lines = await Task.Run(() => _orders.GetOrderDetails(order.OrderId));
                await InvoiceExporter.ExportAsync(order, lines);
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Lỗi xuất hóa đơn", XamlRoot);
            }
        }

        private async void Details_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not OrderSummary order) return;
            try
            {
                var lines = await Task.Run(() => _orders.GetOrderDetails(order.OrderId));
                var primaryText = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"];
                var secondaryText = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"];
                var mutedText = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextMutedBrush"];
                var cardBg = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardBrush"];
                var cardBorder = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"];

                var content = new StackPanel { Spacing = 10, MinWidth = 420 };

                // Thông tin chung
                var info = new StackPanel { Spacing = 4 };
                var infoHeader = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                infoHeader.Children.Add(new TextBlock { Text = order.CustomerDisplay, FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = primaryText });
                infoHeader.Children.Add(new Border
                {
                    Background = StatusBrush(order.Status),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 2, 8, 2),
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = StatusLabel(order.Status), FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = StatusTextBrush(order.Status) }
                });
                info.Children.Add(infoHeader);
                info.Children.Add(new TextBlock
                {
                    Text = order.OrderDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("vi-VN")) + " · " + PaymentLabel(order.PaymentMethod),
                    FontSize = 12,
                    Foreground = secondaryText
                });
                if (!string.IsNullOrWhiteSpace(order.Note))
                    info.Children.Add(new TextBlock { Text = "Ghi chú: " + order.Note, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = mutedText });
                content.Children.Add(info);

                // Danh sách sản phẩm
                foreach (OrderDetailLine line in lines)
                {
                    var row = new Grid { ColumnSpacing = 12 };
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var left = new StackPanel { Spacing = 2 };
                    left.Children.Add(new TextBlock { Text = $"{line.ProductName} ({line.Size}, {line.Color})", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Foreground = primaryText });
                    left.Children.Add(new TextBlock { Text = $"{line.Sku} · {line.Quantity} × {Money.Format(line.UnitPrice)}", FontSize = 11.5, Foreground = mutedText });
                    row.Children.Add(left);

                    var amount = new TextBlock { Text = Money.Format(line.LineTotal), FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, Foreground = primaryText };
                    Grid.SetColumn(amount, 1);
                    row.Children.Add(amount);

                    content.Children.Add(new Border
                    {
                        Background = cardBg,
                        BorderBrush = cardBorder,
                        BorderThickness = new Thickness(1, 1, 1, 2),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(12, 10, 12, 10),
                        Child = row
                    });
                }

                // Tổng cộng
                var totalRow = new Grid { Margin = new Thickness(4, 6, 4, 0) };
                totalRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                totalRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                totalRow.Children.Add(new TextBlock { Text = "Tổng cộng", FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, Foreground = secondaryText });
                var totalValue = new TextBlock
                {
                    Text = Money.Format(order.TotalAmount),
                    FontSize = 18,
                    FontWeight = Microsoft.UI.Text.FontWeights.ExtraBold,
                    Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryDarkBrush"]
                };
                Grid.SetColumn(totalValue, 1);
                totalRow.Children.Add(totalValue);
                content.Children.Add(totalRow);

                await DialogHelper.ShowContentAsync(
                    new ScrollViewer { Content = content, MaxHeight = 480 },
                    "Chi tiết đơn hàng #" + order.OrderId,
                    xamlRoot: XamlRoot);
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Không tải được chi tiết", XamlRoot);
            }
        }

        private void CreateOrder_Click(object sender, RoutedEventArgs e) => MainWindow.Current?.NavigateToTag("CreateOrder");

        private static string StatusLabel(string status) => OrderStatusHelper.ToVietnamese(status);

        private static string PaymentLabel(string method) => method switch
        {
            "Cash" => "Tiền mặt",
            "Transfer" => "Chuyển khoản",
            "Card" => "Thẻ",
            _ => method
        };

        private static Microsoft.UI.Xaml.Media.Brush StatusBrush(string status) =>
            ProductCardFactory.BrushFromHex(status switch
            {
                "Completed" => "#DDFCF5E8",
                "Cancelled" => "#DDFCE8E8",
                "Shipping" => "#DDE6F6FE",
                "Confirmed" => "#DDF3EEFF",
                _ => "#DDFFF8DB"
            });

        private static Microsoft.UI.Xaml.Media.Brush StatusTextBrush(string status) =>
            ProductCardFactory.BrushFromHex(status switch
            {
                "Completed" => "#0CA678",
                "Cancelled" => "#C92A2A",
                "Shipping" => "#0284C7",
                "Confirmed" => "#7C4DFF",
                _ => "#D97706"
            });

        private static string GetUserError(Exception ex)
        {
            if (ex is Npgsql.PostgresException postgres) return Database.ToUserMessage(postgres);
            if (ex is Npgsql.NpgsqlException npgsql) return Database.ToUserMessage(npgsql);
            return ex.Message;
        }
    }
}
