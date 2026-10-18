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
    /// <summary>Quản lý size, màu và SKU của một sản phẩm.</summary>
    public sealed partial class ProductVariantEditor : UserControl
    {
        private readonly Product _product;
        private readonly ProductService _service = new();
        private readonly ObservableCollection<ProductVariant> _variants = new();
        private int _editingVariantId;
        private int _pendingDeleteVariantId;
        private bool _loaded;

        public ProductVariantEditor(Product product)
        {
            _product = product ?? throw new ArgumentNullException(nameof(product));
            InitializeComponent();
            ProductSummaryText.Text = $"{product.Name} · mã sản phẩm {product.ProductId}";
            VariantsList.ItemsSource = _variants;
            Loaded += ProductVariantEditor_Loaded;
        }

        private async void ProductVariantEditor_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;
            await ReloadVariantsAsync();
        }

        private async Task ReloadVariantsAsync()
        {
            try
            {
                var variants = await Task.Run(() => _service.GetVariants(_product.ProductId));
                _variants.Clear();
                foreach (ProductVariant variant in variants)
                    _variants.Add(variant);
                VariantCountText.Text = $"({_variants.Count})";
                if (_variants.Count == 0)
                    SetStatus("Sản phẩm chưa có biến thể nào.");
                else
                    ClearStatus();
            }
            catch (PostgresException ex)
            {
                SetStatus(Database.ToUserMessage(ex));
            }
            catch (NpgsqlException ex)
            {
                SetStatus(Database.ToUserMessage(ex));
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được biến thể: {ex.Message}");
            }
        }

        private async void SaveVariant_Click(object sender, RoutedEventArgs e)
        {
            SaveVariantButton.IsEnabled = false;
            try
            {
                ProductVariant? current = _editingVariantId == 0
                    ? null
                    : _variants.FirstOrDefault(v => v.VariantId == _editingVariantId);
                var variant = new ProductVariant
                {
                    VariantId = _editingVariantId,
                    ProductId = _product.ProductId,
                    Sku = SkuBox.Text,
                    Size = SizeBox.Text,
                    Color = ColorBox.Text,
                    // Không cho form thông tin biến thể ghi đè tồn do nhập kho/đơn hàng.
                    StockQuantity = current?.StockQuantity ?? 0
                };

                var errors = await Task.Run(() => _service.SaveVariant(variant));
                if (errors.Count > 0)
                {
                    SetStatus(string.Join(Environment.NewLine, errors));
                    return;
                }

                await ReloadVariantsAsync();
                ResetForm();
                SetStatus(current == null
                    ? "Đã thêm biến thể. Tồn kho ban đầu là 0."
                    : "Đã cập nhật thông tin biến thể; tồn kho được giữ nguyên.");
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                SetStatus(ex.ConstraintName?.Contains("sku", StringComparison.OrdinalIgnoreCase) == true
                    ? "SKU này đã được dùng cho một biến thể khác."
                    : "Sản phẩm đã có biến thể với size và màu này.");
            }
            catch (PostgresException ex)
            {
                SetStatus(Database.ToUserMessage(ex));
            }
            catch (NpgsqlException ex)
            {
                SetStatus(Database.ToUserMessage(ex));
            }
            catch (Exception ex)
            {
                SetStatus(ex.Message);
            }
            finally
            {
                SaveVariantButton.IsEnabled = true;
            }
        }

        private void EditVariant_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not int variantId)
                return;

            ProductVariant? variant = _variants.FirstOrDefault(v => v.VariantId == variantId);
            if (variant == null) return;

            _editingVariantId = variant.VariantId;
            SkuBox.Text = variant.Sku;
            SizeBox.Text = variant.Size;
            ColorBox.Text = variant.Color;
            SaveVariantButton.Content = "Cập nhật biến thể";
            ClearStatus();
        }

        private void ResetForm_Click(object sender, RoutedEventArgs e) => ResetForm();

        private void ResetForm()
        {
            _editingVariantId = 0;
            SkuBox.Text = string.Empty;
            SizeBox.Text = string.Empty;
            ColorBox.Text = string.Empty;
            SaveVariantButton.Content = "Thêm biến thể";
            ClearStatus();
        }

        private void RequestDelete_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is not int variantId)
                return;

            ProductVariant? variant = _variants.FirstOrDefault(v => v.VariantId == variantId);
            if (variant == null) return;

            _pendingDeleteVariantId = variantId;
            DeleteConfirmationText.Text =
                $"Xóa biến thể {variant.Size} / {variant.Color} (SKU {variant.Sku})? Biến thể đã có lịch sử đơn hàng hoặc kho sẽ không thể xóa.";
            DeleteConfirmationPanel.Visibility = Visibility.Visible;
            ClearStatus();
        }

        private async void ConfirmDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_pendingDeleteVariantId <= 0) return;

            int variantId = _pendingDeleteVariantId;
            try
            {
                VariantDeleteResult result = await Task.Run(() =>
                    _service.DeleteVariant(_product.ProductId, variantId));
                if (result == VariantDeleteResult.NotFound)
                {
                    await ReloadVariantsAsync();
                    SetStatus("Biến thể không còn tồn tại; danh sách đã được làm mới.");
                    return;
                }

                await ReloadVariantsAsync();
                if (result == VariantDeleteResult.InUse)
                {
                    SetStatus("Không thể xóa biến thể vì biến thể này đã được dùng trong đơn hàng hoặc lịch sử kho. Dữ liệu giao dịch được giữ lại.");
                    return;
                }

                if (_editingVariantId == variantId)
                    ResetForm();
                SetStatus("Đã xóa biến thể.");
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            {
                SetStatus("Không thể xóa biến thể vì đã được tham chiếu trong đơn hàng hoặc lịch sử kho.");
            }
            catch (PostgresException ex)
            {
                SetStatus(Database.ToUserMessage(ex));
            }
            catch (NpgsqlException ex)
            {
                SetStatus(Database.ToUserMessage(ex));
            }
            catch (Exception ex)
            {
                SetStatus($"Không xóa được biến thể: {ex.Message}");
            }
            finally
            {
                _pendingDeleteVariantId = 0;
                DeleteConfirmationPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void CancelDelete_Click(object sender, RoutedEventArgs e)
        {
            _pendingDeleteVariantId = 0;
            DeleteConfirmationPanel.Visibility = Visibility.Collapsed;
        }

        private void SetStatus(string message)
        {
            StatusText.Text = message;
            StatusText.Visibility = Visibility.Visible;
        }

        private void ClearStatus()
        {
            StatusText.Text = string.Empty;
            StatusText.Visibility = Visibility.Collapsed;
        }
    }
}
