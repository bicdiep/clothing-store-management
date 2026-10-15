using System;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace catstume.Shared
{
    public sealed partial class LuckyCatWidget : UserControl
    {
        private readonly DispatcherTimer _waveTimer;
        private bool _waveDirection = true;
        private int _speechIndex = 0;

        private readonly string[] _luckyQuotes = new[]
        {
            "Mã CATSTUME50 giảm ngay 50K",
            "Freeship tự động từ đơn 299K",
            "BST Pastel Cloud mới lên kệ",
            "Mã CLOUD100K giảm 100K đơn 699K",
            "Hỗ trợ đổi size tận nhà 15 ngày"
        };

        public LuckyCatWidget()
        {
            InitializeComponent();

            ProductCardFactory.AttachGlassElevation(MascotContainer, 8f);
            ProductCardFactory.AttachTactilePress(InteractButton, 1.8, 6f);

            _waveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(240)
            };
            _waveTimer.Tick += WaveTimer_Tick;
            _waveTimer.Start();
        }

        private void WaveTimer_Tick(object? sender, object e)
        {
            PawRotate.Angle = _waveDirection ? -34 : -6;
            _waveDirection = !_waveDirection;
        }

        private void MascotContainer_PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            MascotContainer.BorderBrush = (Brush)Application.Current.Resources["GlassActive3DBorderBrush"];
            MascotContainer.Translation = new Vector3(0, -2f, 14f);
            PawRotate.Angle = -45;
        }

        private void MascotContainer_PointerExited(object sender, PointerRoutedEventArgs e)
        {
            MascotContainer.BorderBrush = (Brush)Application.Current.Resources["Glass3DBorderBrush"];
            MascotContainer.Translation = new Vector3(0, 0f, 8f);
        }

        private void MascotContainer_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            NextQuote();
        }

        private void InteractButton_Click(object sender, RoutedEventArgs e)
        {
            NextQuote();
        }

        private void NextQuote()
        {
            _speechIndex = (_speechIndex + 1) % _luckyQuotes.Length;
            SpeechText.Text = _luckyQuotes[_speechIndex];
        }
    }
}
