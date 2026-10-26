using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using catstume.Core;
using catstume.Shared;

namespace catstume.UI
{
    public sealed partial class CategoryPage : Page
    {
        private string _activeCatCode = "all";
        private string _priceFilter = "all";

        public CategoryPage()
        {
            InitializeComponent();
            Loaded += CategoryPage_Loaded;
            Unloaded += CategoryPage_Unloaded;
        }

        private async void CategoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            _activeCatCode = StoreCatalogService.CurrentCategoryCode ?? "all";
            StoreCatalogService.StateChanged += OnStateChanged;

            ProductCardFactory.AttachGlassElevation(CategoryHeaderGlass, 18f);
            ProductCardFactory.AttachTactilePress(PriceAllBtn, 3.0, 8f);
            ProductCardFactory.AttachTactilePress(PriceUnder250Btn, 2.6, 8f);
            ProductCardFactory.AttachTactilePress(PriceMidBtn, 2.6, 8f);
            ProductCardFactory.AttachTactilePress(PriceOver450Btn, 2.6, 8f);

            RenderCategoryPills();
            RenderFilteredProducts();

            // Tự động đồng bộ danh mục và sản phẩm mới nhất từ Supabase
            bool synced = await StoreCatalogService.SyncFromDatabaseAsync();
            if (synced)
            {
                RenderCategoryPills();
                RenderFilteredProducts();
            }
        }

        private void CategoryPage_Unloaded(object sender, RoutedEventArgs e)
        {
            StoreCatalogService.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged()
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                RenderCategoryPills();
                RenderFilteredProducts();
            });
        }

        private void RenderCategoryPills()
        {
            CategoryButtonsPanel.Children.Clear();
            var glassBrush = (Brush)Application.Current.Resources["GlassInputBrush"];
            var glassBorder = (Brush)Application.Current.Resources["Glass3DBorderBrush"];
            var primaryGrad = (Brush)Application.Current.Resources["PrimaryGradientBrush"];
            var primaryLip = (Brush)Application.Current.Resources["Primary3DLipBrush"];

            foreach (var cat in StoreCatalogService.Categories)
            {
                bool active = string.Equals(cat.Code, _activeCatCode, StringComparison.OrdinalIgnoreCase);
                var btn = new Button
                {
                    Height = 46,
                    Padding = new Thickness(12, 0, 16, 0),
                    CornerRadius = new CornerRadius(23),
                    Background = active ? primaryGrad : glassBrush,
                    BorderBrush = active ? primaryLip : glassBorder,
                    BorderThickness = new Thickness(1.2, 1.2, 1.2, 3.0),
                    Content = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 9,
                        Children =
                        {
                            new Border
                            {
                                Width = 32,
                                Height = 32,
                                CornerRadius = new CornerRadius(10),
                                Background = new SolidColorBrush(Colors.White),
                                Child = new Image
                                {
                                    Source = new SvgImageSource(new Uri(cat.IconSvg)),
                                    Width = 20,
                                    Height = 20,
                                    HorizontalAlignment = HorizontalAlignment.Center,
                                    VerticalAlignment = VerticalAlignment.Center
                                }
                            },
                            new TextBlock
                            {
                                Text = cat.Name,
                                FontSize = 13,
                                FontWeight = FontWeights.ExtraBold,
                                VerticalAlignment = VerticalAlignment.Center,
                                Foreground = active ? new SolidColorBrush(Colors.White) : ProductCardFactory.BrushFromHex("#1A2138")
                            }
                        }
                    }
                };
                ProductCardFactory.AttachTactilePress(btn, 3.2, 10f);

                btn.Click += (s, e) =>
                {
                    _activeCatCode = cat.Code;
                    StoreCatalogService.CurrentCategoryCode = cat.Code;
                    RenderCategoryPills();
                    RenderFilteredProducts();
                };

                CategoryButtonsPanel.Children.Add(btn);
            }
        }

        private void RenderFilteredProducts()
        {
            CategoryProductsWrapPanel.Children.Clear();
            IEnumerable<ProductItem> q = StoreCatalogService.Products;

            if (_activeCatCode != "all")
            {
                q = q.Where(p => string.Equals(p.CategoryCode, _activeCatCode, StringComparison.OrdinalIgnoreCase) ||
                                 p.CategoryId.ToString() == _activeCatCode);
            }

            q = _priceFilter switch
            {
                "under250" => q.Where(p => p.Price < 250000m),
                "mid" => q.Where(p => p.Price >= 250000m && p.Price <= 450000m),
                "over450" => q.Where(p => p.Price > 450000m),
                _ => q
            };

            string search = StoreCatalogService.CurrentSearchQuery?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(search))
            {
                q = q.Where(p =>
                    p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.CategoryName.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            var list = q.ToList();
            var catObj = StoreCatalogService.Categories.FirstOrDefault(c =>
                string.Equals(c.Code, _activeCatCode, StringComparison.OrdinalIgnoreCase) ||
                c.Id.ToString() == _activeCatCode);
            SelectedCategoryTitle.Text = catObj == null || catObj.Code == "all" ? "Danh mục thời trang" : catObj.Name;
            ResultCountText.Text = $"{list.Count} SP";

            if (list.Count == 0)
            {
                var emptyCard = new Border
                {
                    Background = (Brush)Application.Current.Resources["GlassCardBrush"],
                    BorderBrush = (Brush)Application.Current.Resources["Glass3DBorderBrush"],
                    BorderThickness = new Thickness(1.2, 1.2, 1.2, 3),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(36, 28, 36, 28),
                    Margin = new Thickness(0, 16, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Child = new StackPanel
                    {
                        Spacing = 8,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Children =
                        {
                            ProductCardFactory.CreateSvgIcon("category.svg", 32),
                            new TextBlock
                            {
                                Text = "Chưa có sản phẩm trong danh mục này",
                                FontSize = 14,
                                FontWeight = FontWeights.Bold,
                                Foreground = ProductCardFactory.BrushFromHex("#1A2138"),
                                HorizontalAlignment = HorizontalAlignment.Center
                            },
                            new TextBlock
                            {
                                Text = "Vui lòng chọn danh mục khác hoặc quay lại sau.",
                                FontSize = 12,
                                Foreground = ProductCardFactory.BrushFromHex("#64748B"),
                                HorizontalAlignment = HorizontalAlignment.Center
                            }
                        }
                    }
                };
                CategoryProductsWrapPanel.Children.Add(emptyCard);
            }
            else
            {
                foreach (var p in list)
                {
                    CategoryProductsWrapPanel.Children.Add(ProductCardFactory.CreateProductCard(p));
                }
            }
        }

        private void PriceFilter_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clicked) return;
            _priceFilter = clicked.Tag?.ToString() ?? "all";

            var btns = new[] { PriceAllBtn, PriceUnder250Btn, PriceMidBtn, PriceOver450Btn };
            foreach (var b in btns)
            {
                b.Style = (Style)Application.Current.Resources[
                    b == clicked ? "FilterPillButtonActiveStyle" : "FilterPillButtonStyle"];
            }

            RenderFilteredProducts();
        }
    }
}
