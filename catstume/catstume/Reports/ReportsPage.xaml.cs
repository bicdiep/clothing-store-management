using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using catstume.Core.DTOs.Reports;
using catstume.Services;
using catstume.UI;

namespace catstume.Reports
{
    public sealed partial class ReportsPage : Page
    {
        private readonly ReportApiService _reportApi = new();
        private bool _isMonthView = false;

        public ReportsPage()
        {
            InitializeComponent();
            Loaded += ReportsPage_Loaded;
        }

        private async void ReportsPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (KpiOrdersCard != null)
                KpiOrdersCard.PointerPressed += KpiOrdersCard_PointerPressed;
            if (KpiCustomersCard != null)
                KpiCustomersCard.PointerPressed += KpiCustomersCard_PointerPressed;
            if (KpiLowStockCard != null)
                KpiLowStockCard.PointerPressed += KpiLowStockCard_PointerPressed;

            UpdateRevenueViewButtons();
            await InitializeReportByRoleAsync();
        }

        private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
        {
            await InitializeReportByRoleAsync();
        }

        private async Task InitializeReportByRoleAsync()
        {
            string? role = AuthService.Instance.CurrentUser?.Role;

            if (role == "Admin" || role == "Manager")
            {
                SystemReportsView.Visibility = Visibility.Visible;
                MySalesReportView.Visibility = Visibility.Collapsed;
                AccessDeniedNoticeView.Visibility = Visibility.Collapsed;

                PageHeaderTitle.Text = "Thống kê & Báo cáo Toàn hệ thống";
                RoleBadgeText.Text = role == "Admin" ? "Quản trị viên" : "Quản lý cửa hàng";
                PageHeaderSubtitle.Text = "Toàn cảnh doanh số, top sản phẩm và hiệu suất bán hàng của nhân viên";

                await LoadAllReportsAsync();
            }
            else if (role == "Sales")
            {
                SystemReportsView.Visibility = Visibility.Collapsed;
                MySalesReportView.Visibility = Visibility.Visible;
                AccessDeniedNoticeView.Visibility = Visibility.Collapsed;

                PageHeaderTitle.Text = "Báo cáo Doanh số Cá nhân";
                RoleBadgeText.Text = "Nhân viên bán hàng (Sales)";
                PageHeaderSubtitle.Text = "Doanh thu và danh sách đơn hàng do chính bạn phụ trách (Phân quyền RBAC)";

                await LoadMySalesReportAsync();
            }
            else
            {
                SystemReportsView.Visibility = Visibility.Collapsed;
                MySalesReportView.Visibility = Visibility.Collapsed;
                AccessDeniedNoticeView.Visibility = Visibility.Visible;

                PageHeaderTitle.Text = "Báo cáo & Thống kê";
                RoleBadgeText.Text = "Bị giới hạn";
                PageHeaderSubtitle.Text = "Tài khoản của bạn không có quyền xem dữ liệu báo cáo";
            }
        }

