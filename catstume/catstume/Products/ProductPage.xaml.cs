using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core;
using catstume.Core.Enums;
using catstume.Services;
using catstume.Shared;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Npgsql;
using Windows.UI;

namespace catstume.Products
{
    /// <summary>Danh sách và form thêm/sửa/ngưng bán sản phẩm.</summary>
    public sealed partial class ProductPage : Page
    {
        /// <summary>Service dùng để đọc và ghi sản phẩm, danh mục và biến thể.</summary>
        private readonly ProductService _service = new ProductService();
        /// <summary>Các sản phẩm khớp bộ lọc đang hiển thị ở tab sản phẩm.</summary>
        private readonly ObservableCollection<ProductListItem> _productItems = new();
        /// <summary>Danh sách đầy đủ dùng để chọn sản phẩm ở tab biến thể.</summary>
        private readonly ObservableCollection<ProductListItem> _variantProductItems = new();
        /// <summary>Sản phẩm đang được chỉnh sửa trong form; null khi thêm mới.</summary>
        private Product? _editingProduct;
        /// <summary>Đánh dấu dữ liệu trang đã được nạp lần đầu.</summary>
        private bool _loaded;
        /// <summary>Tạm bỏ qua sự kiện chọn sản phẩm khi đang nạp lại danh sách.</summary>
        private bool _suppressVariantSelection;

        /// <summary>Chỉ Admin và Manager được thêm, sửa, xóa sản phẩm và biến thể.</summary>
        private static bool CanManageProducts =>
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Admin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Manager, StringComparison.OrdinalIgnoreCase);

