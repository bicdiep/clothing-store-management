using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Npgsql;

namespace catstume.Products
{
    /// <summary>Danh sách và form thêm/sửa/ngưng bán sản phẩm.</summary>
    public sealed partial class ProductPage : Page
    {
        private readonly ProductService _service = new ProductService();
        private readonly ObservableCollection<ProductListItem> _productItems = new();
        private readonly ObservableCollection<ProductListItem> _variantProductItems = new();
        private Product? _editingProduct;
        private bool _loaded;
        private bool _suppressVariantSelection;

        public ProductPage()
        {
            InitializeComponent();
            ProductsList.ItemsSource = _productItems;
            VariantProductBox.ItemsSource = _variantProductItems;
        }

        private async void ProductPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;

            try
            {
                await LoadCategoriesAsync();
                await ReloadProductsAsync();
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không tải được dữ liệu", ex.Message);
            }
        }

        private async Task LoadCategoriesAsync(int? includeCategoryId = null)
        {
            var categories = await Task.Run(() => _service.GetCategories(includeCategoryId));
            CategoryBox.ItemsSource = categories;
            CategoryBox.DisplayMemberPath = nameof(CategoryOption.DisplayName);
            CategoryBox.SelectedValuePath = nameof(CategoryOption.CategoryId);
            FilterCategoryBox.ItemsSource = categories;
            FilterCategoryBox.DisplayMemberPath = nameof(CategoryOption.DisplayName);
            FilterCategoryBox.SelectedValuePath = nameof(CategoryOption.CategoryId);
        }

        private async Task ReloadProductsAsync()
        {
            int? selectedVariantProductId = (VariantProductBox.SelectedItem as ProductListItem)?.Product.ProductId;
            var filter = BuildProductFilter();
            var results = await Task.Run(() => (
                Filtered: _service.SearchProducts(filter),
                All: _service.SearchProducts(new ProductFilter())));

            _suppressVariantSelection = true;
            _productItems.Clear();
            foreach (Product product in results.Filtered)
                _productItems.Add(new ProductListItem(product));
            _variantProductItems.Clear();
            foreach (Product product in results.All)
                _variantProductItems.Add(new ProductListItem(product));
            VariantProductBox.SelectedItem = selectedVariantProductId.HasValue
                ? _variantProductItems.FirstOrDefault(item => item.Product.ProductId == selectedVariantProductId.Value)
                : null;
            _suppressVariantSelection = false;
            CountText.Text = $"({results.Filtered.Count})";

            if (VariantProductBox.SelectedItem is ProductListItem selectedItem)
                ShowVariantEditor(selectedItem.Product);
            else
            {
                VariantEditorHost.Content = null;
                VariantPromptText.Visibility = Visibility.Visible;
            }
        }

        private ProductFilter BuildProductFilter()
        {
            double minimum = MinimumPriceBox.Value;
            double maximum = MaximumPriceBox.Value;
            bool? isActive = StatusFilterBox.SelectedIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            return new ProductFilter
            {
                Keyword = SearchBox.Text,
                CategoryId = (FilterCategoryBox.SelectedItem as CategoryOption)?.CategoryId,
                MinimumPrice = double.IsFinite(minimum) ? (decimal)minimum : null,
                MaximumPrice = double.IsFinite(maximum) ? (decimal)maximum : null,
                IsActive = isActive
            };
        }

