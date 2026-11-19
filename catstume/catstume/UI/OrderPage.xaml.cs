using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using catstume.Core;
using catstume.Shared;

namespace catstume.UI
{
    public sealed partial class OrderPage : Page
    {
        private string _statusFilter = "All";

        public OrderPage()
        {
            InitializeComponent();
            Loaded += OrderPage_Loaded;
            Unloaded += OrderPage_Unloaded;
        }

        private void OrderPage_Loaded(object sender, RoutedEventArgs e)
        {
            StoreCatalogService.StateChanged += OnStateChanged;

            ProductCardFactory.AttachGlassElevation(OrdersHeaderGlass, 18f);
            ProductCardFactory.AttachTactilePress(OrdAllBtn, 3.0, 8f);
            ProductCardFactory.AttachTactilePress(OrdPendingBtn, 2.6, 8f);
            ProductCardFactory.AttachTactilePress(OrdShippingBtn, 2.6, 8f);
            ProductCardFactory.AttachTactilePress(OrdCompletedBtn, 2.6, 8f);
            ProductCardFactory.AttachTactilePress(OpenCartFromOrderBtn, 3.6, 10f);

            RenderOrders();
        }

        private void OrderPage_Unloaded(object sender, RoutedEventArgs e)
        {
            StoreCatalogService.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged()
        {
            DispatcherQueue.TryEnqueue(RenderOrders);
        }

        private void RenderOrders()
        {
            OrdersListPanel.Children.Clear();
            List<OrderRecord> allOrders = new();
            try
            {
                var repo = catstume.Orders.OrderServices.Orders;
                var dbOrders = repo.SearchOrders("", "");
                allOrders = dbOrders.Select(o => new OrderRecord
                {
                    OrderId = o.OrderId,
                    CustomerName = !string.IsNullOrWhiteSpace(o.CustomerName) ? o.CustomerName : "Khách vãng lai",
                    OrderDate = o.OrderDate,
                    Status = o.Status,
                    PaymentMethod = o.PaymentMethod,
                    TotalAmount = o.TotalAmount,
                    ItemsSummary = !string.IsNullOrWhiteSpace(o.Note) ? o.Note : $"Đơn hàng gồm {o.ItemCount} sản phẩm",
                    ItemCount = o.ItemCount
                }).ToList();
            }
            catch
            {
                // Fallback nếu mất kết nối mạng
                allOrders = StoreCatalogService.Orders.ToList();
            }

            IEnumerable<OrderRecord> query = allOrders;

            if (_statusFilter != "All")
            {
                query = query.Where(o => string.Equals(o.Status, _statusFilter, StringComparison.OrdinalIgnoreCase));
            }

            var glassBrush = (Brush)Application.Current.Resources["GlassCardBrush"];
            var glassBorder = (Brush)Application.Current.Resources["Glass3DBorderBrush"];

            foreach (var ord in query)
            {
                var (statusBg, statusFg) = ord.Status switch
                {
                    "Shipping" => ("#DDE6F6FE", "#0284C7"),
                    "Completed" => ("#DDE6FCF5", "#0CA678"),
                    "Confirmed" => ("#DDF3EEFF", "#7C4DFF"),
                    _ => ("#DDFFF8DB", "#D97706")
                };

                var card = new Border
                {
                    Background = glassBrush,
                    BorderBrush = glassBorder,
                    BorderThickness = new Thickness(1.2, 1.2, 1.2, 3.4),
                    CornerRadius = new CornerRadius(18),
                    Padding = new Thickness(20, 14, 20, 14)
                };
                ProductCardFactory.AttachGlassElevation(card, 16f);

                var grid = new Grid { ColumnSpacing = 16 };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var leftStack = new StackPanel { Spacing = 5 };

                var topRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
                topRow.Children.Add(new TextBlock
                {
                    Text = ord.OrderCode,
                    FontSize = 15,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = ProductCardFactory.BrushFromHex("#181826"),
                    VerticalAlignment = VerticalAlignment.Center
                });

                topRow.Children.Add(new Border
                {
                    Background = ProductCardFactory.BrushFromHex(statusBg),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(9, 2, 9, 2),
                    Child = new TextBlock
                    {
                        Text = ord.StatusVietnamese,
                        FontSize = 11,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = ProductCardFactory.BrushFromHex(statusFg)
                    }
                });

                topRow.Children.Add(new TextBlock
                {
                    Text = $"{ord.OrderDateFormatted} · {ord.PaymentVietnamese}",
                    FontSize = 11.5,
                    Foreground = ProductCardFactory.BrushFromHex("#7C82A1"),
                    VerticalAlignment = VerticalAlignment.Center
                });

                leftStack.Children.Add(topRow);

                leftStack.Children.Add(new TextBlock
                {
                    Text = ord.ItemsSummary,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ProductCardFactory.BrushFromHex("#4A4E69"),
                    TextWrapping = TextWrapping.Wrap
                });

                Grid.SetColumn(leftStack, 0);
                grid.Children.Add(leftStack);

                var rightStack = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
                rightStack.Children.Add(new TextBlock
                {
                    Text = $"{ord.ItemCount} SP",
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = ProductCardFactory.BrushFromHex("#7C82A1"),
                    HorizontalAlignment = HorizontalAlignment.Right
                });
                rightStack.Children.Add(new TextBlock
                {
                    Text = ord.TotalFormatted,
                    FontSize = 16.5,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = ProductCardFactory.BrushFromHex("#D81B60"),
                    HorizontalAlignment = HorizontalAlignment.Right
                });

                Grid.SetColumn(rightStack, 1);
                grid.Children.Add(rightStack);

                card.Child = grid;
                OrdersListPanel.Children.Add(card);
            }
        }

        private void OrderFilter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clicked) return;
            _statusFilter = clicked.Tag?.ToString() ?? "All";

            var btns = new[] { OrdAllBtn, OrdPendingBtn, OrdShippingBtn, OrdCompletedBtn };
            foreach (var b in btns)
            {
                b.Style = (Style)Application.Current.Resources[
                    b == clicked ? "FilterPillButtonActiveStyle" : "FilterPillButtonStyle"];
            }

            RenderOrders();
        }

        private void OpenCartBtn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Current?.ToggleCartDrawer(true);
        }

        private void CreateOrderQuickBtn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Orders");
        }
    }
}
