using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.UI;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using catstume.Core;
using catstume.Products;
using catstume.Reports;
using catstume.Shared;

namespace catstume.UI
{
    /// <summary>
    /// HomePage — Trang chủ Catstume Boutique (Clean Harmonious Glass × 3D Tactile UI).
    /// </summary>
    public sealed partial class HomePage : Page
    {
        private string _selectedCategoryCode = "all";
        private string _selectedFilterMode = "all";
        private int _selectedSortIndex = 0;
        private bool _isLoaded;
        private readonly List<ProductItem> _dbProducts = new();
        private readonly ProductService _productService = new();

        public HomePage()
        {
            InitializeComponent();
            Loaded += HomePage_Loaded;
            Unloaded += HomePage_Unloaded;
        }

        private async void HomePage_Loaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = true;
            _selectedCategoryCode = StoreCatalogService.CurrentCategoryCode ?? "all";
            StoreCatalogService.StateChanged += OnCatalogStateChanged;

            // Attach Glass Elevation & Tactile 3D Button Physics (Moderate Elevation)
            ProductCardFactory.AttachGlassElevation(HeroGlassBorder, 10f);
            ProductCardFactory.AttachGlassElevation(FilterGlassBorder, 8f);
            ProductCardFactory.AttachGlassElevation(ClubGlassBanner, 8f);

            ProductCardFactory.AttachTactilePress(HeroShopNowBtn, 2.2, 6f);
            ProductCardFactory.AttachTactilePress(ViewAllCatBtn, 1.8, 6f);
            ProductCardFactory.AttachTactilePress(FilterAllBtn, 2.2, 6f);
            ProductCardFactory.AttachTactilePress(FilterFeaturedBtn, 1.8, 6f);
            ProductCardFactory.AttachTactilePress(FilterNewBtn, 1.8, 6f);
            ProductCardFactory.AttachTactilePress(FilterSaleBtn, 1.8, 6f);
            ProductCardFactory.AttachTactilePress(FilterFavBtn, 1.8, 6f);
            ProductCardFactory.AttachTactilePress(SaveClubVoucherBtn, 2.2, 6f);
            ProductCardFactory.AttachTactilePress(ClubViewVouchersBtn, 2.0, 6f);
            ProductCardFactory.AttachTactilePress(ResetFilterEmptyBtn, 2.2, 6f);

            RenderCategories();
            RenderProducts();

            await LoadProductsFromDatabaseAsync();
        }

        private void HomePage_Unloaded(object sender, RoutedEventArgs e)
        {
            _isLoaded = false;
            StoreCatalogService.StateChanged -= OnCatalogStateChanged;
        }

        private void OnCatalogStateChanged()
        {
            if (!_isLoaded) return;
            DispatcherQueue.TryEnqueue(() =>
            {
                RenderCategories();
                RenderProducts();
            });
        }

        public void ScrollToOffset(double verticalOffset)
        {
            MainScrollViewer.ChangeView(null, verticalOffset, null, true);
        }

        private void RenderCategories()
        {
            CategoriesRowPanel.Children.Clear();
            var categories = StoreCatalogService.Categories.Where(c => c.Code != "all").ToList();
            var glassBrush = (Brush)Application.Current.Resources["GlassCardBrush"];
            var glassBorder = (Brush)Application.Current.Resources["Glass3DBorderBrush"];
            var primaryGrad = (Brush)Application.Current.Resources["PrimaryGradientBrush"];
            var primaryLip = (Brush)Application.Current.Resources["Primary3DLipBrush"];

            for (int idx = 0; idx < categories.Count; idx++)
            {
                var cat = categories[idx];
                bool isActive = string.Equals(cat.Code, _selectedCategoryCode, StringComparison.OrdinalIgnoreCase);

                int count = (_dbProducts.Count > 0 ? _dbProducts : StoreCatalogService.Products)
                    .Count(p => string.Equals(p.CategoryCode, cat.Code, StringComparison.OrdinalIgnoreCase));

                var cardBtn = new Button
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Left,
                    Height = 62,
                    Padding = new Thickness(10, 6, 8, 6),
                    CornerRadius = new CornerRadius(18),
                    Background = isActive ? primaryGrad : glassBrush,
                    BorderBrush = isActive ? primaryLip : glassBorder,
                    BorderThickness = new Thickness(1.0, 1.0, 1.0, 2.0),
                    Tag = cat.Code
                };
                ProductCardFactory.AttachTactilePress(cardBtn, 2.0, 6f);

                var rowStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    VerticalAlignment = VerticalAlignment.Center
                };

