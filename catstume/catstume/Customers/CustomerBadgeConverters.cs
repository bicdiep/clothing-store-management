using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

namespace catstume.Customers
{
    /// <summary>Chỉ phục vụ hiển thị: nền badge trạng thái khách hàng.</summary>
    public class ActiveToBadgeBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            string key = value is true ? "AccentMintSoftBrush" : "BgSurface3Brush";
            return (Brush)Application.Current.Resources[key];
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
            => throw new NotSupportedException();
    }

    /// <summary>Chỉ phục vụ hiển thị: màu chữ badge trạng thái khách hàng.</summary>
    public class ActiveToBadgeTextBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            string key = value is true ? "AccentMintBrush" : "TextMutedBrush";
            return (Brush)Application.Current.Resources[key];
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
            => throw new NotSupportedException();
    }
}