        private async void ApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ReloadProductsAsync();
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không lọc được sản phẩm", ex.Message);
            }
        }

        private async void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            FilterCategoryBox.SelectedIndex = -1;
            MinimumPriceBox.Value = double.NaN;
            MaximumPriceBox.Value = double.NaN;
            StatusFilterBox.SelectedIndex = 0;
            try
            {
                await ReloadProductsAsync();
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không tải được sản phẩm", ex.Message);
            }
        }

        private async void SaveProduct_Click(object sender, RoutedEventArgs e)
        {
            SaveButton.IsEnabled = false;
            try
            {
                var category = CategoryBox.SelectedItem as CategoryOption;
                double priceValue = PriceBox.Value;
                var product = new Product
                {
                    ProductId = _editingProduct?.ProductId ?? 0,
                    CategoryId = category?.CategoryId ?? 0,
                    CategoryName = category?.Name ?? string.Empty,
                    Name = NameBox.Text,
                    Brand = BrandBox.Text,
                    Description = DescriptionBox.Text,
                    Price = double.IsFinite(priceValue) ? (decimal)priceValue : 0m,
                    ImageUrl = ImageUrlBox.Text,
                    IsActive = ActiveToggle.IsOn
                };

                var errors = await Task.Run(() => _service.SaveProduct(product));
                if (errors.Count > 0)
                {
                    await ShowMessageAsync("Kiểm tra lại thông tin", string.Join(Environment.NewLine, errors));
                    return;
                }

                await ReloadProductsAsync();
                await ResetFormAsync();
                await ShowMessageAsync("Đã lưu", "Thông tin sản phẩm đã được lưu.");
            }
            catch (PostgresException ex)
            {
                string message = ex.SqlState == PostgresErrorCodes.ForeignKeyViolation
                    ? "Danh mục không còn tồn tại. Hãy tải lại form và chọn danh mục khác."
                    : Database.ToUserMessage(ex);
                await ShowMessageAsync("Không lưu được sản phẩm", message);
            }
            catch (NpgsqlException ex)
            {
                await ShowMessageAsync("Lỗi cơ sở dữ liệu", Database.ToUserMessage(ex));
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không lưu được sản phẩm", ex.Message);
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }

        private async void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not Product product)
                return;

            _editingProduct = product;
            FormTitle.Text = "Sửa sản phẩm";
            SaveButton.Content = "Cập nhật sản phẩm";
            NameBox.Text = product.Name;
            BrandBox.Text = product.Brand ?? string.Empty;
            DescriptionBox.Text = product.Description ?? string.Empty;
            ImageUrlBox.Text = product.ImageUrl ?? string.Empty;
            PriceBox.Value = (double)product.Price;
            ActiveToggle.IsOn = product.IsActive;

            try
            {
                await LoadCategoriesAsync(product.CategoryId);
                CategoryBox.SelectedValue = product.CategoryId;
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không tải được danh mục", ex.Message);
            }
        }

        private void VariantProductBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressVariantSelection)
                return;

            if (VariantProductBox.SelectedItem is ProductListItem selectedItem)
                ShowVariantEditor(selectedItem.Product);
            else
            {
                VariantEditorHost.Content = null;
                VariantPromptText.Visibility = Visibility.Visible;
            }
        }

        private void ShowVariantEditor(Product product)
        {
            VariantPromptText.Visibility = Visibility.Collapsed;
            VariantEditorHost.Content = new ProductVariantEditor(product)
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
        }

        private async void ToggleStatus_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not Product product)
                return;

            bool nextStatus = !product.IsActive;
            if (!nextStatus && !await ConfirmAsync(
                    "Ngưng bán sản phẩm",
                    $"Ngưng bán '{product.Name}'? Dữ liệu và lịch sử bán vẫn được giữ lại."))
            {
                return;
            }

            try
            {
                bool updated = await Task.Run(() => _service.SetProductActive(product.ProductId, nextStatus));
                if (!updated)
                {
                    await ShowMessageAsync("Không tìm thấy sản phẩm", "Sản phẩm có thể đã bị xóa ở nơi khác.");
                    return;
                }

                await ReloadProductsAsync();
                if (_editingProduct?.ProductId == product.ProductId)
                    await ResetFormAsync();
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không cập nhật được trạng thái", ex.Message);
            }
        }

        private async void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ResetFormAsync();
            }
            catch (Exception ex)
            {
                await ShowMessageAsync("Không tải được danh mục", ex.Message);
            }
        }

        private async Task ResetFormAsync()
        {
            _editingProduct = null;
            FormTitle.Text = "Thêm sản phẩm";
            SaveButton.Content = "Lưu sản phẩm";
            NameBox.Text = string.Empty;
            BrandBox.Text = string.Empty;
            DescriptionBox.Text = string.Empty;
            ImageUrlBox.Text = string.Empty;
            PriceBox.Value = 0;
            ActiveToggle.IsOn = true;
            await LoadCategoriesAsync();
            CategoryBox.SelectedIndex = -1;
        }

        private async Task ShowMessageAsync(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                CloseButtonText = "Đóng",
                XamlRoot = XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async Task<bool> ConfirmAsync(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                PrimaryButtonText = "Ngưng bán",
                CloseButtonText = "Hủy",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
    }
}