        private async void ViewDaysBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_isMonthView)
            {
                _isMonthView = false;
                UpdateRevenueViewButtons();
                await LoadRevenueReportAsync();
            }
        }

        private async void ViewMonthsBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_isMonthView)
            {
                _isMonthView = true;
                UpdateRevenueViewButtons();
                await LoadRevenueReportAsync();
            }
        }

        private void UpdateRevenueViewButtons()
        {
            if (_isMonthView)
            {
                ViewMonthsBtn.Background = ProductCardFactory.BrushFromHex("#E11D48");
                ViewMonthsBtn.Foreground = ProductCardFactory.BrushFromHex("#FFFFFF");
                ViewDaysBtn.Background = ProductCardFactory.BrushFromHex("#F1F5F9");
                ViewDaysBtn.Foreground = ProductCardFactory.BrushFromHex("#475569");
            }
            else
            {
                ViewDaysBtn.Background = ProductCardFactory.BrushFromHex("#E11D48");
                ViewDaysBtn.Foreground = ProductCardFactory.BrushFromHex("#FFFFFF");
                ViewMonthsBtn.Background = ProductCardFactory.BrushFromHex("#F1F5F9");
                ViewMonthsBtn.Foreground = ProductCardFactory.BrushFromHex("#475569");
            }
        }

        private async Task LoadAllReportsAsync()
        {
            if (LoadingRing != null)
            {
                LoadingRing.Visibility = Visibility.Visible;
                LoadingRing.IsActive = true;
            }

            try
            {
                await Task.WhenAll(
                    LoadKpiSummaryAsync(),
                    LoadRevenueReportAsync(),
                    LoadTopProductsAsync(),
                    LoadOrderStatusStatsAsync(),
                    LoadPaymentMethodStatsAsync(),
                    LoadStaffSalesAsync()
                );
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[Reports] Error loading reports: {ex.Message}");
            }
            finally
            {
                if (LoadingRing != null)
                {
                    LoadingRing.IsActive = false;
                    LoadingRing.Visibility = Visibility.Collapsed;
                }
            }
        }

        private async Task LoadKpiSummaryAsync()
        {
            try
            {
                var kpi = await _reportApi.GetSummaryKpiAsync();
                if (kpi == null) return;
                
                // Doanh thu thực tế (đơn Completed)
                KpiRevenueText.Text = kpi.CompletedRevenueFormatted;
                KpiRevenueSubText.Text = $"Tạm tính: {kpi.TotalRevenueFormatted}";

                // Tổng số đơn và phân chia trạng thái khớp 100% với OrdersPage
                KpiOrdersText.Text = $"{kpi.TotalOrders:N0} đơn";
                KpiOrdersSubText.Text = $"{kpi.CompletedOrders:N0} hoàn thành • {kpi.ProcessingOrders:N0} đang xử lý • {kpi.CancelledOrders:N0} hủy";

                KpiCustomersText.Text = $"{kpi.TotalCustomers:N0} khách";
                KpiLowStockText.Text = $"{kpi.LowStockCount:N0} biến thể";
            }
            catch (Exception ex)
            {
                KpiRevenueText.Text = "0 đ";
                KpiOrdersText.Text = "0 đơn";
                KpiCustomersText.Text = "0 khách";
                KpiLowStockText.Text = "0";
                System.Diagnostics.Debug.WriteLine($"[Reports] Error loading KPI: {ex.Message}");
            }
        }

        private async Task LoadRevenueReportAsync()
        {
            RevenueListContainer.Children.Clear();

            try
            {
                if (!_isMonthView)
                {
                    var dailyList = await _reportApi.GetRevenueByDayAsync(15);
                    if (dailyList.Count == 0)
                    {
                        RenderEmptyNotice(RevenueListContainer, "Chưa có dữ liệu doanh thu trong hệ thống.");
                        return;
                    }

                    decimal maxRev = dailyList.Max(d => d.Revenue);
                    if (maxRev <= 0) maxRev = 1;

                    foreach (var item in dailyList)
                    {
                        var row = CreateRevenueRow(item.DateString, item.RevenueFormatted, $"{item.OrderCount} đơn", item.Revenue, maxRev);
                        RevenueListContainer.Children.Add(row);
                    }
                }
                else
                {
                    var monthList = await _reportApi.GetRevenueByMonthAsync();
                    if (monthList.Count == 0)
                    {
                        RenderEmptyNotice(RevenueListContainer, "Chưa có dữ liệu doanh thu theo tháng.");
                        return;
                    }

                    decimal maxRev = monthList.Max(m => m.Revenue);
                    if (maxRev <= 0) maxRev = 1;

                    foreach (var item in monthList)
                    {
                        var row = CreateRevenueRow($"Tháng {item.MonthString}", item.RevenueFormatted, $"{item.OrderCount} đơn", item.Revenue, maxRev);
                        RevenueListContainer.Children.Add(row);
                    }
                }
            }
            catch (Exception ex)
            {
                RenderEmptyNotice(RevenueListContainer, "Lỗi nạp doanh thu: " + ex.Message);
            }
        }

        private UIElement CreateRevenueRow(string label, string revenueText, string subText, decimal val, decimal maxVal)
        {
            var border = new Border
            {
                Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                BorderBrush = ProductCardFactory.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10)
            };

            var stack = new StackPanel { Spacing = 6 };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
            leftStack.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = ProductCardFactory.BrushFromHex("#1E293B")
            });
            leftStack.Children.Add(new TextBlock
            {
                Text = subText,
                FontSize = 12,
                Foreground = ProductCardFactory.BrushFromHex("#64748B"),
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(leftStack, 0);
            grid.Children.Add(leftStack);

            var revText = new TextBlock
            {
                Text = revenueText,
                FontSize = 14,
                FontWeight = FontWeights.ExtraBold,
                Foreground = ProductCardFactory.BrushFromHex("#E11D48"),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(revText, 1);
            grid.Children.Add(revText);

            stack.Children.Add(grid);

            // Thanh tiến trình trực quan
            double percent = (double)(val / maxVal);
            if (percent > 1.0) percent = 1.0;
            if (percent < 0.04 && val > 0) percent = 0.04;

            var progressBg = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = ProductCardFactory.BrushFromHex("#E2E8F0"),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            var progressFill = new Border
            {
                Height = 6,
                CornerRadius = new CornerRadius(3),
                Background = ProductCardFactory.BrushFromHex("#FB7185"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = Math.Max(12, percent * 500)
            };

            var progGrid = new Grid();
            progGrid.Children.Add(progressBg);
            progGrid.Children.Add(progressFill);
            stack.Children.Add(progGrid);

            border.Child = stack;
            return border;
        }

        private async Task LoadTopProductsAsync()
        {
            TopProductsContainer.Children.Clear();

            try
            {
                var topList = await _reportApi.GetTopSellingProductsAsync(5);
                if (topList.Count == 0)
                {
                    RenderEmptyNotice(TopProductsContainer, "Chưa có sản phẩm nào được bán ra.");
                    return;
                }

                foreach (var item in topList)
                {
                    var card = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(12, 10, 12, 10)
                    };

                    var grid = new Grid { ColumnSpacing = 12 };
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    // Huy hiệu thứ hạng (Rank badge)
                    string badgeBg = item.Rank switch
                    {
                        1 => "#FEF3C7", // Vàng
                        2 => "#E2E8F0", // Bạc
                        3 => "#FFEDD5", // Đồng
                        _ => "#F1F5F9"
                    };
                    string badgeFg = item.Rank switch
                    {
                        1 => "#B45309",
                        2 => "#475569",
                        3 => "#C2410C",
                        _ => "#64748B"
                    };

                    var rankBadge = new Border
                    {
                        Width = 30,
                        Height = 30,
                        CornerRadius = new CornerRadius(8),
                        Background = ProductCardFactory.BrushFromHex(badgeBg),
                        Child = new TextBlock
                        {
                            Text = $"#{item.Rank}",
                            FontSize = 12,
                            FontWeight = FontWeights.ExtraBold,
                            Foreground = ProductCardFactory.BrushFromHex(badgeFg),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    };
                    Grid.SetColumn(rankBadge, 0);
                    grid.Children.Add(rankBadge);

                    // Tên và danh mục
                    var nameStack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                    nameStack.Children.Add(new TextBlock
                    {
                        Text = item.ProductName,
                        FontSize = 13.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#0F172A"),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        MaxLines = 1
                    });
                    nameStack.Children.Add(new TextBlock
                    {
                        Text = $"Danh mục: {item.CategoryName}",
                        FontSize = 11.5,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B")
                    });
                    Grid.SetColumn(nameStack, 1);
                    grid.Children.Add(nameStack);

                    // Số lượng đã bán & doanh thu
                    var statStack = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                    statStack.Children.Add(new TextBlock
                    {
                        Text = $"{item.TotalQuantity} đã bán",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#0284C7"),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    statStack.Children.Add(new TextBlock
                    {
                        Text = item.RevenueFormatted,
                        FontSize = 11.5,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B"),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    Grid.SetColumn(statStack, 2);
                    grid.Children.Add(statStack);

                    card.Child = grid;
                    TopProductsContainer.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                RenderEmptyNotice(TopProductsContainer, "Lỗi nạp top sản phẩm: " + ex.Message);
            }
        }

        private async Task LoadOrderStatusStatsAsync()
        {
            OrderStatusContainer.Children.Clear();

            try
            {
                var stats = await _reportApi.GetOrderStatusStatsAsync();
                if (stats.Count == 0)
                {
                    RenderEmptyNotice(OrderStatusContainer, "Chưa có đơn hàng nào.");
                    return;
                }

                foreach (var st in stats)
                {
                    var card = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(10),
                        Padding = new Thickness(12, 10, 12, 10)
                    };

                    var grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
                    var badge = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex(st.BadgeBackground),
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(8, 3, 8, 3),
                        Child = new TextBlock
                        {
                            Text = st.DisplayName,
                            FontSize = 11.5,
                            FontWeight = FontWeights.Bold,
                            Foreground = ProductCardFactory.BrushFromHex(st.BadgeForeground)
                        }
                    };
                    left.Children.Add(badge);
                    left.Children.Add(new TextBlock
                    {
                        Text = $"{st.Count} đơn",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#1E293B"),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    Grid.SetColumn(left, 0);
                    grid.Children.Add(left);

                    var right = new TextBlock
                    {
                        Text = st.TotalAmountFormatted,
                        FontSize = 13,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B"),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(right, 1);
                    grid.Children.Add(right);

                    card.Child = grid;
                    OrderStatusContainer.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                RenderEmptyNotice(OrderStatusContainer, "Lỗi nạp trạng thái: " + ex.Message);
            }
        }

        private async Task LoadPaymentMethodStatsAsync()
        {
            PaymentMethodContainer.Children.Clear();

            try
            {
                var stats = await _reportApi.GetPaymentMethodStatsAsync();
                if (stats.Count == 0)
                {
                    RenderEmptyNotice(PaymentMethodContainer, "Chưa có dữ liệu thanh toán.");
                    return;
                }

                foreach (var st in stats)
                {
                    var card = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(10),
                        Padding = new Thickness(12, 10, 12, 10)
                    };

                    var grid = new Grid();
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };
                    var badge = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex(st.BadgeBackground),
                        CornerRadius = new CornerRadius(6),
                        Padding = new Thickness(8, 3, 8, 3),
                        Child = new TextBlock
                        {
                            Text = st.DisplayName,
                            FontSize = 11.5,
                            FontWeight = FontWeights.Bold,
                            Foreground = ProductCardFactory.BrushFromHex(st.BadgeForeground)
                        }
                    };
                    left.Children.Add(badge);
                    left.Children.Add(new TextBlock
                    {
                        Text = $"{st.Count} đơn",
                        FontSize = 13,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#1E293B"),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    Grid.SetColumn(left, 0);
                    grid.Children.Add(left);

                    var right = new TextBlock
                    {
                        Text = st.TotalAmountFormatted,
                        FontSize = 13,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ProductCardFactory.BrushFromHex("#059669"),
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(right, 1);
                    grid.Children.Add(right);

                    card.Child = grid;
                    PaymentMethodContainer.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                RenderEmptyNotice(PaymentMethodContainer, "Lỗi nạp phương thức thanh toán: " + ex.Message);
            }
        }

        private void KpiOrdersCard_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Orders");
        }

        private void KpiCustomersCard_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Customers");
        }

        private void KpiLowStockCard_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Inventory");
        }

        private static void RenderEmptyNotice(Panel container, string message)
        {
            var text = new TextBlock
            {
                Text = message,
                FontSize = 12.5,
                Foreground = ProductCardFactory.BrushFromHex("#94A3B8"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 12, 0, 12)
            };
            container.Children.Add(text);
        }

        private async Task LoadStaffSalesAsync()
        {
            StaffSalesContainer.Children.Clear();

            try
            {
                var staffList = await _reportApi.GetStaffSalesAsync();
                if (staffList.Count == 0)
                {
                    RenderEmptyNotice(StaffSalesContainer, "Chưa có dữ liệu nhân viên phát sinh đơn hàng.");
                    return;
                }

                foreach (var item in staffList)
                {
                    var card = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(12),
                        Padding = new Thickness(14, 10, 14, 10)
                    };

                    var grid = new Grid { ColumnSpacing = 12 };
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    string initials = GetInitialsHelper(item.FullName, item.Username);
                    var avatar = new Border
                    {
                        Width = 34,
                        Height = 34,
                        CornerRadius = new CornerRadius(17),
                        Background = ProductCardFactory.BrushFromHex("#EEF2FF"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#C7D2FE"),
                        BorderThickness = new Thickness(1),
                        Child = new TextBlock
                        {
                            Text = initials,
                            FontSize = 12,
                            FontWeight = FontWeights.Bold,
                            Foreground = ProductCardFactory.BrushFromHex("#4338CA"),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        }
                    };
                    Grid.SetColumn(avatar, 0);
                    grid.Children.Add(avatar);

                    var infoStack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                    infoStack.Children.Add(new TextBlock
                    {
                        Text = item.FullName,
                        FontSize = 13.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#0F172A")
                    });
                    infoStack.Children.Add(new TextBlock
                    {
                        Text = $"@{item.Username} • {item.Role}",
                        FontSize = 11.5,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B")
                    });
                    Grid.SetColumn(infoStack, 1);
                    grid.Children.Add(infoStack);

                    var revStack = new StackPanel { Spacing = 2, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                    revStack.Children.Add(new TextBlock
                    {
                        Text = item.CompletedRevenueFormatted,
                        FontSize = 13.5,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = ProductCardFactory.BrushFromHex("#DC2626"),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    revStack.Children.Add(new TextBlock
                    {
                        Text = $"{item.CompletedOrders}/{item.TotalOrders} đơn hoàn thành",
                        FontSize = 11.5,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B"),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    Grid.SetColumn(revStack, 2);
                    grid.Children.Add(revStack);

                    card.Child = grid;
                    StaffSalesContainer.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                RenderEmptyNotice(StaffSalesContainer, "Lỗi nạp doanh số nhân viên: " + ex.Message);
            }
        }

        private async Task LoadMySalesReportAsync()
        {
            if (LoadingRing != null)
            {
                LoadingRing.Visibility = Visibility.Visible;
                LoadingRing.IsActive = true;
            }

            MyRecentOrdersContainer.Children.Clear();

            try
            {
                var mySales = await _reportApi.GetMySalesAsync();
                if (mySales == null)
                {
                    RenderEmptyNotice(MyRecentOrdersContainer, "Không thể nạp dữ liệu doanh số cá nhân.");
                    return;
                }

                MyKpiCompletedRevText.Text = mySales.CompletedRevenueFormatted;
                MyKpiTotalRevText.Text = mySales.TotalRevenueFormatted;
                MyKpiOrdersText.Text = $"{mySales.TotalOrders:N0} đơn";
                MyKpiOrdersSubText.Text = $"{mySales.CompletedOrders:N0} hoàn thành • {mySales.ProcessingOrders:N0} đang xử lý • {mySales.CancelledOrders:N0} hủy";

                if (mySales.RecentOrders.Count == 0)
                {
                    RenderEmptyNotice(MyRecentOrdersContainer, "Bạn chưa tạo đơn hàng nào trong hệ thống.");
                    return;
                }

                foreach (var ord in mySales.RecentOrders)
                {
                    var card = new Border
                    {
                        Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                        BorderBrush = ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(10),
                        Padding = new Thickness(14, 10, 14, 10)
                    };

                    var grid = new Grid { ColumnSpacing = 12 };
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    var left = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
                    var codeStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                    codeStack.Children.Add(new TextBlock
                    {
                        Text = ord.OrderCode,
                        FontSize = 13.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#1E293B")
                    });
                    codeStack.Children.Add(new TextBlock
                    {
                        Text = $"({ord.OrderDateFormatted})",
                        FontSize = 11.5,
                        Foreground = ProductCardFactory.BrushFromHex("#94A3B8"),
                        VerticalAlignment = VerticalAlignment.Center
                    });
                    left.Children.Add(codeStack);

                    left.Children.Add(new TextBlock
                    {
                        Text = $"Khách hàng: {ord.CustomerName} • Thanh toán: {ord.PaymentMethod}",
                        FontSize = 12,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B")
                    });
                    Grid.SetColumn(left, 0);
                    grid.Children.Add(left);

                    var right = new StackPanel { Spacing = 3, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                    right.Children.Add(new TextBlock
                    {
                        Text = ord.TotalAmountFormatted,
                        FontSize = 14,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = ProductCardFactory.BrushFromHex("#0F172A"),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    right.Children.Add(new TextBlock
                    {
                        Text = ord.Status,
                        FontSize = 11.5,
                        FontWeight = FontWeights.Bold,
                        Foreground = ord.Status == "Completed" ? ProductCardFactory.BrushFromHex("#16A34A") : ProductCardFactory.BrushFromHex("#D97706"),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                    Grid.SetColumn(right, 1);
                    grid.Children.Add(right);

                    card.Child = grid;
                    MyRecentOrdersContainer.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                RenderEmptyNotice(MyRecentOrdersContainer, "Lỗi nạp doanh số cá nhân: " + ex.Message);
            }
            finally
            {
                if (LoadingRing != null)
                {
                    LoadingRing.IsActive = false;
                    LoadingRing.Visibility = Visibility.Collapsed;
                }
            }
        }

        private async void TestForbiddenBtn_Click(object sender, RoutedEventArgs e)
        {
            TestForbiddenNotice.IsOpen = false;
            try
            {
                // Gọi thử endpoint KPI toàn hệ thống (Bị cấm với Sales)
                await _reportApi.GetSummaryKpiAsync();

                TestForbiddenNotice.Severity = InfoBarSeverity.Error;
                TestForbiddenNotice.Title = "Chưa bị chặn";
                TestForbiddenNotice.Message = "Yêu cầu đã lọt qua máy chủ mà không bị từ chối.";
                TestForbiddenNotice.IsOpen = true;
            }
            catch (ApiException ex) when (ex.StatusCode == 403)
            {
                TestForbiddenNotice.Severity = InfoBarSeverity.Success;
                TestForbiddenNotice.Title = "Kiểm thử thành công: Nhận mã HTTP 403 Forbidden";
                TestForbiddenNotice.Message = $"Máy chủ đã chặn quyền truy cập hợp lệ (RFC 7807 ProblemDetails): {ex.Detail ?? ex.Message}";
                TestForbiddenNotice.IsOpen = true;
            }
            catch (Exception ex)
            {
                TestForbiddenNotice.Severity = InfoBarSeverity.Warning;
                TestForbiddenNotice.Title = "Phản hồi máy chủ";
                TestForbiddenNotice.Message = ex.Message;
                TestForbiddenNotice.IsOpen = true;
            }
        }

        private static string GetInitialsHelper(string fullName, string username)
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

            return "NV";
        }
    }
}
