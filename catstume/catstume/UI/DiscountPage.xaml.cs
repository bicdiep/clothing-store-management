using System;
using System.Linq;
using Windows.UI;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using catstume.Core;
using catstume.Shared;

namespace catstume.UI
{
    public sealed partial class DiscountPage : Page
    {
        public DiscountPage()
        {
            InitializeComponent();
            Loaded += DiscountPage_Loaded;
        }

        private void DiscountPage_Loaded(object sender, RoutedEventArgs e)
        {
            RenderVouchers();
            RenderSaleProducts();
        }

        private void RenderVouchers()
        {
            VouchersWrapPanel.Children.Clear();
            var glassBrush = (Brush)Application.Current.Resources["GlassCardBrush"];
            var glassBorder = (Brush)Application.Current.Resources["Glass3DBorderBrush"];
            var activeBorder = (Brush)Application.Current.Resources["GlassActive3DBorderBrush"];

            foreach (var v in StoreCatalogService.Vouchers)
            {
                bool isApplied = string.Equals(StoreCatalogService.AppliedVoucherCode, v.Code, StringComparison.OrdinalIgnoreCase);

                var card = new Border
                {
                    Width = 340,
                    Background = glassBrush,
                    BorderBrush = isApplied ? activeBorder : glassBorder,
                    BorderThickness = new Thickness(1.2, 1.2, 1.2, 3.6),
                    CornerRadius = new CornerRadius(18),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 0, 16, 16)
                };
                ProductCardFactory.AttachGlassElevation(card, 18f);

                var grid = new Grid { ColumnSpacing = 14 };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var leftStub = new Border
                {
                    Height = 76,
                    CornerRadius = new CornerRadius(14),
                    Background = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                    BorderBrush = glassBorder,
                    BorderThickness = new Thickness(1),
                    Child = new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Spacing = 4,
                        Children =
                        {
                            ProductCardFactory.CreateSvgIcon("voucher_ticket.svg", 22),
                            new TextBlock
                            {
                                Text = v.Code,
                                FontSize = 9.5,
                                FontWeight = FontWeights.ExtraBold,
                                Foreground = ProductCardFactory.BrushFromHex(v.AccentHex),
                                HorizontalAlignment = HorizontalAlignment.Center
                            }
                        }
                    }
                };
                Grid.SetColumn(leftStub, 0);
                grid.Children.Add(leftStub);

                var rightStack = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
                rightStack.Children.Add(new TextBlock
                {
                    Text = v.Title,
                    FontSize = 15,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = ProductCardFactory.BrushFromHex("#181826")
                });
                rightStack.Children.Add(new TextBlock
                {
                    Text = v.Subtitle,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ProductCardFactory.BrushFromHex("#4A4E69")
                });

                var btnStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
                if (isApplied)
                {
                    btnStack.Children.Add(ProductCardFactory.CreateSvgIcon("check_circle.svg", 13));
                }
                btnStack.Children.Add(new TextBlock
                {
                    Text = isApplied ? "Đang áp dụng" : "Áp dụng ngay",
                    FontSize = 11.5,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = new SolidColorBrush(Colors.White)
                });

                var applyBtn = new Button
                {
                    Content = btnStack,
                    Height = 32,
                    Padding = new Thickness(12, 0, 12, 0),
                    CornerRadius = new CornerRadius(10),
                    Margin = new Thickness(0, 4, 0, 0),
                    Background = isApplied
                        ? ProductCardFactory.BrushFromHex("#10B981")
                        : (Brush)Application.Current.Resources["PrimaryGradientBrush"],
                    BorderBrush = isApplied
                        ? ProductCardFactory.BrushFromHex("#047857")
                        : (Brush)Application.Current.Resources["Primary3DLipBrush"],
                    BorderThickness = new Thickness(1.2, 1.2, 1.2, 3.2)
                };
                ProductCardFactory.AttachTactilePress(applyBtn, 3.2, 8f);

                applyBtn.Click += (s, e) =>
                {
                    StoreCatalogService.ApplyVoucher(v.Code);
                    RenderVouchers();
                };

                rightStack.Children.Add(applyBtn);
                Grid.SetColumn(rightStack, 1);
                grid.Children.Add(rightStack);

                card.Child = grid;
                VouchersWrapPanel.Children.Add(card);
            }
        }

        private void RenderSaleProducts()
        {
            SaleProductsWrapPanel.Children.Clear();
            foreach (var p in StoreCatalogService.Products.Where(x => x.HasDiscount))
            {
                SaleProductsWrapPanel.Children.Add(ProductCardFactory.CreateProductCard(p));
            }
        }
    }
}
