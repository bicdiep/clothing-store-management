using System;
using System.Collections.Generic;
using System.Globalization;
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
        private bool _loading;

        public OrdersPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e) => await LoadOrdersAsync();

        private async void Search_Click(object sender, RoutedEventArgs e) => await LoadOrdersAsync();

        private async void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key != Windows.System.VirtualKey.Enter) return;
            e.Handled = true;
            await LoadOrdersAsync();
        }

        private async void StatusBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) await LoadOrdersAsync();
        }

        private async Task LoadOrdersAsync()
        {
            if (_loading) return;
            _loading = true;
            LoadingRing.IsActive = true;
            ErrorText.Visibility = Visibility.Collapsed;
            OrdersPanel.Children.Clear();
            try
            {
                string keyword = SearchBox.Text?.Trim() ?? string.Empty;
                string status = (StatusBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? string.Empty;
                List<OrderSummary> orders = await Task.Run(() => _orders.SearchOrders(keyword, status));
                ResultText.Text = orders.Count == 300
                    ? "Đang hiển thị 300 đơn gần nhất. Hãy tìm theo mã đơn hoặc khách hàng để thu hẹp kết quả."
                    : $"Tìm thấy {orders.Count} đơn hàng.";

                if (orders.Count == 0)
                {
                    OrdersPanel.Children.Add(new TextBlock
                    {
                        Text = "Chưa có đơn hàng phù hợp.",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 24, 0, 24),
                        Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
                    });
                }
                foreach (OrderSummary order in orders) OrdersPanel.Children.Add(CreateOrderCard(order));
            }
            catch (Exception ex)
            {
                ResultText.Text = string.Empty;
                ErrorText.Text = "Không tải được danh sách đơn hàng: " + GetUserError(ex);
                ErrorText.Visibility = Visibility.Visible;
            }
            finally
            {
                LoadingRing.IsActive = false;
                _loading = false;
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

            var viewButton = new Button { Content = "Chi tiết", Tag = order, Padding = new Thickness(10, 4, 10, 4) };
            viewButton.Click += Details_Click;
            actionsRow.Children.Add(viewButton);

            string? nextStatus = OrderStatusHelper.GetNextForwardStatus(order.Status);
            if (!string.IsNullOrEmpty(nextStatus))
            {
                var nextButton = new Button
                {
                    Content = OrderStatusHelper.GetNextActionLabel(order.Status),
                    Tag = (order.OrderId, nextStatus, order.Status),
                    Padding = new Thickness(10, 4, 10, 4),
                    Style = (Style)Application.Current.Resources["PrimaryButtonStyle"]
                };
                nextButton.Click += NextStatus_Click;
                actionsRow.Children.Add(nextButton);
            }

            if (OrderStatusHelper.CanCancel(order.Status))
            {
                var cancelButton = new Button
                {
                    Content = "Hủy đơn",
                    Tag = order,
                    Padding = new Thickness(10, 4, 10, 4),
                    Foreground = ProductCardFactory.BrushFromHex("#C92A2A")
                };
                cancelButton.Click += CancelOrder_Click;
                actionsRow.Children.Add(cancelButton);
            }

            right.Children.Add(actionsRow);
            Grid.SetColumn(right, 1);
            layout.Children.Add(right);
            card.Child = layout;
            return card;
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
                    $"Đơn hàng #{orderId} đã được chuyển sang trạng thái '{OrderStatusHelper.ToVietnamese(nextStatus)}'.",
                    "Thành công",
                    XamlRoot);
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
                await LoadOrdersAsync();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Lỗi hủy đơn hàng", XamlRoot);
            }
        }

        private async void Details_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not OrderSummary order) return;
            try
            {
                var lines = await Task.Run(() => _orders.GetOrderDetails(order.OrderId));
                var content = new StackPanel { Spacing = 10 };
                content.Children.Add(new TextBlock { Text = order.CustomerDisplay, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
                content.Children.Add(new TextBlock
                {
                    Text = order.OrderDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("vi-VN")) +
                           " · " + StatusLabel(order.Status) + " · " + PaymentLabel(order.PaymentMethod),
                    TextWrapping = TextWrapping.Wrap
                });

                foreach (OrderDetailLine line in lines)
                {
                    content.Children.Add(new TextBlock
                    {
                        Text = $"{line.ProductName} ({line.Size}, {line.Color})\n{line.Sku} · {line.Quantity} × {Money.Format(line.UnitPrice)} = {Money.Format(line.LineTotal)}",
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 4, 0, 0)
                    });
                }
                if (!string.IsNullOrWhiteSpace(order.CustomerPhone) || !string.IsNullOrWhiteSpace(order.CustomerName))
                    content.Children.Add(new TextBlock { Text = "Khách hàng: " + order.CustomerDisplay, TextWrapping = TextWrapping.Wrap });
                if (!string.IsNullOrWhiteSpace(order.Note))
                    content.Children.Add(new TextBlock { Text = "Ghi chú: " + order.Note, TextWrapping = TextWrapping.Wrap, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] });
                content.Children.Add(new TextBlock
                {
                    Text = "Tổng cộng: " + Money.Format(order.TotalAmount),
                    FontSize = 16,
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    Margin = new Thickness(0, 8, 0, 0)
                });

                var dialog = new ContentDialog
                {
                    Title = "Chi tiết đơn hàng #" + order.OrderId,
                    Content = new ScrollViewer { Content = content, MaxHeight = 480 },
                    CloseButtonText = "Đóng",
                    XamlRoot = XamlRoot
                };
                await dialog.ShowAsync();
            }
            catch (Exception ex)
            {
                var dialog = new ContentDialog
                {
                    Title = "Không tải được chi tiết",
                    Content = GetUserError(ex),
                    CloseButtonText = "Đóng",
                    XamlRoot = XamlRoot
                };
                await dialog.ShowAsync();
            }
        }

        private void CreateOrder_Click(object sender, RoutedEventArgs e) => MainWindow.Current?.NavigateToTag("CreateOrder");

        private static string StatusLabel(string status) => status switch
        {
            "Pending" => "Chờ xác nhận",
            "Confirmed" => "Đã xác nhận",
            "Shipping" => "Đang giao",
            "Completed" => "Hoàn thành",
            "Cancelled" => "Đã hủy",
            _ => status
        };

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