        /// <summary>Admin, Manager và Warehouse được cập nhật tình trạng mở/ngưng bán sản phẩm.</summary>
        private static bool CanToggleProductStatus =>
            CanManageProducts ||
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Warehouse, StringComparison.OrdinalIgnoreCase);

        /// <summary>Khởi tạo trang quản lý sản phẩm, kết nối danh sách và áp dụng màu theo theme.</summary>
        public ProductPage()
        {
            InitializeComponent();
            ActualThemeChanged += ProductPage_ActualThemeChanged;
            ApplyProductThemeResources();
            ApplyRolePermissions();
            ProductsList.ItemsSource = _productItems;
            VariantProductBox.ItemsSource = _variantProductItems;
        }

        /// <summary>Ẩn/hiện form thêm/sửa sản phẩm theo vai trò hiện tại (UX bổ trợ cho RBAC phía server).</summary>
        private void ApplyRolePermissions()
        {
            bool canManage = CanManageProducts;
            ProductFormBorder.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
            ProductFormColumn.Width = canManage ? new GridLength(340) : new GridLength(0);
        }

        /// <summary>Cập nhật bảng màu của trang khi Windows đổi sáng/tối.</summary>
        private void ProductPage_ActualThemeChanged(FrameworkElement sender, object args) =>
            ApplyProductThemeResources();

        /// <summary>Gán màu chữ, nền, viền và màu nhấn phù hợp với theme hiện tại của trang.</summary>
        private void ApplyProductThemeResources()
        {
            bool dark = ActualTheme == ElementTheme.Dark;

            SetThemeBrush("TextPrimaryBrush", dark ? "#FFF4F6FB" : "#FF1A2138");
            SetThemeBrush("TextSecondaryBrush", dark ? "#FFD1D6E2" : "#FF4A5578");
            SetThemeBrush("TextMutedBrush", dark ? "#FFAEB6C8" : "#FF6B7895");
            SetThemeBrush("TextControlHeaderForeground", dark ? "#FFF4F6FB" : "#FF1A2138");
            SetThemeBrush("ComboBoxHeaderForeground", dark ? "#FFF4F6FB" : "#FF1A2138");
            SetThemeBrush("TextControlPlaceholderForeground", dark ? "#FFAEB6C8" : "#FF7E8BA8");
            SetThemeBrush("ComboBoxPlaceHolderForeground", dark ? "#FFAEB6C8" : "#FF7E8BA8");
            SetThemeBrush("PrimaryDarkBrush", dark ? "#FFFF91B4" : "#FFC91A58");
            SetThemeBrush("SecondaryDarkBrush", dark ? "#FF7DD3FC" : "#FF0369A1");
            SetThemeBrush("BorderSubtleBrush", dark ? "#FF42495A" : "#FFDCE6F5");
            SetThemeBrush("GlassCardBrush", dark ? "#FF252B38" : "#FFF8FAFD");
            SetThemeBrush("GlassCardSoftBrush", dark ? "#FF303747" : "#FFFFFFFF");
            SetThemeBrush("GlassInputBrush", dark ? "#FF303747" : "#FFF9FBFF");
            SetThemeBrush("GlassButtonBrush", dark ? "#FF343B4D" : "#FFF8FAFC");
            SetThemeBrush("Glass3DBorderBrush", dark ? "#FF555D70" : "#FFDCE6F5");
            SetThemeBrush("PrimarySoftBrush", dark ? "#FF382735" : "#FFFFF0F6");
            SetThemeBrush("SecondarySoftBrush", dark ? "#FF203442" : "#FFEAF6FF");
        }

        /// <summary>Tạo cọ màu từ mã ARGB và gán vào tài nguyên giao diện của trang.</summary>
        /// <param name="key">Tên resource brush cần cập nhật.</param>
        /// <param name="color">Mã màu dạng #AARRGGBB.</param>
        private void SetThemeBrush(string key, string color)
        {
            Resources[key] = new SolidColorBrush(Color.FromArgb(
                Convert.ToByte(color.Substring(1, 2), 16),
                Convert.ToByte(color.Substring(3, 2), 16),
                Convert.ToByte(color.Substring(5, 2), 16),
                Convert.ToByte(color.Substring(7, 2), 16)));
        }

        /// <summary>Tải danh mục và danh sách sản phẩm lần đầu khi trang được mở.</summary>
        private async void ProductPage_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyProductThemeResources();
            ApplyRolePermissions();
            if (_loaded) return;
            _loaded = true;

            try
            {
                await LoadCategoriesAsync();
                await ReloadProductsAsync();
            }
            catch (ApiException ex)
            {
                string msg = ex.IsNetworkError ? "Không thể kết nối đến máy chủ API." : (!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message);
                await DialogHelper.ShowErrorAsync(msg, "Lỗi kết nối API", XamlRoot);
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(ex.Message, "Không tải được dữ liệu", XamlRoot);
            }
        }

        /// <summary>Lấy danh mục và gắn chúng vào bộ chọn của form cùng bộ lọc.</summary>
        /// <param name="includeCategoryId">Danh mục hiện tại cần đưa vào khi đang sửa sản phẩm.</param>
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

        /// <summary>Tải danh sách theo bộ lọc và danh sách đầy đủ cho bộ chọn sản phẩm/biến thể.</summary>
        private async Task ReloadProductsAsync()
        {
            ProductListLoadingRing.Visibility = Visibility.Visible;
            ProductListLoadingRing.IsActive = true;
            try
            {
                int? selectedVariantProductId = (VariantProductBox.SelectedItem as ProductListItem)?.Product.ProductId;
                var filter = BuildProductFilter();
                var results = await Task.Run(() => (
                    Filtered: _service.SearchProducts(filter),
                    All: _service.SearchProducts(new ProductFilter())));

                _suppressVariantSelection = true;
                bool canEdit = CanManageProducts;
                bool canToggle = CanToggleProductStatus;
                _productItems.Clear();
                foreach (Product product in results.Filtered)
                    _productItems.Add(new ProductListItem(product, canEdit, canToggle));
                _variantProductItems.Clear();
                foreach (Product product in results.All)
                    _variantProductItems.Add(new ProductListItem(product, canEdit, canToggle));
                VariantProductBox.SelectedItem = selectedVariantProductId.HasValue
                    ? _variantProductItems.FirstOrDefault(item => item.Product.ProductId == selectedVariantProductId.Value)
                    : null;
                _suppressVariantSelection = false;
                CountText.Text = $"({results.Filtered.Count})";
                ProductResultsInfoBar.Message = results.Filtered.Count == 0
                    ? BuildNoResultsMessage(filter)
                    : string.Empty;
                ProductResultsInfoBar.IsOpen = results.Filtered.Count == 0;

                if (VariantProductBox.SelectedItem is ProductListItem selectedItem)
                    ShowVariantEditor(selectedItem.Product);
                else
                {
                    VariantEditorHost.Content = null;
                    VariantPromptText.Visibility = Visibility.Visible;
                }
            }
            finally
            {
                ProductListLoadingRing.Visibility = Visibility.Collapsed;
                ProductListLoadingRing.IsActive = false;
            }
        }

        /// <summary>Đọc các trường bộ lọc trên giao diện và tạo đối tượng điều kiện tìm kiếm.</summary>
        /// <returns>Bộ lọc sản phẩm với giá trị null cho các tiêu chí không được chọn.</returns>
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

        /// <summary>Tạo thông báo không có kết quả, nêu rõ các điều kiện người dùng đã nhập.</summary>
        /// <param name="filter">Bộ lọc vừa được áp dụng.</param>
        /// <returns>Thông báo phù hợp khi danh sách kết quả rỗng.</returns>
        private string BuildNoResultsMessage(ProductFilter filter)
        {
            var constraints = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(filter.Keyword))
                constraints.Add($"tên chứa ‘{filter.Keyword.Trim()}’");
            if (FilterCategoryBox.SelectedItem is CategoryOption category)
                constraints.Add($"danh mục ‘{category.Name}’");
            if (filter.MinimumPrice.HasValue)
                constraints.Add($"giá từ {filter.MinimumPrice.Value:N0}đ");
            if (filter.MaximumPrice.HasValue)
                constraints.Add($"giá đến {filter.MaximumPrice.Value:N0}đ");
            if (filter.IsActive.HasValue)
                constraints.Add(filter.IsActive.Value ? "đang bán" : "ngưng bán");

            return constraints.Count == 0
                ? "Chưa có sản phẩm nào trong danh sách."
                : $"Không có sản phẩm khớp với điều kiện: {string.Join(" · ", constraints)}. Thử nới rộng hoặc xóa bớt bộ lọc.";
        }

        /// <summary>Áp dụng các điều kiện tìm kiếm và hiển thị lỗi nếu truy vấn thất bại.</summary>
        private async void ApplyFilters_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ReloadProductsAsync();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(ex.Message, "Không lọc được sản phẩm", XamlRoot);
            }
        }

        /// <summary>Xóa các điều kiện tìm kiếm rồi tải lại toàn bộ sản phẩm.</summary>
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
                await DialogHelper.ShowErrorAsync(ex.Message, "Không tải được sản phẩm", XamlRoot);
            }
        }

        /// <summary>Thu thập, kiểm tra và lưu thông tin sản phẩm mới hoặc sản phẩm đang sửa.</summary>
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
                    await DialogHelper.ShowErrorAsync(string.Join(Environment.NewLine, errors), "Kiểm tra lại thông tin", XamlRoot);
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
                await DialogHelper.ShowErrorAsync(message, "Không lưu được sản phẩm", XamlRoot);
            }
            catch (NpgsqlException ex)
            {
                await DialogHelper.ShowErrorAsync(Database.ToUserMessage(ex), "Lỗi cơ sở dữ liệu", XamlRoot);
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(ex.Message, "Không lưu được sản phẩm", XamlRoot);
            }
            finally
            {
                SaveButton.IsEnabled = true;
            }
        }

        /// <summary>Đưa thông tin sản phẩm được chọn lên form và tải danh mục hiện tại của sản phẩm.</summary>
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
                await DialogHelper.ShowErrorAsync(ex.Message, "Không tải được danh mục", XamlRoot);
            }
        }

        /// <summary>Hiển thị trình quản lý biến thể theo sản phẩm được chọn trong tab biến thể.</summary>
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

        /// <summary>Tạo và gắn trình chỉnh sửa biến thể cho sản phẩm được truyền vào.</summary>
        /// <param name="product">Sản phẩm cần xem hoặc quản lý biến thể.</param>
        private void ShowVariantEditor(Product product)
        {
            VariantPromptText.Visibility = Visibility.Collapsed;
            VariantEditorHost.Content = new ProductVariantEditor(product)
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
        }

        /// <summary>Mở/ngưng bán sản phẩm sau khi xác nhận và làm mới danh sách.</summary>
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
                    await DialogHelper.ShowErrorAsync("Sản phẩm có thể đã bị xóa ở nơi khác.", "Không tìm thấy sản phẩm", XamlRoot);
                    return;
                }

                await ReloadProductsAsync();
                if (_editingProduct?.ProductId == product.ProductId)
                    await ResetFormAsync();
            }
            catch (ApiException ex)
            {
                string msg = ex.IsNetworkError
                    ? "Không thể kết nối đến máy chủ API."
                    : (!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message);
                await DialogHelper.ShowErrorAsync(msg, ex.Title, XamlRoot);
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(ex.Message, "Không cập nhật được trạng thái", XamlRoot);
            }
        }

        /// <summary>Xóa nội dung form và chuyển về trạng thái thêm sản phẩm mới.</summary>
        private async void ClearForm_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ResetFormAsync();
            }
            catch (Exception ex)
            {
                await DialogHelper.ShowErrorAsync(ex.Message, "Không tải được danh mục", XamlRoot);
            }
        }

        /// <summary>Đặt lại các trường sản phẩm, tải danh mục mới nhất và bỏ lựa chọn danh mục.</summary>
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

        /// <summary>Hiển thị hộp thoại thông tin với tiêu đề và nội dung được cung cấp.</summary>
        /// <param name="title">Tiêu đề hộp thoại.</param>
        /// <param name="message">Thông tin hoặc lỗi cần hiển thị.</param>
        private async Task ShowMessageAsync(string title, string message)
        {
            await DialogHelper.ShowSuccessAsync(message, title, XamlRoot);
        }

        /// <summary>Yêu cầu xác nhận thao tác có ảnh hưởng đến trạng thái dữ liệu.</summary>
        /// <param name="title">Tiêu đề hộp thoại xác nhận.</param>
        /// <param name="message">Mô tả thao tác cần xác nhận.</param>
        /// <returns>True nếu người dùng chọn nút chính; ngược lại là false.</returns>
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
