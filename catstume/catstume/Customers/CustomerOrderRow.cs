using System.Globalization;
using Windows.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using catstume.Orders.Models;

namespace catstume.Customers
{
    /// <summary>Dòng hiển thị đơn hàng (chỉ phục vụ UI: chuỗi hiển thị + màu badge theo theme).</summary>
    public class CustomerOrderRow
    {
        public CustomerOrderRow(CustomerOrder o, int stt)
        {
            Order = o;
            Stt = stt;
        }

        public CustomerOrder Order { get; }
        public int Stt { get; }

        public bool IsCancelled => Order.Status == "Cancelled";
        public string OrderCode => "#" + Order.OrderId;
        public string DateText => Order.OrderDate.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
        public string ItemsText => Order.ItemCount + " sản phẩm";
        public string TotalText => Money.Format(Order.TotalAmount);
        public double RowOpacity => IsCancelled ? 0.55 : 1.0;
        public TextDecorations TotalDecoration => IsCancelled ? TextDecorations.Strikethrough : TextDecorations.None;

        public string PaymentText => Order.PaymentMethod switch
        {
            "Cash" => "Tiền mặt",
            "Transfer" => "Chuyển khoản",
            "Card" => "Thẻ",
            _ => Order.PaymentMethod
        };

        public string StatusText => Order.Status switch
        {
            "Pending" => "Chờ xử lý",
            "Confirmed" => "Đã xác nhận",
            "Shipping" => "Đang giao",
            "Completed" => "Hoàn thành",
            "Cancelled" => "Đã hủy",
            _ => Order.Status
        };

        public Brush BadgeBackground => Res(Order.Status switch
        {
            "Completed" => "AccentMintSoftBrush",
            "Cancelled" => "PrimaryPaleBrush",
            "Shipping" => "SecondarySoftBrush",
            _ => "AccentPeachSoftBrush"
        });

        public Brush BadgeForeground => Res(Order.Status switch
        {
            "Completed" => "AccentMintBrush",
            "Cancelled" => "PrimaryDarkBrush",
            "Shipping" => "SecondaryDarkBrush",
            _ => "AccentPeachBrush"
        });

        private static Brush Res(string key) => (Brush)Application.Current.Resources[key];
    }
}