                string iconBrushKey = cat.Code switch
                {
                    "tshirt" or "shirt" => "SecondarySoftBrush",
                    "pants" => "AccentMintSoftBrush",
                    "accessory" => "AccentPeachSoftBrush",
                    _ => "PrimarySoftBrush"
                };

                var iconBox = new Border
                {
                    Width = 36,
                    Height = 36,
                    CornerRadius = new CornerRadius(11),
                    Background = isActive
                        ? new SolidColorBrush(Colors.White)
                        : (Brush)Application.Current.Resources[iconBrushKey],
                    BorderBrush = new SolidColorBrush(Colors.White),
                    BorderThickness = new Thickness(1),
                    Child = new Image
                    {
                        Source = new SvgImageSource(new Uri(cat.IconSvg)),
                        Width = 22,
                        Height = 22,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                rowStack.Children.Add(iconBox);

                var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1 };
                textStack.Children.Add(new TextBlock
                {
                    Text = cat.Name,
                    FontSize = 12.5,
                    FontWeight = FontWeights.ExtraBold,
                    TextWrapping = TextWrapping.NoWrap,
                    Foreground = isActive
                        ? new SolidColorBrush(Colors.White)
                        : (Brush)Application.Current.Resources["TextPrimaryBrush"]
                });
                textStack.Children.Add(new TextBlock
                {
                    Text = $"{count} SP",
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = isActive
                        ? new SolidColorBrush(Color.FromArgb(235, 255, 255, 255))
                        : (Brush)Application.Current.Resources["TextMutedBrush"]
                });
                rowStack.Children.Add(textStack);

                cardBtn.Content = rowStack;
                cardBtn.Click += (s, e) =>
                {
                    if (string.Equals(_selectedCategoryCode, cat.Code, StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedCategoryCode = "all";
                        StoreCatalogService.CurrentCategoryCode = "all";
                    }
                    else
                    {
                        _selectedCategoryCode = cat.Code;
                        StoreCatalogService.CurrentCategoryCode = cat.Code;
                    }
                    RenderCategories();
                    RenderProducts();
                };

                if (idx < CategoriesRowPanel.ColumnDefinitions.Count)
                {
                    Grid.SetColumn(cardBtn, idx);
                }
                CategoriesRowPanel.Children.Add(cardBtn);
            }
        }

        private void RenderProducts()
        {
            if (ProductsWrapPanel == null) return;
            ProductsWrapPanel.Children.Clear();

            IEnumerable<ProductItem> query = _dbProducts.Count > 0 ? _dbProducts : StoreCatalogService.Products;

            if (!string.IsNullOrWhiteSpace(_selectedCategoryCode) && _selectedCategoryCode != "all")
            {
                query = query.Where(p => string.Equals(p.CategoryCode, _selectedCategoryCode, StringComparison.OrdinalIgnoreCase));
            }

            switch (_selectedFilterMode)
            {
                case "featured":
                    query = query.Where(p => p.IsFeatured);
                    break;
                case "new":
                    query = query.Where(p => p.IsNewArrival);
                    break;
                case "sale":
                    query = query.Where(p => p.HasDiscount);
                    break;
                case "favorite":
                    query = query.Where(p => p.IsFavorite);
                    break;
            }

            string search = StoreCatalogService.CurrentSearchQuery?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.CategoryName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.StyleTag.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            query = _selectedSortIndex switch
            {
                1 => query.OrderBy(p => p.Price),
                2 => query.OrderByDescending(p => p.Price),
                3 => query.OrderByDescending(p => p.Rating).ThenByDescending(p => p.SoldCount),
                _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.SoldCount)
            };

            var list = query.ToList();

            var selectedCat = StoreCatalogService.Categories.FirstOrDefault(c => c.Code == _selectedCategoryCode);
            string baseTitle = selectedCat == null || selectedCat.Code == "all"
                ? "Bộ sưu tập"
                : selectedCat.Name;

            if (!string.IsNullOrEmpty(search))
            {
                baseTitle = $"Tìm: \"{search}\"";
            }

            ProductSectionTitle.Text = baseTitle;
            ProductCountBadgeText.Text = $"{list.Count} SP";

            if (list.Count == 0)
            {
                EmptyStateCard.Visibility = Visibility.Visible;
                return;
            }

