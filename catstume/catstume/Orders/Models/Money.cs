using System.Globalization;

namespace catstume.Orders.Models
{
    public static class Money
    {
        private static readonly CultureInfo Vi = new CultureInfo("vi-VN");
        public static string Format(decimal value) { return value.ToString("N0", Vi) + " đ"; }
    }
}
