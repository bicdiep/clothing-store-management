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
using Npgsql;

namespace catstume.Products
{
    /// <summary>Quản lý size, màu và SKU của một sản phẩm.</summary>
    public sealed partial class ProductVariantEditor : UserControl
    {
        /// <summary>Sản phẩm cha mà trình chỉnh sửa đang quản lý.</summary>
        private readonly Product _product;
        /// <summary>Service thao tác dữ liệu biến thể.</summary>
        private readonly ProductService _service = new();
        /// <summary>Các biến thể của sản phẩm đang hiển thị.</summary>
        private readonly ObservableCollection<ProductVariant> _variants = new();
        /// <summary>Mã biến thể đang sửa; bằng 0 nếu form ở chế độ thêm mới.</summary>
        private int _editingVariantId;
        /// <summary>Mã biến thể đang chờ người dùng xác nhận xóa.</summary>
        private int _pendingDeleteVariantId;
        /// <summary>Đánh dấu danh sách đã được tải lần đầu.</summary>
        private bool _loaded;

        /// <summary>Chỉ Admin và Manager được thêm, sửa, xóa biến thể sản phẩm.</summary>
        private static bool CanManageVariants =>
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Admin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Manager, StringComparison.OrdinalIgnoreCase);

        /// <summary>Khởi tạo trình chỉnh sửa biến thể gắn với sản phẩm được chọn.</summary>
        /// <param name="product">Sản phẩm mà các biến thể sẽ được quản lý.</param>
        public ProductVariantEditor(Product product)
        {
            _product = product ?? throw new ArgumentNullException(nameof(product));
            InitializeComponent();
            ProductSummaryText.Text = $"{product.Name} · mã sản phẩm {product.ProductId}";
            VariantFormBorder.Visibility = CanManageVariants ? Visibility.Visible : Visibility.Collapsed;
            VariantsList.ItemsSource = _variants;
            Loaded += ProductVariantEditor_Loaded;
        }

        /// <summary>Tải biến thể một lần khi trình chỉnh sửa được hiển thị.</summary>
        private async void ProductVariantEditor_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;
            await ReloadVariantsAsync();
        }

        /// <summary>Đọc lại biến thể của sản phẩm và cập nhật danh sách cùng số lượng trên giao diện.</summary>
        private async Task ReloadVariantsAsync()
        {
            try
            {
                var variants = await Task.Run(() => _service.GetVariants(_product.ProductId));
                Visibility manageVisibility = CanManageVariants ? Visibility.Visible : Visibility.Collapsed;
                _variants.Clear();
                foreach (ProductVariant variant in variants)
                {
                    variant.ManageActionsVisibility = manageVisibility;
                    _variants.Add(variant);
                }
                VariantCountText.Text = $"({_variants.Count})";
                if (_variants.Count == 0)
                    SetStatus("Sản phẩm chưa có biến thể nào.", InfoBarSeverity.Informational);
                else
                    ClearStatus();
            }
            catch (ApiException ex)
            {
                SetStatus(ex.IsNetworkError ? "Không thể kết nối đến máy chủ API." : (!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message));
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

        /// <summary>Tạo hoặc cập nhật SKU, size và màu; không cho form này sửa tồn kho.</summary>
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
                    await DialogHelper.ShowErrorAsync(string.Join(Environment.NewLine, errors), "Kiểm tra lại thông tin", XamlRoot);
                    return;
                }

                await ReloadVariantsAsync();
                ResetForm();
                SetStatus(current == null
                    ? "Đã thêm biến thể. Tồn kho ban đầu là 0."
                    : "Đã cập nhật thông tin biến thể; tồn kho được giữ nguyên.", InfoBarSeverity.Success);
            }
            catch (ApiException ex)
            {
                await DialogHelper.ShowErrorAsync(!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message, "Lỗi từ máy chủ", XamlRoot);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                string message = ex.ConstraintName?.Contains("sku", StringComparison.OrdinalIgnoreCase) == true
                    ? "SKU này đã được dùng cho một biến thể khác."
                    : "Sản phẩm đã có biến thể với size và màu này.";
                await DialogHelper.ShowErrorAsync(message, "Kiểm tra lại thông tin", XamlRoot);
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

        /// <summary>Chép thông tin biến thể được chọn vào form để chỉnh sửa.</summary>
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

        /// <summary>Xóa dữ liệu form khi người dùng yêu cầu tạo biến thể mới.</summary>
        private void ResetForm_Click(object sender, RoutedEventArgs e) => ResetForm();

        /// <summary>Đưa form về chế độ thêm mới và xóa các giá trị đang nhập.</summary>
        private void ResetForm()
        {
            _editingVariantId = 0;
            SkuBox.Text = string.Empty;
            SizeBox.Text = string.Empty;
            ColorBox.Text = string.Empty;
            SaveVariantButton.Content = "Thêm biến thể";
            ClearStatus();
        }

        /// <summary>Mở bước xác nhận xóa và thông báo trước nếu biến thể có lịch sử giao dịch.</summary>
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

        /// <summary>Thực hiện xóa sau xác nhận, xử lý trạng thái tham chiếu và làm mới danh sách.</summary>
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
                    SetStatus("Biến thể không còn tồn tại; danh sách đã được làm mới.", InfoBarSeverity.Warning);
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
                SetStatus("Đã xóa biến thể.", InfoBarSeverity.Success);
            }
            catch (ApiException ex)
            {
                SetStatus(!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message);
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

        /// <summary>Đóng xác nhận xóa mà không thay đổi dữ liệu.</summary>
        private void CancelDelete_Click(object sender, RoutedEventArgs e)
        {
            _pendingDeleteVariantId = 0;
            DeleteConfirmationPanel.Visibility = Visibility.Collapsed;
        }

        /// <summary>Hiển thị thông báo kết quả hoặc lỗi trên InfoBar của trình chỉnh sửa.</summary>
        /// <param name="message">Nội dung người dùng cần biết.</param>
        /// <param name="severity">Mức độ thông báo, mặc định là lỗi.</param>
        private void SetStatus(string message, InfoBarSeverity severity = InfoBarSeverity.Error)
        {
            StatusBar.Severity = severity;
            StatusBar.Title = severity switch
            {
                InfoBarSeverity.Success => "Thành công",
                InfoBarSeverity.Warning => "Cần kiểm tra",
                InfoBarSeverity.Informational => "Thông tin",
                _ => "Thao tác chưa hoàn tất"
            };
            StatusBar.Message = message;
            StatusBar.IsOpen = true;
        }

        /// <summary>Ẩn InfoBar đang hiển thị.</summary>
        private void ClearStatus() => StatusBar.IsOpen = false;

    }
}
