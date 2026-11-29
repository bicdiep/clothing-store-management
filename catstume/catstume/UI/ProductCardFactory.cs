using System;
using System.Numerics;
using Windows.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace catstume.UI
{
    /// <summary>
    /// Component tiện ích UI dùng chung cho toàn bộ ứng dụng Catstume:
    /// chuyển đổi mã màu, hiển thị icon SVG, hiệu ứng đổ bóng nổi iOS Clean Glass và nút bấm 3D Tactile.
    /// </summary>
    public static class ProductCardFactory
    {
        public static Color ParseHexColor(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return Color.FromArgb(255, 244, 63, 110);
            string s = hex.TrimStart('#');
            try
            {
                if (s.Length == 6)
                {
                    byte r = Convert.ToByte(s.Substring(0, 2), 16);
                    byte g = Convert.ToByte(s.Substring(2, 2), 16);
                    byte b = Convert.ToByte(s.Substring(4, 2), 16);
                    return Color.FromArgb(255, r, g, b);
                }
                if (s.Length == 8)
                {
                    byte a = Convert.ToByte(s.Substring(0, 2), 16);
                    byte r = Convert.ToByte(s.Substring(2, 2), 16);
                    byte g = Convert.ToByte(s.Substring(4, 2), 16);
                    byte b = Convert.ToByte(s.Substring(6, 2), 16);
                    return Color.FromArgb(a, r, g, b);
                }
            }
            catch
            {
                // Ignore invalid hex and fallback
            }
            return Color.FromArgb(255, 244, 63, 110);
        }

        public static SolidColorBrush BrushFromHex(string hex) => new SolidColorBrush(ParseHexColor(hex));

        /// <summary>
        /// Tạo Image hiển thị file SVG sắc nét từ Assets/Icons/.
        /// </summary>
        public static Image CreateSvgIcon(string svgFileOrUri, double size = 15)
        {
            string uriStr = svgFileOrUri.StartsWith("ms-appx://", StringComparison.OrdinalIgnoreCase)
                ? svgFileOrUri
                : $"ms-appx:///Assets/Icons/{svgFileOrUri}";

            return new Image
            {
                Source = new SvgImageSource(new Uri(uriStr)),
                Width = size,
                Height = size,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        /// <summary>
        /// Gắn hiệu ứng đổ bóng nổi iOS Clean Glass (ThemeShadow + 3D Z-Translation) cho Container/Border.
        /// </summary>
        public static void AttachGlassElevation(FrameworkElement element, float zDepth = 8f)
        {
            element.Shadow = new ThemeShadow();
            element.Translation = new Vector3(0, 0, zDepth);
        }

        /// <summary>
        /// Gắn cơ chế nút bấm vật lý 3D Tactile với độ nổi vừa phải: khi nhấn chuột nút lún nhẹ (Y + 1.5px),
        /// khi nhả chuột nút nảy lên êm ái như một nút bấm thật.
        /// </summary>
        public static void AttachTactilePress(Button btn, double normalBottomLip = 2.2, float restZ = 6f)
        {
            btn.Shadow = new ThemeShadow();
            btn.Translation = new Vector3(0, 0, restZ);

            var baseThickness = btn.BorderThickness.Bottom > 0
                ? btn.BorderThickness
                : new Thickness(1.0, 1.0, 1.0, normalBottomLip);
            btn.BorderThickness = baseThickness;

            btn.PointerEntered += (s, e) =>
            {
                btn.Translation = new Vector3(0, -1.0f, restZ + 2f);
            };

            btn.PointerExited += (s, e) =>
            {
                btn.Translation = new Vector3(0, 0, restZ);
                btn.BorderThickness = baseThickness;
            };

            btn.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((s, e) =>
            {
                btn.Translation = new Vector3(0, 1.5f, 1f);
                btn.BorderThickness = new Thickness(baseThickness.Left, baseThickness.Top, baseThickness.Right, 1.0);
            }), true);

            btn.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((s, e) =>
            {
                btn.Translation = new Vector3(0, 0, restZ);
                btn.BorderThickness = baseThickness;
            }), true);
        }
    }
}
