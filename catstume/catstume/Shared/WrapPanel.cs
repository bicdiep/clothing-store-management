using System;
using Windows.Foundation;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace catstume.Shared
{
    /// <summary>
    /// Adaptive Responsive Grid/WrapPanel tự động chia cột đều nhau (3, 4, 5, 6 cột)
    /// theo chiều rộng cửa sổ Desktop, giúp các Product Card luôn thẳng hàng tuyệt đối với Hero Banner.
    /// </summary>
    public sealed class WrapPanel : Panel
    {
        public double MinItemWidth { get; set; } = 198.0;
        public double HorizontalSpacing { get; set; } = 16.0;
        public double VerticalSpacing { get; set; } = 18.0;

        protected override Size MeasureOverride(Size availableSize)
        {
            int count = Children.Count;
            if (count == 0) return new Size(0, 0);

            double maxWidth = double.IsInfinity(availableSize.Width) || availableSize.Width <= 0
                ? 1000
                : availableSize.Width;

            int columns = Math.Max(1, (int)Math.Floor((maxWidth + HorizontalSpacing) / (MinItemWidth + HorizontalSpacing)));
            double itemWidth = Math.Floor((maxWidth - (columns - 1) * HorizontalSpacing) / columns);

            double totalHeight = 0;
            double currentRowHeight = 0;
            int colIndex = 0;

            for (int i = 0; i < count; i++)
            {
                UIElement child = Children[i];
                if (child is FrameworkElement fe)
                {
                    fe.Width = itemWidth;
                    fe.Margin = new Thickness(0);
                }

                child.Measure(new Size(itemWidth, double.PositiveInfinity));
                currentRowHeight = Math.Max(currentRowHeight, child.DesiredSize.Height);

                colIndex++;
                if (colIndex == columns || i == count - 1)
                {
                    totalHeight += currentRowHeight;
                    if (i < count - 1) totalHeight += VerticalSpacing;
                    currentRowHeight = 0;
                    colIndex = 0;
                }
            }

            return new Size(maxWidth, totalHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            int count = Children.Count;
            if (count == 0) return finalSize;

            double maxWidth = finalSize.Width > 0 ? finalSize.Width : 1000;
            int columns = Math.Max(1, (int)Math.Floor((maxWidth + HorizontalSpacing) / (MinItemWidth + HorizontalSpacing)));
            double itemWidth = Math.Floor((maxWidth - (columns - 1) * HorizontalSpacing) / columns);

            double y = 0;
            int i = 0;
            while (i < count)
            {
                int rowEnd = Math.Min(i + columns, count);
                double rowHeight = 0;
                for (int j = i; j < rowEnd; j++)
                {
                    rowHeight = Math.Max(rowHeight, Children[j].DesiredSize.Height);
                }

                for (int j = i; j < rowEnd; j++)
                {
                    int col = j - i;
                    double x = col * (itemWidth + HorizontalSpacing);
                    Children[j].Arrange(new Rect(x, y, itemWidth, rowHeight));
                }

                y += rowHeight + VerticalSpacing;
                i = rowEnd;
            }

            return finalSize;
        }
    }
}
