using System;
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
            "Cùng mình khám phá những item xinh xắn nhất hôm nay nhé! ✨",
            "Mèo thần tài chúc bạn một ngày ngập tràn niềm vui và may mắn! 🐾",
            "Nhập mã CATSTUME50 để được giảm 50k cho đơn đầu tiên nha! 🎁",
            "Áo khoác hoodie mới về cực tôn dáng, ghé xem ngay kẻo hết size nè! 👚",
            "Meow meow~ Cảm ơn sen đã ghé Catstume! Bạn muốn chọn đồ gì nào? 💖",
            "Vừa có thêm voucher Freeship toàn quốc đó nha sen ơi! 🚚"
        };

        public LuckyCatWidget()
        {
            InitializeComponent();

            // Set up paw waving animation timer
            _waveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(220)
            };
            _waveTimer.Tick += WaveTimer_Tick;
            _waveTimer.Start();
        }

        private void WaveTimer_Tick(object? sender, object e)
        {
            // Waving animation (-35 to -5 degrees)
            if (_waveDirection)
            {
                PawRotate.Angle = -35;
            }
            else
            {
                PawRotate.Angle = -5;
            }
            _waveDirection = !_waveDirection;
        }

        private void MascotContainer_PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            MascotContainer.BorderBrush = (SolidColorBrush)Application.Current.Resources["PrimaryBrandBrush"];
            PawRotate.Angle = -45; // paw raises higher excitedly
        }

        private void MascotContainer_PointerExited(object sender, PointerRoutedEventArgs e)
        {
            MascotContainer.BorderBrush = (SolidColorBrush)Application.Current.Resources["BorderPinkBrush"];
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
