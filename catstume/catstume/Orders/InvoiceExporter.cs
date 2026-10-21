using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using catstume.Orders.Models;
using Microsoft.UI.Xaml;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace catstume.Orders
{
    /// <summary>
    /// Xuất hóa đơn của một đơn hàng ra file HTML (mở bằng trình duyệt để in hoặc lưu thành PDF).
    /// </summary>
    public static class InvoiceExporter
    {
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        /// <summary>Cho người dùng chọn nơi lưu, ghi file hóa đơn rồi mở nó. Trả về false nếu người dùng hủy.</summary>
        public static async Task<bool> ExportAsync(OrderSummary order, IReadOnlyList<OrderDetailLine> lines)
        {
            var window = MainWindow.Current ?? throw new InvalidOperationException("Không tìm thấy cửa sổ chính.");

            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = $"HoaDon_{order.OrderId}"
            };
            picker.FileTypeChoices.Add("Hóa đơn (HTML)", new List<string> { ".html" });
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(window));

            StorageFile? file = await picker.PickSaveFileAsync();
            if (file == null) return false;

            await FileIO.WriteTextAsync(file, BuildHtml(order, lines), Windows.Storage.Streams.UnicodeEncoding.Utf8);
            await Windows.System.Launcher.LaunchFileAsync(file);
            return true;
        }

        public static string BuildHtml(OrderSummary order, IReadOnlyList<OrderDetailLine> lines)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\">");
            sb.AppendLine($"<title>Hóa đơn #{order.OrderId}</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:'Segoe UI',Arial,sans-serif;max-width:760px;margin:24px auto;color:#222;padding:0 16px}");
            sb.AppendLine("h1{text-align:center;margin:0}.sub{text-align:center;color:#666;margin:4px 0 20px}");
            sb.AppendLine(".meta p{margin:3px 0}table{width:100%;border-collapse:collapse;margin-top:16px}");
            sb.AppendLine("th,td{border-bottom:1px solid #ddd;padding:8px;text-align:left}th{background:#fff0f5}");
            sb.AppendLine(".r{text-align:right}.total{font-size:18px;font-weight:bold}.thanks{text-align:center;margin-top:28px;color:#666}");
            sb.AppendLine("@media print{body{margin:0}}");
            sb.AppendLine("</style></head><body>");
            sb.AppendLine("<h1>CATSTUME</h1><div class=\"sub\">HÓA ĐƠN BÁN HÀNG</div>");

            sb.AppendLine("<div class=\"meta\">");
            sb.AppendLine($"<p><b>Mã đơn hàng:</b> #{order.OrderId}</p>");
            sb.AppendLine($"<p><b>Ngày lập:</b> {order.OrderDate.ToString("dd/MM/yyyy HH:mm", Vi)}</p>");
            sb.AppendLine($"<p><b>Khách hàng:</b> {Enc(order.CustomerDisplay)}</p>");
            sb.AppendLine($"<p><b>Thanh toán:</b> {Enc(PaymentLabel(order.PaymentMethod))}</p>");
            sb.AppendLine($"<p><b>Trạng thái:</b> {Enc(OrderStatusHelper.ToVietnamese(order.Status))}</p>");
            if (!string.IsNullOrWhiteSpace(order.Note))
                sb.AppendLine($"<p><b>Ghi chú:</b> {Enc(order.Note)}</p>");
            sb.AppendLine("</div>");

            sb.AppendLine("<table><tr><th>#</th><th>Sản phẩm</th><th class=\"r\">SL</th><th class=\"r\">Đơn giá</th><th class=\"r\">Thành tiền</th></tr>");
            int index = 1;
            foreach (OrderDetailLine line in lines)
            {
                sb.AppendLine("<tr>" +
                    $"<td>{index++}</td>" +
                    $"<td>{Enc(line.ProductName)} ({Enc(line.Size)}, {Enc(line.Color)})<br><small>{Enc(line.Sku)}</small></td>" +
                    $"<td class=\"r\">{line.Quantity}</td>" +
                    $"<td class=\"r\">{Money.Format(line.UnitPrice)}</td>" +
                    $"<td class=\"r\">{Money.Format(line.LineTotal)}</td></tr>");
            }
            sb.AppendLine($"<tr><td colspan=\"4\" class=\"r total\">Tổng cộng</td><td class=\"r total\">{Money.Format(order.TotalAmount)}</td></tr>");
            sb.AppendLine("</table>");
            sb.AppendLine("<p class=\"thanks\">Cảm ơn quý khách đã mua hàng!</p>");
            sb.AppendLine("</body></html>");
            return sb.ToString();
        }

        private static string Enc(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

        private static string PaymentLabel(string method) => method switch
        {
            "Cash" => "Tiền mặt",
            "Transfer" => "Chuyển khoản",
            "Card" => "Thẻ",
            _ => method
        };
    }
}
