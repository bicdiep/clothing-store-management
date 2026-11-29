using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using catstume.Core;
using catstume.Core.DTOs.Categories;
using catstume.Services;
using catstume.Shared;
using catstume.UI;

namespace catstume.Categories
{
    public sealed partial class CategoriesPage : Page
    {
        private readonly CategoryApiService _categoryApi = new();

        public CategoriesPage()
        {
            InitializeComponent();
            Loaded += CategoriesPage_Loaded;
        }

        private void CategoriesPage_Loaded(object sender, RoutedEventArgs e)
        {
            bool canManage = AuthService.Instance.CurrentRole == "Admin" || AuthService.Instance.CurrentRole == "Manager";
            AddCategoryQuickBtn.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
            LoadCategories(string.Empty);
        }

        private void CategorySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadCategories(CategorySearchBox.Text);
        }

        private async void LoadCategories(string query)
        {
            CategoriesLoadingRing.Visibility = Visibility.Visible;
            CategoriesLoadingRing.IsActive = true;
            CategoriesListContainer.Children.Clear();

            try
            {
                var dtos = await _categoryApi.GetAllAsync(query);
                var categories = dtos.Select(d => new Category
                {
                    CategoryId = d.CategoryId,
                    Name = d.Name,
                    Description = d.Description,
                    IsActive = d.IsActive,
                    ProductCount = d.ProductCount
                }).ToList();

                CategoryCountStatus.Text = string.IsNullOrWhiteSpace(query)
                    ? $"Tổng cộng: {categories.Count} danh mục"
                    : $"Tìm thấy: {categories.Count} kết quả";

                if (categories.Count == 0)
                {
                    var emptyCard = new Border
                    {
                        Background = (Brush)Application.Current.Resources["GlassCardBrush"],
                        BorderBrush = (Brush)Application.Current.Resources["Glass3DBorderBrush"],
                        BorderThickness = new Thickness(1, 1, 1, 2),
                        CornerRadius = new CornerRadius(16),
                        Padding = new Thickness(32, 28, 32, 28),
                        HorizontalAlignment = HorizontalAlignment.Stretch
                    };

                    var emptyStack = new StackPanel
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Spacing = 8
                    };

                    emptyStack.Children.Add(new FontIcon
                    {
                        Glyph = "\uE721",
                        FontSize = 32,
                        Foreground = ProductCardFactory.BrushFromHex("#9CA3AF"),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });

                    emptyStack.Children.Add(new TextBlock
                    {
                        Text = string.IsNullOrWhiteSpace(query)
                            ? "Chưa có danh mục nào trong hệ thống."
                            : $"Không tìm thấy danh mục nào phù hợp với \"{query}\".",
                        FontSize = 14,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ProductCardFactory.BrushFromHex("#6B7280"),
                        HorizontalAlignment = HorizontalAlignment.Center
                    });

                    emptyCard.Child = emptyStack;
                    CategoriesListContainer.Children.Add(emptyCard);
                    return;
                }

                var glassBrush = (Brush)Application.Current.Resources["GlassCardBrush"];
                var borderBrush = (Brush)Application.Current.Resources["Glass3DBorderBrush"];

                foreach (var cat in categories)
                {
                    var card = new Border
                    {
                        Background = glassBrush,
                        BorderBrush = borderBrush,
                        BorderThickness = new Thickness(1.2, 1.2, 1.2, 2.5),
                        CornerRadius = new CornerRadius(16),
                        Padding = new Thickness(18, 14, 18, 14)
                    };
                    ProductCardFactory.AttachGlassElevation(card, 8f);

                    var grid = new Grid { ColumnSpacing = 16 };
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    // Icon danh mục
                    var iconBorder = new Border
                    {
                        Width = 44,
                        Height = 44,
                        CornerRadius = new CornerRadius(12),
                        Background = ProductCardFactory.BrushFromHex("#FFF0F5"),
                        Child = new FontIcon
                        {
                            Glyph = "\uE8B7", // Shopping bag / tag icon
                            FontSize = 18,
                            Foreground = ProductCardFactory.BrushFromHex("#D81B60")
                        }
                    };
                    Grid.SetColumn(iconBorder, 0);
                    grid.Children.Add(iconBorder);

                    // Thông tin danh mục
                    var info = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
                    var titlePanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                    titlePanel.Children.Add(new TextBlock
                    {
                        Text = cat.Name,
                        FontSize = 14.5,
                        FontWeight = FontWeights.ExtraBold,
                        Foreground = ProductCardFactory.BrushFromHex("#181826")
                    });

                    titlePanel.Children.Add(new TextBlock
                    {
                        Text = $"#CAT-{cat.CategoryId:D3}",
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = ProductCardFactory.BrushFromHex("#94A3B8"),
                        VerticalAlignment = VerticalAlignment.Center
                    });

                    info.Children.Add(titlePanel);

                    string descText = string.IsNullOrWhiteSpace(cat.Description)
                        ? "Không có mô tả chi tiết"
                        : cat.Description;

                    info.Children.Add(new TextBlock
                    {
                        Text = descText,
                        FontSize = 12,
                        Foreground = ProductCardFactory.BrushFromHex("#64748B"),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        MaxLines = 1
                    });
                    Grid.SetColumn(info, 1);
                    grid.Children.Add(info);

                    // Cột bên phải: Badge số lượng sản phẩm + Nút Sửa / Xóa
                    var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center };

                    // Badge trạng thái kinh doanh (Đang bán / Ngừng bán)
                    var statusBadge = new Border
                    {
                        Background = cat.IsActive ? ProductCardFactory.BrushFromHex("#DCFCE7") : ProductCardFactory.BrushFromHex("#F1F5F9"),
                        BorderBrush = cat.IsActive ? ProductCardFactory.BrushFromHex("#BBF7D0") : ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(9, 4, 9, 4),
                        Child = new TextBlock
                        {
                            Text = cat.IsActive ? "Đang bán" : "Ngừng bán",
                            FontSize = 11.5,
                            FontWeight = FontWeights.Bold,
                            Foreground = cat.IsActive ? ProductCardFactory.BrushFromHex("#15803D") : ProductCardFactory.BrushFromHex("#64748B")
                        }
                    };
                    right.Children.Add(statusBadge);

                    var badge = new Border
                    {
                        Background = cat.ProductCount > 0 ? ProductCardFactory.BrushFromHex("#F0F9FF") : ProductCardFactory.BrushFromHex("#F8FAFC"),
                        BorderBrush = cat.ProductCount > 0 ? ProductCardFactory.BrushFromHex("#BAE6FD") : ProductCardFactory.BrushFromHex("#E2E8F0"),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(10, 4, 10, 4),
                        Child = new TextBlock
                        {
                            Text = $"{cat.ProductCount} sản phẩm",
                            FontSize = 12,
                            FontWeight = FontWeights.Bold,
                            Foreground = cat.ProductCount > 0 ? ProductCardFactory.BrushFromHex("#0284C7") : ProductCardFactory.BrushFromHex("#64748B")
                        }
                    };
                    right.Children.Add(badge);

                    bool canManage = AuthService.Instance.CurrentRole == "Admin" || AuthService.Instance.CurrentRole == "Manager";
                    if (canManage)
                    {
                        // Nút Chỉnh sửa
                        var editBtn = new Button
                        {
                            Content = "Sửa",
                            Height = 32,
                            CornerRadius = new CornerRadius(8),
                            Background = ProductCardFactory.BrushFromHex("#F8FAFC"),
                            FontSize = 12
                        };
                        editBtn.Click += async (s, e) =>
                        {
                            await ShowEditCategoryDialogAsync(cat);
                        };
                        right.Children.Add(editBtn);

                        // Nút Xóa
                        var delBtn = new Button
                        {
                            Content = "Xóa",
                            Height = 32,
                            CornerRadius = new CornerRadius(8),
                            Background = ProductCardFactory.BrushFromHex("#FFF1F2"),
                            Foreground = ProductCardFactory.BrushFromHex("#E11D48"),
                            FontSize = 12
                        };
                        delBtn.Click += async (s, e) =>
                        {
                            await HandleDeleteCategoryAsync(cat);
                        };
                        right.Children.Add(delBtn);
                    }

                    Grid.SetColumn(right, 2);
                    grid.Children.Add(right);

                    card.Child = grid;
                    CategoriesListContainer.Children.Add(card);
                }
            }
            catch (Exception ex)
            {
                CategoryCountStatus.Text = "Lỗi nạp dữ liệu";
                CategoriesListContainer.Children.Clear();

                var errorCard = new Border
                {
                    Background = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(25, 239, 68, 68)),
                    BorderBrush = new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb(120, 239, 68, 68)),
                    BorderThickness = new Thickness(1.2),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(24, 20, 24, 20),
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };

                var errStack = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
                errStack.Children.Add(new TextBlock
                {
                    Text = "⚠️ Không thể tải danh mục",
                    FontSize = 14,
                    FontWeight = FontWeights.Bold,
                    Foreground = (Brush)Application.Current.Resources["PrimaryDarkBrush"],
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                errStack.Children.Add(new TextBlock
                {
                    Text = ex.Message,
                    FontSize = 12,
                    Foreground = (Brush)Application.Current.Resources["TextSecondaryBrush"],
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                var retryBtn = new Button
                {
                    Content = "Thử lại",
                    Style = (Style)Application.Current.Resources["PrimaryButtonStyle"],
                    Height = 32,
                    Margin = new Thickness(0, 6, 0, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                retryBtn.Click += (_, _) => LoadCategories(query);
                errStack.Children.Add(retryBtn);

                errorCard.Child = errStack;
                CategoriesListContainer.Children.Add(errorCard);
            }
            finally
            {
                CategoriesLoadingRing.Visibility = Visibility.Collapsed;
                CategoriesLoadingRing.IsActive = false;
            }
        }

        private void RefreshCategoriesBtn_Click(object sender, RoutedEventArgs e)
        {
            LoadCategories(CategorySearchBox.Text);
        }

        private async void AddCategoryQuickBtn_Click(object sender, RoutedEventArgs e)
        {
            await ShowAddCategoryDialogAsync();
        }

        private async Task ShowAddCategoryDialogAsync()
        {
            var xamlRoot = this.XamlRoot ?? DialogHelper.GetDefaultXamlRoot();
            if (xamlRoot == null) return;

            var stack = new StackPanel { Spacing = 12, Width = 360 };

            var txtName = new TextBox
            {
                Header = "Tên danh mục (*)",
                PlaceholderText = "Ví dụ: Áo thun nam, Đầm nữ..."
            };
            stack.Children.Add(txtName);

            var txtDesc = new TextBox
            {
                Header = "Mô tả",
                PlaceholderText = "Mô tả ngắn gọn về nhóm hàng hóa...",
                AcceptsReturn = true,
                Height = 80
            };
            stack.Children.Add(txtDesc);

            var lblError = new TextBlock
            {
                Foreground = ProductCardFactory.BrushFromHex("#DC2626"),
                FontSize = 12,
                Visibility = Visibility.Collapsed,
                TextWrapping = TextWrapping.Wrap
            };
            stack.Children.Add(lblError);

            var dialog = new ContentDialog
            {
                XamlRoot = xamlRoot,
                Title = "Thêm danh mục mới",
                Content = stack,
                PrimaryButtonText = "Lưu danh mục",
                CloseButtonText = "Hủy",
                DefaultButton = ContentDialogButton.Primary
            };

            dialog.PrimaryButtonClick += async (s, args) =>
            {
                var deferral = args.GetDeferral();
                try
                {
                    string name = txtName.Text.Trim();
                    string? desc = string.IsNullOrWhiteSpace(txtDesc.Text) ? null : txtDesc.Text.Trim();

                    var valName = ValidationHelper.CheckRequired(name, "Tên danh mục");
                    if (!valName.IsValid)
                    {
                        lblError.Text = valName.ErrorMessage;
                        lblError.Visibility = Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    var valLen = ValidationHelper.CheckLength(name, "Tên danh mục", 2, 100);
                    if (!valLen.IsValid)
                    {
                        lblError.Text = valLen.ErrorMessage;
                        lblError.Visibility = Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    await _categoryApi.CreateAsync(new CreateCategoryRequest
                    {
                        Name = name,
                        Description = desc
                    });
                }
                catch (ApiException apiEx)
                {
                    lblError.Text = apiEx.Message;
                    lblError.Visibility = Visibility.Visible;
                    args.Cancel = true;
                }
                catch (Exception ex)
                {
                    lblError.Text = "Lỗi lưu qua API: " + ex.Message;
                    lblError.Visibility = Visibility.Visible;
                    args.Cancel = true;
                }
                finally
                {
                    deferral.Complete();
                }
            };

            var res = await dialog.ShowAsync();
            if (res == ContentDialogResult.Primary)
            {
                await DialogHelper.ShowSuccessAsync("Đã thêm danh mục mới thành công!");
                LoadCategories(CategorySearchBox.Text);
            }
        }

        private async Task ShowEditCategoryDialogAsync(Category cat)
        {
            var xamlRoot = this.XamlRoot ?? DialogHelper.GetDefaultXamlRoot();
            if (xamlRoot == null) return;

            var stack = new StackPanel { Spacing = 12, Width = 360 };

            var txtName = new TextBox
            {
                Header = "Tên danh mục (*)",
                Text = cat.Name
            };
            stack.Children.Add(txtName);

            var txtDesc = new TextBox
            {
                Header = "Mô tả",
                Text = cat.Description,
                AcceptsReturn = true,
                Height = 80
            };
            stack.Children.Add(txtDesc);

            var swActive = new ToggleSwitch
            {
                Header = "Trạng thái kinh doanh",
                IsOn = cat.IsActive,
                OnContent = "Đang kinh doanh",
                OffContent = "Ngừng kinh doanh"
            };
            stack.Children.Add(swActive);

            var lblError = new TextBlock
            {
                Foreground = ProductCardFactory.BrushFromHex("#DC2626"),
                FontSize = 12,
                Visibility = Visibility.Collapsed,
                TextWrapping = TextWrapping.Wrap
            };
            stack.Children.Add(lblError);

            var dialog = new ContentDialog
            {
                XamlRoot = xamlRoot,
                Title = $"Chỉnh sửa danh mục #{cat.CategoryId:D3}",
                Content = stack,
                PrimaryButtonText = "Cập nhật",
                CloseButtonText = "Hủy",
                DefaultButton = ContentDialogButton.Primary
            };

            dialog.PrimaryButtonClick += async (s, args) =>
            {
                var deferral = args.GetDeferral();
                try
                {
                    string name = txtName.Text.Trim();
                    string? desc = string.IsNullOrWhiteSpace(txtDesc.Text) ? null : txtDesc.Text.Trim();
                    bool isActive = swActive.IsOn;

                    var valName = ValidationHelper.CheckRequired(name, "Tên danh mục");
                    if (!valName.IsValid)
                    {
                        lblError.Text = valName.ErrorMessage;
                        lblError.Visibility = Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    var valLen = ValidationHelper.CheckLength(name, "Tên danh mục", 2, 100);
                    if (!valLen.IsValid)
                    {
                        lblError.Text = valLen.ErrorMessage;
                        lblError.Visibility = Visibility.Visible;
                        args.Cancel = true;
                        return;
                    }

                    await _categoryApi.UpdateAsync(cat.CategoryId, new UpdateCategoryRequest
                    {
                        Name = name,
                        Description = desc,
                        IsActive = isActive
                    });
                }
                catch (ApiException apiEx)
                {
                    lblError.Text = apiEx.Message;
                    lblError.Visibility = Visibility.Visible;
                    args.Cancel = true;
                }
                catch (Exception ex)
                {
                    lblError.Text = "Lỗi cập nhật qua API: " + ex.Message;
                    lblError.Visibility = Visibility.Visible;
                    args.Cancel = true;
                }
                finally
                {
                    deferral.Complete();
                }
            };

            var res = await dialog.ShowAsync();
            if (res == ContentDialogResult.Primary)
            {
                await DialogHelper.ShowSuccessAsync($"Đã cập nhật danh mục \"{cat.Name}\" thành công!");
                LoadCategories(CategorySearchBox.Text);
            }
        }

        private async Task HandleDeleteCategoryAsync(Category cat)
        {
            // Kiểm tra quy tắc nghiệp vụ D3: Chặn xóa khi có sản phẩm liên kết
            if (cat.ProductCount > 0)
            {
                await DialogHelper.ShowErrorAsync(
                    $"Không thể xóa danh mục \"{cat.Name}\" vì hiện đang có {cat.ProductCount} sản phẩm liên kết!\n\n" +
                    "Theo quy tắc nghiệp vụ (Mã D3): Bạn cần xóa hoặc chuyển các sản phẩm thuộc danh mục này sang danh mục khác trước.",
                    "Chặn thao tác xóa");
                return;
            }

            bool confirmed = await DialogHelper.ShowConfirmAsync(
                $"Bạn có chắc chắn muốn xóa danh mục \"{cat.Name}\" không?\nThao tác này sẽ xóa vĩnh viễn danh mục khỏi cơ sở dữ liệu.",
                "Xác nhận xóa danh mục",
                "Xóa vĩnh viễn",
                "Hủy bỏ");

            if (confirmed)
            {
                try
                {
                    await _categoryApi.DeleteAsync(cat.CategoryId);
                    await DialogHelper.ShowSuccessAsync($"Đã xóa danh mục \"{cat.Name}\" thành công!");
                    LoadCategories(CategorySearchBox.Text);
                }
                catch (ApiException apiEx)
                {
                    await DialogHelper.ShowErrorAsync("Không thể xóa danh mục: " + apiEx.Message);
                }
                catch (Exception ex)
                {
                    await DialogHelper.ShowErrorAsync("Không thể xóa danh mục: " + ex.Message);
                }
            }
        }
    }
}