            EmptyStateCard.Visibility = Visibility.Collapsed;

            foreach (var product in list)
            {
                var card = ProductCardFactory.CreateProductCard(product);
                ProductsWrapPanel.Children.Add(card);
            }
        }

        private void FilterModeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button clicked) return;
            _selectedFilterMode = clicked.Tag?.ToString() ?? "all";

            var buttons = new[] { FilterAllBtn, FilterFeaturedBtn, FilterNewBtn, FilterSaleBtn, FilterFavBtn };
            foreach (var btn in buttons)
            {
                btn.Style = (Style)Application.Current.Resources[
                    btn == clicked ? "FilterPillButtonActiveStyle" : "FilterPillButtonStyle"];
            }

            RenderProducts();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded) return;
            _selectedSortIndex = SortComboBox.SelectedIndex;
            RenderProducts();
        }

        private void ShopNowHeroBtn_Click(object sender, RoutedEventArgs e)
        {
            MainScrollViewer.ChangeView(null, 360, null, false);
        }

        private void ViewAllCategoriesBtn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Category");
        }

        private void ResetFiltersBtn_Click(object sender, RoutedEventArgs e)
        {
            _selectedCategoryCode = "all";
            _selectedFilterMode = "all";
            StoreCatalogService.CurrentCategoryCode = "all";
            MainWindow.Current?.SetSearchQuery(string.Empty);
            RenderCategories();
            RenderProducts();
        }

        private void SaveClubVoucherBtn_Click(object sender, RoutedEventArgs e)
        {
            StoreCatalogService.ApplyVoucher("CATSTUME50");
            MainWindow.Current?.ToggleCartDrawer(true);
        }

        private void ExploreVoucherHeroBtn_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Discount");
        }

        private async Task LoadProductsFromDatabaseAsync()
        {
            try
            {
                var products = await _productService.GetAllProductsAsync();
                if (products != null && products.Count > 0)
                {
                    _dbProducts.Clear();
                    foreach (var p in products.Where(x => x.IsActive))
                    {
                        _dbProducts.Add(new ProductItem
                        {
                            Id = p.ProductId,
                            CategoryId = p.CategoryId,
                            CategoryCode = GetCategoryCode(p.CategoryId),
                            CategoryName = p.CategoryName,
                            Name = p.Name,
                            Brand = p.Brand ?? "Catstume",
                            Description = p.Description ?? "",
                            Price = p.Price,
                            OriginalPrice = p.Price * 1.15m,
                            ImageUrl = p.ImageUrl,
                            IllustrationType = GetIllustrationForCategory(p.CategoryId),
                            StudioBgHex = "#FFF5F7",
                            GarmentPrimaryHex = "#F43F5E",
                            GarmentSecondaryHex = "#FDA4AF",
                            GarmentAccentHex = "#FFFFFF",
                            BadgeText = p.ProductId % 3 == 0 ? "Bán chạy" : (p.ProductId % 2 == 0 ? "Mới về" : null),
                            BadgeKind = p.ProductId % 3 == 0 ? "Best" : (p.ProductId % 2 == 0 ? "New" : "None"),
                            Rating = 4.8 + (p.ProductId % 3) * 0.1,
                            SoldCount = 40 + (p.ProductId * 7),
                            StockQty = 25,
                            Sizes = new List<string> { "S", "M", "L", "XL" },
                            Colors = new List<ProductColorOption>
                            {
                                new ProductColorOption { Name = "Hồng Pastel", Hex = "#F472B6" },
                                new ProductColorOption { Name = "Trắng", Hex = "#FFFFFF" },
                                new ProductColorOption { Name = "Đen", Hex = "#1E1E24" }
                            }
                        });
                    }

                    DispatcherQueue.TryEnqueue(() =>
                    {
                        RenderCategories();
                        RenderProducts();
                    });
                }
            }
            catch
            {
                // Fallback to canonical mock products gracefully without throwing UI exceptions
            }
        }

        private static string GetCategoryCode(int categoryId) => categoryId switch
        {
            1 => "tshirt",
            2 => "shirt",
            3 => "pants",
            4 => "pants",
            5 => "dress",
            6 => "jacket",
            _ => "all"
        };

        private static string GetIllustrationForCategory(int categoryId) => categoryId switch
        {
            1 => "TShirt",
            2 => "Shirt",
            3 or 4 => "Pants",
            5 => "Dress",
            6 => "Hoodie",
            _ => "Hoodie"
        };
    }
}
