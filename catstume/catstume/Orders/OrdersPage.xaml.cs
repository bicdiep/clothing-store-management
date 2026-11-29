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
            UpdateClearDateButtonVisibility();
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

        #region Bộ lọc khoảng ngày (Task T7)
        private async void DateFilter_Changed(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (FromDatePicker == null || ToDatePicker == null || ClearDateFilterBtn == null) return;
            UpdateClearDateButtonVisibility();
            await LoadOrdersAsync();
        }

        private void DatePreset_Click(object sender, RoutedEventArgs e)
        {
            if (FromDatePicker == null || ToDatePicker == null) return;
            if ((sender as Button)?.Tag is not string tag) return;
            var now = DateTime.Now;
            switch (tag)
            {
                case "today":
                    FromDatePicker.Date = new DateTimeOffset(now.Date);
                    ToDatePicker.Date = new DateTimeOffset(now.Date);
                    break;
                case "7days":
                    FromDatePicker.Date = new DateTimeOffset(now.Date.AddDays(-7));
                    ToDatePicker.Date = new DateTimeOffset(now.Date);
                    break;
                case "thismonth":
                    FromDatePicker.Date = new DateTimeOffset(new DateTime(now.Year, now.Month, 1));
                    ToDatePicker.Date = new DateTimeOffset(now.Date);
                    break;
            }
        }

        private void ClearDateFilter_Click(object sender, RoutedEventArgs e)
        {
            if (FromDatePicker == null || ToDatePicker == null) return;
            FromDatePicker.Date = null;
            ToDatePicker.Date = null;
            UpdateClearDateButtonVisibility();
        }

        private void UpdateClearDateButtonVisibility()
        {
            if (FromDatePicker == null || ToDatePicker == null || ClearDateFilterBtn == null) return;
            bool hasDateFilter = FromDatePicker.Date.HasValue || ToDatePicker.Date.HasValue;
            ClearDateFilterBtn.Visibility = hasDateFilter ? Visibility.Visible : Visibility.Collapsed;
        }
        #endregion

        private async Task LoadOrdersAsync()
        {
            int currentSequence = ++_searchSequence;
            LoadingRing.IsActive = true;
            ErrorText.Visibility = Visibility.Collapsed;

            try
            {
                string keyword = SearchBox.Text?.Trim() ?? string.Empty;
                string activeStatus = _currentStatus;

                // Lấy giá trị khoảng ngày lọc (Task T7)
                DateTime? fromDate = FromDatePicker?.Date?.DateTime.Date;
                DateTime? toDate = ToDatePicker?.Date?.DateTime.Date;

                if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
                {
                    // Tự động đảo ngược nếu người dùng chọn ngày bắt đầu lớn hơn ngày kết thúc
                    (fromDate, toDate) = (toDate, fromDate);
                }

                // Lấy toàn bộ đơn để cập nhật số đếm trên các tab theo từ khóa và ngày lọc
                List<OrderSummary> allOrders = await Task.Run(() => _orders.SearchOrders(keyword, string.Empty, fromDate, toDate));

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

                // Tạo chuỗi mô tả điều kiện lọc hiển thị cho người dùng
                string dateDesc = "";
                if (fromDate.HasValue && toDate.HasValue)
                {
                    dateDesc = fromDate.Value == toDate.Value
                        ? $" trong ngày {fromDate.Value:dd/MM/yyyy}"
                        : $" từ {fromDate.Value:dd/MM/yyyy} đến {toDate.Value:dd/MM/yyyy}";
                }
                else if (fromDate.HasValue)
                {
                    dateDesc = $" từ ngày {fromDate.Value:dd/MM/yyyy}";
                }
                else if (toDate.HasValue)
                {
                    dateDesc = $" đến ngày {toDate.Value:dd/MM/yyyy}";
                }

                if (string.IsNullOrEmpty(keyword))
                {
                    ResultText.Text = string.IsNullOrEmpty(activeStatus)
                        ? $"Đang hiển thị {displayOrders.Count} đơn hàng (Tất cả trạng thái){dateDesc}."
                        : $"Danh sách đơn '{OrderStatusHelper.ToVietnamese(activeStatus)}'{dateDesc}: {displayOrders.Count} đơn hàng.";
                }
                else
                {
                    ResultText.Text = string.IsNullOrEmpty(activeStatus)
                        ? $"Tìm thấy {displayOrders.Count} đơn hàng khớp với \"{keyword}\"{dateDesc}."
                        : $"Tìm thấy {displayOrders.Count} đơn trong '{OrderStatusHelper.ToVietnamese(activeStatus)}' khớp với \"{keyword}\"{dateDesc}.";
                }

                if (displayOrders.Count == 0)
                {
                    string emptyMsg = !string.IsNullOrEmpty(keyword)
                        ? (string.IsNullOrEmpty(activeStatus)
                            ? $"Không tìm thấy đơn hàng nào khớp với từ khóa \"{keyword}\"{dateDesc}."
                            : $"Không có đơn hàng nào trong trạng thái '{OrderStatusHelper.ToVietnamese(activeStatus)}' khớp với \"{keyword}\"{dateDesc}.")
                        : (string.IsNullOrEmpty(activeStatus)
                            ? $"Chưa có đơn hàng nào phù hợp{dateDesc}."
                            : $"Không có đơn hàng nào trong trạng thái '{OrderStatusHelper.ToVietnamese(activeStatus)}'{dateDesc}.");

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

            // Nút bấm nhanh lọc theo khách hàng khi nhấp vào tên khách
            var customerBtn = new HyperlinkButton
            {
                Padding = new Thickness(0),
                Margin = new Thickness(0),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    Children =
                    {
                        new FontIcon { Glyph = "\uE77B", FontSize = 12, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryDarkBrush"] },
                        new TextBlock { Text = order.CustomerDisplay, FontSize = 12.5, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"] }
                    }
                }
            };
            customerBtn.Click += (s, e) =>
            {
                SearchBox.Text = !string.IsNullOrWhiteSpace(order.CustomerPhone) ? order.CustomerPhone : order.CustomerName ?? "";
            };
            details.Children.Add(customerBtn);

            details.Children.Add(new TextBlock
            {
                Text = order.OrderDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.GetCultureInfo("vi-VN")) +
                       " · " + PaymentLabel(order.PaymentMethod) + " · " + order.ItemCount + " sản phẩm",
                FontSize = 12,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
            });

            if (!string.IsNullOrWhiteSpace(order.Note))
            {
                details.Children.Add(new TextBlock
                {
                    Text = "Ghi chú: " + order.Note,
                    FontSize = 11.5,
                    Foreground = order.Status == OrderStatusHelper.Cancelled
                        ? ProductCardFactory.BrushFromHex("#C92A2A")
                        : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
                });
            }

            Grid.SetColumn(details, 0);
            layout.Children.Add(details);

            var actions = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            actions.Children.Add(new TextBlock
            {
                Text = Money.Format(order.TotalAmount),
                FontSize = 16,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"]
            });

            var actionsRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };

            actionsRow.Children.Add(CreateActionButton("", "Chi tiết", order, Details_Click));
            actionsRow.Children.Add(CreateActionButton("", "Xuất hóa đơn", order, ExportInvoice_Click));

            // Nút chuyển trạng thái kế tiếp theo tiến trình chuẩn (T6)
            string? nextStatus = OrderStatusHelper.GetNextForwardStatus(order.Status);
            string? nextLabel = OrderStatusHelper.GetNextActionLabel(order.Status);
            string role = catstume.Services.AuthService.Instance.CurrentRole;
            if (nextStatus != null && nextLabel != null && OrderPermissions.CanChangeStatus(role))
            {
                actionsRow.Children.Add(CreateActionButton(
                    "",
                    nextLabel,
                    (order.OrderId, nextStatus),
                    NextStatus_Click,
                    primary: true));
            }

            // Nút Hủy đơn cho các đơn chưa hoàn thành hoặc chưa hủy (T6)
            if (OrderStatusHelper.CanCancel(order.Status) && OrderPermissions.CanCancel(role))
            {
                actionsRow.Children.Add(CreateActionButton(
                    "", "Hủy đơn", order, CancelOrder_Click,
                    foreground: ProductCardFactory.BrushFromHex("#C92A2A")));
            }

            actions.Children.Add(actionsRow);
            Grid.SetColumn(actions, 1);
            layout.Children.Add(actions);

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
            if ((sender as Button)?.Tag is not (int orderId, string nextStatus)) return;

            bool confirmed = await DialogHelper.ShowConfirmAsync(
                $"Bạn có chắc chắn muốn chuyển đơn hàng #{orderId} sang trạng thái '{OrderStatusHelper.ToVietnamese(nextStatus)}'?",
                "Chuyển trạng thái đơn hàng",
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
            var button = sender as Button;
            if (button != null) button.IsEnabled = false; // chống bấm nhiều lần khi đang tải
            try
            {
                // U14: lấy lại đơn từ API ngay lúc xuất (không dùng bản trong danh sách có thể đã cũ)
                OrderDetail detail = await Task.Run(() => _orders.GetOrderDetail(order.OrderId));
                await InvoiceExporter.ExportAsync(detail);
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Lỗi xuất hóa đơn", XamlRoot);
            }
            finally
            {
                if (button != null) button.IsEnabled = true;
            }
        }

        #region Xem Chi tiết Đơn hàng nâng cao (Task T7)
        private async void Details_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not OrderSummary order) return;
            var button = sender as Button;
            if (button != null) button.IsEnabled = false; // chống bấm nhiều lần: WinUI chỉ cho mở một ContentDialog một lúc
            try
            {
                OrderDetail detail = await Task.Run(() => _orders.GetOrderDetail(order.OrderId));
                var dialog = new ContentDialog
                {
                    Title = $"Chi tiết Đơn hàng #{detail.Order.OrderId}",
                    Content = new ScrollViewer
                    {
                        Content = BuildOrderDetailView(detail.Order, detail.Lines),
                        MaxHeight = 540,
                        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                    },
                    CloseButtonText = "Đóng",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.XamlRoot ?? DialogHelper.GetDefaultXamlRoot()
                };
                await dialog.ShowAsync();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(GetUserError(ex), "Không tải được chi tiết đơn", XamlRoot);
            }
            finally
            {
                if (button != null) button.IsEnabled = true;
            }
        }

        private UIElement BuildOrderDetailView(OrderSummary order, IReadOnlyList<OrderDetailLine> lines)
        {
            var root = new StackPanel { Spacing = 12, Width = 480 };

            // 1. Header Card: Thông tin cơ bản & Trạng thái
            var headerCard = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardSoftBrush"],
                BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var metaStack = new StackPanel { Spacing = 3 };
            metaStack.Children.Add(new TextBlock
            {
                Text = $"Mã đơn: #{order.OrderId}",
                FontSize = 16,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"]
            });
            metaStack.Children.Add(new TextBlock
            {
                Text = $"Thời gian: {order.OrderDate:dd/MM/yyyy HH:mm} · Phương thức: {PaymentLabel(order.PaymentMethod)}",
                FontSize = 12,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
            });
            metaStack.Children.Add(new TextBlock
            {
                Text = "Nhân viên lập đơn: " + order.CreatedByDisplay +
                       (string.IsNullOrWhiteSpace(order.CreatedByUsername) ? string.Empty : $" (@{order.CreatedByUsername})"),
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
            });
            Grid.SetColumn(metaStack, 0);
            headerGrid.Children.Add(metaStack);

            var statusBadge = new Border
            {
                Background = StatusBrush(order.Status),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(12, 4, 12, 4),
                VerticalAlignment = VerticalAlignment.Center
            };
            statusBadge.Child = new TextBlock
            {
                Text = OrderStatusHelper.ToVietnamese(order.Status),
                FontSize = 11.5,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = StatusTextBrush(order.Status)
            };
            Grid.SetColumn(statusBadge, 1);
            headerGrid.Children.Add(statusBadge);
            headerCard.Child = headerGrid;
            root.Children.Add(headerCard);

            // 2. Customer Info Card
            var customerCard = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardSoftBrush"],
                BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 10, 14, 10)
            };
            var customerStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
            customerStack.Children.Add(new FontIcon { Glyph = "\uE77B", FontSize = 16, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryDarkBrush"] });
            var customerInfo = new StackPanel { Spacing = 2 };
            customerInfo.Children.Add(new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(order.CustomerName) ? "Khách vãng lai" : order.CustomerName,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                FontSize = 13.5
            });
            if (!string.IsNullOrWhiteSpace(order.CustomerPhone))
            {
                customerInfo.Children.Add(new TextBlock
                {
                    Text = "Số điện thoại: " + order.CustomerPhone,
                    FontSize = 12,
                    Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
                });
            }
            customerStack.Children.Add(customerInfo);
            customerCard.Child = customerStack;
            root.Children.Add(customerCard);

            // 3. Products Table
            var itemsCard = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardBrush"],
                BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 12, 14, 12)
            };
            var itemsStack = new StackPanel { Spacing = 8 };

            var tableHeader = new Grid();
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(45) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
            tableHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

            var th1 = new TextBlock { Text = "SẢN PHẨM", FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] };
            var th2 = new TextBlock { Text = "SL", FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] };
            var th3 = new TextBlock { Text = "ĐƠN GIÁ", FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] };
            var th4 = new TextBlock { Text = "THÀNH TIỀN", FontSize = 11, FontWeight = Microsoft.UI.Text.FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Right, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] };
            Grid.SetColumn(th1, 0); tableHeader.Children.Add(th1);
            Grid.SetColumn(th2, 1); tableHeader.Children.Add(th2);
            Grid.SetColumn(th3, 2); tableHeader.Children.Add(th3);
            Grid.SetColumn(th4, 3); tableHeader.Children.Add(th4);
            itemsStack.Children.Add(tableHeader);

            itemsStack.Children.Add(new Border { Height = 1, Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"] });

            foreach (var line in lines)
            {
                var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(45) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(95) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });

                var prodCol = new StackPanel { Spacing = 2 };
                prodCol.Children.Add(new TextBlock { Text = line.ProductName, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 13 });
                prodCol.Children.Add(new TextBlock { Text = $"{line.Sku} · Size {line.Size}, Màu {line.Color}", FontSize = 11.5, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] });
                Grid.SetColumn(prodCol, 0); row.Children.Add(prodCol);

                var qtyText = new TextBlock { Text = line.Quantity.ToString(), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
                Grid.SetColumn(qtyText, 1); row.Children.Add(qtyText);

                var priceText = new TextBlock { Text = Money.Format(line.UnitPrice), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] };
                Grid.SetColumn(priceText, 2); row.Children.Add(priceText);

                var totalText = new TextBlock { Text = Money.Format(line.LineTotal), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, FontSize = 13 };
                Grid.SetColumn(totalText, 3); row.Children.Add(totalText);

                itemsStack.Children.Add(row);
            }

            itemsCard.Child = itemsStack;
            root.Children.Add(itemsCard);

            // 4. Note / Lý do hủy
            if (!string.IsNullOrWhiteSpace(order.Note))
            {
                var isCancelled = order.Status == OrderStatusHelper.Cancelled;
                var noteCard = new Border
                {
                    Background = isCancelled ? ProductCardFactory.BrushFromHex("#FFF1F2") : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardSoftBrush"],
                    BorderBrush = isCancelled ? ProductCardFactory.BrushFromHex("#FECDD3") : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"],
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12, 8, 12, 8)
                };
                var noteStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
                noteStack.Children.Add(new FontIcon
                {
                    Glyph = "\uE70B",
                    FontSize = 14,
                    Foreground = isCancelled ? ProductCardFactory.BrushFromHex("#E11D48") : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"]
                });
                noteStack.Children.Add(new TextBlock
                {
                    Text = "Ghi chú: " + order.Note,
                    FontSize = 12.5,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = isCancelled ? ProductCardFactory.BrushFromHex("#9F1239") : (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"]
                });
                noteCard.Child = noteStack;
                root.Children.Add(noteCard);
            }

            // 5. Total Footer Card
            var footerCard = new Border
            {
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardSoftBrush"],
                BorderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"],
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(16, 12, 16, 12)
            };
            var footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var summaryLeft = new StackPanel { Spacing = 2 };
            summaryLeft.Children.Add(new TextBlock { Text = $"Tổng số lượng: {order.ItemCount} món hàng", FontSize = 12.5, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextSecondaryBrush"] });
            summaryLeft.Children.Add(new TextBlock { Text = "TỔNG THANH TOÁN", FontSize = 13, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextPrimaryBrush"] });
            Grid.SetColumn(summaryLeft, 0);
            footerGrid.Children.Add(summaryLeft);

            var totalAmountText = new TextBlock
            {
                Text = Money.Format(order.TotalAmount),
                FontSize = 20,
                FontWeight = Microsoft.UI.Text.FontWeights.ExtraBold,
                Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["PrimaryDarkBrush"],
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(totalAmountText, 1);
            footerGrid.Children.Add(totalAmountText);
            footerCard.Child = footerGrid;
            root.Children.Add(footerCard);

            return root;
        }
        #endregion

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
