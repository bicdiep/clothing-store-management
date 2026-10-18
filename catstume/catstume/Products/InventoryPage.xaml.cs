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
    /// <summary>Nhập hàng, kiểm kê tồn và xem lịch sử biến động theo biến thể.</summary>
    public sealed partial class InventoryPage : Page
    {
        private readonly ProductService _service = new();
        private readonly ObservableCollection<InventoryItem> _inventory = new();
        private readonly ObservableCollection<StockMovement> _movements = new();
        private InventoryItem? _selectedVariant;
        private bool _isReceiving;
        private bool _loaded;

        public InventoryPage()
        {
            InitializeComponent();
            InventoryList.ItemsSource = _inventory;
            MovementsList.ItemsSource = _movements;
            Loaded += InventoryPage_Loaded;
        }

        private async void InventoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;
            await ReloadDataAsync();
        }

        private async Task ReloadDataAsync()
        {
            try
            {
                string keyword = SearchBox.Text;
                int? selectedId = _selectedVariant?.VariantId;
                var items = await Task.Run(() => _service.GetInventoryItems(keyword));
                _inventory.Clear();
                foreach (InventoryItem item in items)
                    _inventory.Add(item);
                InventoryCountText.Text = $"({_inventory.Count})";

                if (selectedId.HasValue)
                    _selectedVariant = _inventory.FirstOrDefault(i => i.VariantId == selectedId.Value);
                if (_selectedVariant == null)
                    ClearOperationForm();
                else
                    UpdateSelectedVariantText();

                await ReloadMovementsAsync(_selectedVariant?.VariantId);
                if (_inventory.Count == 0)
                    SetStatus("Không tìm thấy biến thể phù hợp.");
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
                SetStatus($"Không tải được dữ liệu tồn kho: {ex.Message}");
            }
        }

        private async Task ReloadMovementsAsync(int? variantId)
        {
            var movements = await Task.Run(() => _service.GetStockMovements(variantId));
            _movements.Clear();
            foreach (StockMovement movement in movements)
                _movements.Add(movement);
            MovementCountText.Text = $"({_movements.Count} gần nhất)";
        }

        private async void SearchInventory_Click(object sender, RoutedEventArgs e) =>
            await ReloadDataAsync();

        private async void Reload_Click(object sender, RoutedEventArgs e) =>
            await ReloadDataAsync();

        private void ReceiveStock_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is int variantId)
                SelectVariant(variantId, receiving: true);
        }

        private void AdjustStock_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is int variantId)
                SelectVariant(variantId, receiving: false);
        }

        private void SelectVariant(int variantId, bool receiving)
        {
            _selectedVariant = _inventory.FirstOrDefault(item => item.VariantId == variantId);
            if (_selectedVariant == null) return;
            _isReceiving = receiving;
            QuantityBox.Header = receiving ? "Số lượng cần nhập *" : "Tồn thực tế sau kiểm kê *";
            QuantityBox.Value = double.NaN;
            NoteBox.Text = string.Empty;
            SaveStockButton.Content = receiving ? "Xác nhận nhập" : "Xác nhận điều chỉnh";
            SaveStockButton.IsEnabled = true;
            UpdateSelectedVariantText();
            ClearStatus();
        }

        private void UpdateSelectedVariantText()
        {
            if (_selectedVariant == null) return;
            string action = _isReceiving ? "Nhập thêm" : "Đặt lại theo tồn kiểm kê";
            SelectedVariantText.Text =
                $"{action}: {_selectedVariant.ProductName} · {_selectedVariant.Size} / {_selectedVariant.Color} · SKU {_selectedVariant.Sku}. Tồn hiện tại: {_selectedVariant.StockQuantity}.";
        }

        private async void SaveStock_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedVariant == null) return;
            double value = QuantityBox.Value;
            if (!double.IsFinite(value) || value < 0 || value > int.MaxValue || Math.Truncate(value) != value)
            {
                SetStatus("Số lượng phải là số nguyên không âm.");
                return;
            }
            if (_isReceiving && value == 0)
            {
                SetStatus("Số lượng nhập phải lớn hơn 0.");
                return;
            }

            SaveStockButton.IsEnabled = false;
            try
            {
                int variantId = _selectedVariant.VariantId;
                int quantity = (int)value;
                string? note = string.IsNullOrWhiteSpace(NoteBox.Text) ? null : NoteBox.Text.Trim();
                int newStock = await Task.Run(() => _isReceiving
                    ? _service.ReceiveStock(variantId, quantity, note)
                    : _service.AdjustStock(variantId, quantity, note));

                await ReloadDataAsync();
                QuantityBox.Value = double.NaN;
                NoteBox.Text = string.Empty;
                SetStatus($"Đã cập nhật tồn kho thành {newStock}; lịch sử kho đã được ghi.");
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
                SetStatus($"Không cập nhật được tồn kho: {ex.Message}");
            }
            finally
            {
                SaveStockButton.IsEnabled = _selectedVariant != null;
            }
        }

        private async void ClearSelection_Click(object sender, RoutedEventArgs e)
        {
            ClearOperationForm();
            try
            {
                await ReloadMovementsAsync(null);
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được lịch sử kho: {ex.Message}");
            }
        }

        private void ClearOperationForm()
        {
            _selectedVariant = null;
            _isReceiving = false;
            SelectedVariantText.Text = "Chọn Nhập hàng hoặc Điều chỉnh ở một biến thể.";
            QuantityBox.Value = double.NaN;
            QuantityBox.Header = "Số lượng nhập / tồn thực tế";
            NoteBox.Text = string.Empty;
            SaveStockButton.Content = "Lưu thay đổi";
            SaveStockButton.IsEnabled = false;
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
