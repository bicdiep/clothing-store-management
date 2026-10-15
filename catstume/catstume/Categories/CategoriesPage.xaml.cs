using System;
using System.Linq;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using catstume.Core;
using catstume.Shared;
using catstume.UI;

namespace catstume.Categories
{
    public sealed partial class CategoriesPage : Page
    {
        public CategoriesPage()
        {
            InitializeComponent();
            Loaded += CategoriesPage_Loaded;
        }

        private void CategoriesPage_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCategories(string.Empty);
        }

        private void CategorySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadCategories(CategorySearchBox.Text);
        }

        private void LoadCategories(string query)
        {
            CategoriesListContainer.Children.Clear();
            var categories = StoreCatalogService.Categories
                .Where(c => c.Id != 0) // Loại bỏ tab "Tất cả"
                .ToList();

            if (!string.IsNullOrWhiteSpace(query))
            {
                categories = categories
                    .Where(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                c.Subtitle.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            CategoryCountStatus.Text = $"Tổng cộng: {categories.Count} danh mục";

            var glassBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["GlassCardBrush"];
            var borderBrush = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["Glass3DBorderBrush"];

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

                var iconBorder = new Border
                {
                    Width = 44,
                    Height = 44,
                    CornerRadius = new CornerRadius(12),
                    Background = ProductCardFactory.BrushFromHex("#FFF0F5"),
                    Child = new FontIcon
                    {
                        Glyph = cat.Glyph,
                        FontSize = 18,
                        Foreground = ProductCardFactory.BrushFromHex("#D81B60")
                    }
                };
                Grid.SetColumn(iconBorder, 0);
                grid.Children.Add(iconBorder);

                var info = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock
                {
                    Text = cat.Name,
                    FontSize = 14.5,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = ProductCardFactory.BrushFromHex("#181826")
                });
                info.Children.Add(new TextBlock
                {
                    Text = $"{cat.Subtitle} • Mã code: {cat.Code}",
                    FontSize = 12,
                    Foreground = ProductCardFactory.BrushFromHex("#7C82A1")
                });
                Grid.SetColumn(info, 1);
                grid.Children.Add(info);

                var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center };
                var badge = new Border
                {
                    Background = ProductCardFactory.BrushFromHex("#F0F9FF"),
                    BorderBrush = ProductCardFactory.BrushFromHex("#BAE6FD"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 4, 10, 4),
                    Child = new TextBlock
                    {
                        Text = $"{cat.ProductCount} sản phẩm",
                        FontSize = 12,
                        FontWeight = FontWeights.Bold,
                        Foreground = ProductCardFactory.BrushFromHex("#0284C7")
                    }
                };
                right.Children.Add(badge);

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
                    await DialogHelper.ShowInfoAsync($"Chức năng cập nhật danh mục '{cat.Name}' (thuộc tiến độ ngày 16/10).");
                };
                right.Children.Add(editBtn);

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
                    if (cat.ProductCount > 0)
                    {
                        await DialogHelper.ShowErrorAsync($"Không thể xóa danh mục '{cat.Name}' vì đang có {cat.ProductCount} sản phẩm liên kết! (Theo quy định D3)");
                    }
                    else
                    {
                        bool confirm = await DialogHelper.ShowConfirmAsync($"Bạn có chắc chắn muốn xóa danh mục '{cat.Name}'?", "Xác nhận xóa danh mục");
                        if (confirm)
                        {
                            await DialogHelper.ShowSuccessAsync($"Đã xóa danh mục '{cat.Name}'.");
                        }
                    }
                };
                right.Children.Add(delBtn);

                Grid.SetColumn(right, 2);
                grid.Children.Add(right);

                card.Child = grid;
                CategoriesListContainer.Children.Add(card);
            }
        }

        private async void AddCategoryQuickBtn_Click(object sender, RoutedEventArgs e)
        {
            await DialogHelper.ShowInfoAsync("Form thêm danh mục mới với kiểm tra tên duy nhất và mô tả (thuộc tiến độ ngày 16/10).");
        }
    }
}
