using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using catstume.Core;
using catstume.Core.Enums;
using catstume.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Npgsql;

namespace catstume.Products
{
    /// <summary>Nhập hàng, kiểm kê tồn và xem lịch sử biến động theo biến thể.</summary>
    public sealed partial class InventoryPage : Page
    {
        /// <summary>Service thực hiện truy vấn và cập nhật dữ liệu sản phẩm, biến thể và kho.</summary>
        private readonly ProductService _service = new();
        /// <summary>Các biến thể đang hiển thị trong danh sách kho chính.</summary>
        private readonly ObservableCollection<InventoryItem> _inventory = new();
        /// <summary>Các biến thể thỏa ngưỡng tồn thấp đang hiển thị.</summary>
        private readonly ObservableCollection<InventoryItem> _lowStockItems = new();
        /// <summary>Các dòng lịch sử biến động kho hiện đang hiển thị.</summary>
        private readonly ObservableCollection<StockMovement> _movements = new();
        /// <summary>Biến thể hiện được chọn trong form thao tác, nếu có.</summary>
        private InventoryItem? _selectedVariant;
        /// <summary>Cho biết form đang nhập thêm hàng hay đang điều chỉnh theo kiểm kê.</summary>
        private bool _isReceiving;
        /// <summary>Ngăn tải dữ liệu lặp lại khi trang được hiển thị nhiều lần.</summary>
        private bool _loaded;

        /// <summary>Admin, Manager và Warehouse được nhập kho, điều chỉnh tồn và xem cảnh báo tồn thấp.</summary>
        private static bool CanManageInventory =>
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Admin, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Manager, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(AuthService.Instance.CurrentRole, RoleNames.Warehouse, StringComparison.OrdinalIgnoreCase);

        /// <summary>Khởi tạo trang kho và liên kết các collection với danh sách giao diện.</summary>
        public InventoryPage()
        {
            InitializeComponent();
            ApplyRolePermissions();
            InventoryList.ItemsSource = _inventory;
            LowStockList.ItemsSource = _lowStockItems;
            MovementsList.ItemsSource = _movements;
            Loaded += InventoryPage_Loaded;
        }

        /// <summary>Ẩn form thao tác kho và cảnh báo tồn thấp đối với vai trò chỉ xem (Sales).</summary>
        private void ApplyRolePermissions()
        {
            Visibility manageVisibility = CanManageInventory ? Visibility.Visible : Visibility.Collapsed;
            StockOperationBorder.Visibility = manageVisibility;
            LowStockSectionBorder.Visibility = manageVisibility;
        }

        /// <summary>Tải dữ liệu kho lần đầu khi trang được đưa lên giao diện.</summary>
        private async void InventoryPage_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyRolePermissions();
            if (_loaded) return;
            _loaded = true;
            await ReloadDataAsync();
        }

        /// <summary>Tải lại danh sách tồn theo từ khóa, giữ lựa chọn nếu biến thể vẫn còn và làm mới lịch sử.</summary>
        private async Task ReloadDataAsync()
        {
            try
            {
                string keyword = SearchBox.Text;
                int? selectedId = _selectedVariant?.VariantId;
                var items = await Task.Run(() => _service.GetInventoryItems(keyword));
                Visibility manageVisibility = CanManageInventory ? Visibility.Visible : Visibility.Collapsed;
                _inventory.Clear();
                foreach (InventoryItem item in items)
                {
                    item.ManageActionsVisibility = manageVisibility;
                    _inventory.Add(item);
                }
                InventoryCountText.Text = $"({_inventory.Count})";

                if (selectedId.HasValue)
                    _selectedVariant = _inventory.FirstOrDefault(i => i.VariantId == selectedId.Value);
                if (_selectedVariant == null)
                    ClearOperationForm();
                else
                    UpdateSelectedVariantText();

                await ReloadMovementsAsync(_selectedVariant?.VariantId);
                if (_inventory.Count == 0)
                    SetStatus("Không tìm thấy biến thể phù hợp.", InfoBarSeverity.Warning);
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
                SetStatus($"Không tải được dữ liệu tồn kho: {ex.Message}");
            }
        }

        /// <summary>Tải các bản ghi lịch sử gần nhất cho một biến thể hoặc toàn kho.</summary>
        /// <param name="variantId">Mã biến thể cần lọc; null tải lịch sử của mọi biến thể.</param>
        private async Task ReloadMovementsAsync(int? variantId)
        {
            var movements = await Task.Run(() => _service.GetStockMovements(variantId));
            _movements.Clear();
            foreach (StockMovement movement in movements)
                _movements.Add(movement);
            MovementCountText.Text = $"({_movements.Count} gần nhất)";
        }

        /// <summary>Áp dụng từ khóa trên ô tìm kiếm vào danh sách tồn.</summary>
        private async void SearchInventory_Click(object sender, RoutedEventArgs e) =>
            await ReloadDataAsync();

        /// <summary>Tải mới dữ liệu tồn kho và lịch sử đang hiển thị.</summary>
        private async void Reload_Click(object sender, RoutedEventArgs e) =>
            await ReloadDataAsync();

