using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using catstume.Orders.Models;
using catstume.Orders.Services;
using catstume.Orders.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace catstume.Orders.UI
{
    /// <summary>
    /// Màn hình tạo đơn (T4). Là một Page để Diệp đặt vào Frame/NavigationView của cửa sổ chính.
    /// Trang chỉ biết interface (qua OrderServices), không biết là mock hay thật.
    /// </summary>
    public sealed partial class CreateOrderPage : Page
    {
        private readonly ICustomerService _customers = OrderServices.Customers;
        private readonly IProductService _products = OrderServices.Products;
        private readonly IOrderService _orders = OrderServices.Orders;
        private OrderDraft _draft = new OrderDraft();

        public ObservableCollection<OrderLineViewModel> Lines { get; } = new ObservableCollection<OrderLineViewModel>();
        public ObservableCollection<VariantInfo> VariantResults { get; } = new ObservableCollection<VariantInfo>();

        public CreateOrderPage()
        {
            InitializeComponent();
            UpdateTotals();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadVariantsAsync("");
        }

        // ------------------------------------------------------- Khách hàng
        private async void CustomerBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;

            _draft.CustomerId = null;   // gõ lại thì bỏ khách đã chọn
            string keyword = sender.Text.Trim();
            if (keyword.Length == 0)
            {
                sender.ItemsSource = null;
                return;
            }

            try
            {
                var list = await Task.Run(() => _customers.SearchCustomers(keyword));
                sender.ItemsSource = list;
                sender.IsSuggestionListOpen = list != null && list.Count > 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi tìm khách hàng: " + ex.Message);
            }
        }

        private void CustomerBox_SuggestionChosen(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
        {
            var c = args.SelectedItem as CustomerInfo;
            if (c == null) return;
            _draft.CustomerId = c.Id;
            sender.Text = c.ToString();
        }

        private async void CustomerBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            if (args.ChosenSuggestion is CustomerInfo c)
            {
                _draft.CustomerId = c.Id;
                sender.Text = c.ToString();
            }
            else
            {
                string kw = (args.QueryText ?? "").Trim();
                if (kw.Length > 0)
                {
                    try
                    {
                        var matches = await Task.Run(() => _customers.SearchCustomers(kw));
                        var first = matches?.FirstOrDefault();
                        if (first != null)
                        {
                            _draft.CustomerId = first.Id;
                            sender.Text = first.ToString();
                        }
                    }
                    catch { }
                }
            }
        }

        // --------------------------------------------------- Tìm / thêm SP
        private async Task LoadVariantsAsync(string keyword)
        {
            try
            {
                string text = (keyword ?? "").Trim();
                var list = await Task.Run(() => _products.SearchVariants(text));
                VariantResults.Clear();
                foreach (var v in list) VariantResults.Add(v);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Lỗi tìm sản phẩm: " + ex.Message);
            }
        }

        private async void VariantBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                await LoadVariantsAsync(sender.Text);
            }
        }

        private async void VariantBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            await LoadVariantsAsync(args.QueryText);
            if (VariantResults.Count == 0)
                await ShowMessage("Thông báo", "Không tìm thấy sản phẩm.");
        }

        private async void AddVariant_Click(object sender, RoutedEventArgs e)
        {
            var v = ((FrameworkElement)sender).Tag as VariantInfo;
            string error = _draft.AddVariant(v);
            if (error != null)
            {
                await ShowMessage("Không thể thêm", error);
                return;
            }

            var existing = Lines.FirstOrDefault(l => l.Line.VariantId == v.Id);
            if (existing != null)
            {
                existing.Refresh();   // thêm trùng: dòng cũ tăng số lượng
            }
            else
            {
                var line = _draft.Lines.First(l => l.VariantId == v.Id);
                var vm = new OrderLineViewModel(_draft, line);
                vm.Changed += (s, ev) => UpdateTotals();
                Lines.Add(vm);
            }
            UpdateTotals();
        }

        // ------------------------------------------------ Chi tiết đơn
        private void DeleteLine_Click(object sender, RoutedEventArgs e)
        {
            var vm = ((FrameworkElement)sender).Tag as OrderLineViewModel;
            if (vm == null) return;
            _draft.RemoveLine(vm.Line.VariantId);
            Lines.Remove(vm);
            UpdateTotals();
        }

        /// <summary>Tổng luôn tính từ _draft, không cộng dồn thủ công.</summary>
        private void UpdateTotals()
        {
            TotalText.Text = "TỔNG: " + Money.Format(_draft.Total);
            SaveButton.IsEnabled = Lines.Count > 0;
        }

        // ------------------------------------------------ Lưu / Hủy
        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            var item = PaymentBox.SelectedItem as ComboBoxItem;
            _draft.PaymentMethod = item == null ? null : Convert.ToString(item.Content);
            _draft.Note = NoteBox.Text.Trim();

            string error = _draft.Validate();
            if (error != null)
            {
                await ShowMessage("Chưa thể lưu", error);
                return;
            }
            try
            {
                int orderId = _orders.CreateOrder(_draft);   // T5 viết bản thật
                await ShowMessage("Thành công", "Đã tạo đơn hàng (mã " + orderId + ").");
                ResetForm();
            }
            catch (Exception ex)
            {
                await ShowMessage("Lỗi", "Không lưu được đơn: " + ex.Message);
            }
        }

        private async void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (Lines.Count > 0)
            {
                bool ok = await Confirm("Xác nhận", "Đơn đang soạn sẽ bị bỏ. Bạn chắc chắn?");
                if (!ok) return;
            }
            ResetForm();
        }

        private void ResetForm()
        {
            _draft = new OrderDraft();
            Lines.Clear();
            VariantResults.Clear();
            CustomerBox.Text = "";
            CustomerBox.ItemsSource = null;
            VariantBox.Text = "";
            NoteBox.Text = "";
            PaymentBox.SelectedIndex = 0;
            UpdateTotals();
            _ = LoadVariantsAsync("");
        }

        // ------------------------------------------------ Hộp thoại
        // Khi D2 của Diệp xong, thay hai hàm này bằng hộp thoại dùng chung.
        private async Task ShowMessage(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                CloseButtonText = "OK",
                XamlRoot = XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async Task<bool> Confirm(string title, string message)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = message,
                PrimaryButtonText = "Đồng ý",
                CloseButtonText = "Không",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = XamlRoot
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
    }
}
