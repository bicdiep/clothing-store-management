using System;
using System.ComponentModel;
using catstume.Orders.Models;

namespace catstume.Orders.ViewModels
{
    /// <summary>Bọc một OrderLine để giao diện tự cập nhật khi đổi số lượng.</summary>
    public class OrderLineViewModel : INotifyPropertyChanged
    {
        private readonly OrderDraft _draft;

        public OrderLine Line { get; private set; }

        public event PropertyChangedEventHandler PropertyChanged;
        /// <summary>Báo cho trang cập nhật tổng tiền.</summary>
        public event EventHandler Changed;

        public OrderLineViewModel(OrderDraft draft, OrderLine line)
        {
            _draft = draft;
            Line = line;
        }

        public string ProductName { get { return Line.ProductName; } }
        public string? ImageUrl { get { return Line.ImageUrl; } }
        public string Size { get { return Line.Size; } }
        public string Color { get { return Line.Color; } }
        public string UnitPriceText { get { return Money.Format(Line.UnitPrice); } }
        public string LineTotalText { get { return Money.Format(Line.LineTotal); } }
        public string StockWarning
        {
            get { return Line.IsOverStock ? "Vượt tồn kho (còn " + Line.AvailableStock + ")" : ""; }
        }

        // NumberBox.Value là double
        public double Quantity
        {
            get { return Line.Quantity; }
            set
            {
                bool valid = !double.IsNaN(value) && value >= 1 && value == Math.Floor(value) && value <= int.MaxValue;
                if (valid) _draft.SetQuantity(Line.VariantId, (int)value);
                Refresh();   // giá trị sai thì trả về số lượng cũ
            }
        }

        /// <summary>Gọi khi dòng bị thay đổi từ bên ngoài (ví dụ thêm trùng biến thể).</summary>
        public void Refresh()
        {
            Raise("Quantity");
            Raise("LineTotalText");
            Raise("StockWarning");
            var h = Changed;
            if (h != null) h(this, EventArgs.Empty);
        }

        private void Raise(string name)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }
}