        /// <summary>Chọn biến thể đang được yêu cầu nhập hàng và tải lịch sử của biến thể đó.</summary>
        private async void ReceiveStock_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is int variantId)
                await SelectVariantAsync(variantId, receiving: true);
        }

        /// <summary>Chọn biến thể đang được yêu cầu kiểm kê và tải lịch sử của biến thể đó.</summary>
        private async void AdjustStock_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.Tag is int variantId)
                await SelectVariantAsync(variantId, receiving: false);
        }

        /// <summary>Đặt biến thể và loại thao tác vào form, đồng thời tải lịch sử ngay khi được chọn.</summary>
        /// <param name="variantId">Mã biến thể cần thao tác.</param>
        /// <param name="receiving">True để nhập thêm; false để đặt tồn theo kết quả kiểm kê.</param>
        private async Task SelectVariantAsync(int variantId, bool receiving)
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
            try
            {
                await ReloadMovementsAsync(variantId);
            }
            catch (Exception ex)
            {
                SetStatus($"Đã chọn biến thể nhưng không tải được lịch sử kho: {ex.Message}");
            }
        }

        /// <summary>Kiểm tra ngưỡng do người dùng nhập rồi tải danh sách biến thể tồn thấp.</summary>
        private async void LoadLowStock_Click(object sender, RoutedEventArgs e)
        {
            double threshold = LowStockThresholdBox.Value;
            if (!double.IsFinite(threshold) || threshold < 0 || threshold > int.MaxValue || Math.Truncate(threshold) != threshold)
            {
                SetStatus("Ngưỡng tồn phải là số nguyên không âm.", InfoBarSeverity.Warning);
                return;
            }

            try
            {
                var items = await Task.Run(() => _service.GetLowStockItems((int)threshold));
                _lowStockItems.Clear();
                foreach (InventoryItem item in items)
                    _lowStockItems.Add(item);
                LowStockCountText.Text = $"({items.Count})";
                LowStockInfoBar.IsOpen = items.Count == 0;
                ClearStatus();
            }
            catch (ApiException ex)
            {
                SetStatus(ex.IsNetworkError ? "Không thể kết nối đến máy chủ API." : (!string.IsNullOrWhiteSpace(ex.Detail) ? ex.Detail : ex.Message));
            }
            catch (Exception ex)
            {
                SetStatus($"Không tải được cảnh báo tồn thấp: {ex.Message}");
            }
        }

        /// <summary>Cập nhật phần mô tả tên, SKU, tồn hiện tại và loại thao tác đã chọn.</summary>
        private void UpdateSelectedVariantText()
        {
            if (_selectedVariant == null) return;
            string action = _isReceiving ? "Nhập thêm" : "Đặt lại theo tồn kiểm kê";
            SelectedVariantText.Text =
                $"{action}: {_selectedVariant.ProductName} · {_selectedVariant.Size} / {_selectedVariant.Color} · SKU {_selectedVariant.Sku}. Tồn hiện tại: {_selectedVariant.StockQuantity}.";
        }

        /// <summary>Kiểm tra số lượng, thực hiện nhập/kiểm kê và tải lại tồn cùng lịch sử sau khi lưu.</summary>
        private async void SaveStock_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedVariant == null) return;
            double value = QuantityBox.Value;
            if (!double.IsFinite(value) || value < 0 || value > int.MaxValue || Math.Truncate(value) != value)
            {
                SetStatus(_isReceiving
                    ? "Số lượng nhập phải là số nguyên dương."
                    : "Tồn kho thực tế phải là số nguyên không âm.");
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
                SetStatus($"Đã cập nhật tồn kho thành {newStock}; lịch sử kho đã được ghi.", InfoBarSeverity.Success);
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
                SetStatus($"Không cập nhật được tồn kho: {ex.Message}");
            }
            finally
            {
                SaveStockButton.IsEnabled = _selectedVariant != null;
            }
        }

        /// <summary>Bỏ chọn biến thể, đặt lại form và hiển thị lịch sử chung của kho.</summary>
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

        /// <summary>Xóa lựa chọn và đưa các điều khiển thao tác tồn về trạng thái ban đầu.</summary>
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

        /// <summary>Hiển thị thông báo thao tác với mức độ tương ứng trên InfoBar.</summary>
        /// <param name="message">Nội dung giải thích kết quả hoặc nguyên nhân lỗi.</param>
        /// <param name="severity">Mức độ thông báo; mặc định là lỗi.</param>
        private void SetStatus(string message, InfoBarSeverity severity = InfoBarSeverity.Error)
        {
            StatusBar.Severity = severity;
            StatusBar.Title = severity switch
            {
                InfoBarSeverity.Success => "Thành công",
                InfoBarSeverity.Warning => "Cần kiểm tra",
                _ => "Thao tác chưa hoàn tất"
            };
            StatusBar.Message = message;
            StatusBar.IsOpen = true;
        }

        /// <summary>Ẩn thông báo trạng thái hiện tại.</summary>
        private void ClearStatus() => StatusBar.IsOpen = false;
    }
}
