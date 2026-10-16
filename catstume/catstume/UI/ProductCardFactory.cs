using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Windows.Foundation;
using Windows.UI;
using Microsoft.UI;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using catstume.Core;
using catstume.Shared;

namespace catstume.UI
{
    /// <summary>
    /// Component tái sử dụng tạo Product Card hiệu ứng iOS Clean Glass, nút bấm 3D Tactile
    /// và hộp thoại Quick-View chi tiết sản phẩm theo hệ thống thiết kế Catstume v4.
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

        public static FrameworkElement CreateProductCard(
            ProductItem product,
            Action<ProductItem>? onAddedToCart = null,
            Action<ProductItem>? onFavoriteChanged = null)
        {
            var glassBrush = (Brush)Application.Current.Resources["GlassCardBrush"];
            var borderNormal = (Brush)Application.Current.Resources["Glass3DBorderBrush"];
            var borderHover = (Brush)Application.Current.Resources["GlassActive3DBorderBrush"];
            var textPrimary = BrushFromHex("#1A2138");
            var primaryBrush = BrushFromHex("#E11D62");

            // Container hiệu ứng Clean Frosted Glass (40~60% opacity) + độ nổi vừa phải
            var cardBorder = new Border
            {
                Width = 228,
                Background = glassBrush,
                BorderBrush = borderNormal,
                BorderThickness = new Thickness(1.0, 1.0, 1.0, 2.0),
                CornerRadius = new CornerRadius(20),
                Margin = new Thickness(0, 0, 14, 16),
                Shadow = new ThemeShadow(),
                Translation = new Vector3(0, 0, 8f)
            };

            var rootStack = new StackPanel();

            // ── 1. IMAGE / STUDIO SHOWCASE AREA (Clean Soft Pastel Frame) ──
            Color studioBase = ParseHexColor(product.StudioBgHex);
            var studioGlassBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            studioGlassBrush.GradientStops.Add(new GradientStop { Color = Color.FromArgb(140, studioBase.R, studioBase.G, studioBase.B), Offset = 0.0 });
            studioGlassBrush.GradientStops.Add(new GradientStop { Color = Color.FromArgb(200, 248, 250, 255), Offset = 0.55 });
            studioGlassBrush.GradientStops.Add(new GradientStop { Color = Color.FromArgb(160, 238, 246, 255), Offset = 1.0 });

            var imageGrid = new Grid
            {
                Height = 186,
                CornerRadius = new CornerRadius(18, 18, 14, 14),
                Margin = new Thickness(8, 8, 8, 2),
                Background = studioGlassBrush,
                BorderBrush = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                BorderThickness = new Thickness(1)
            };

            // Soft glowing glass halo behind garment
            var studioCircle = new Ellipse
            {
                Width = 132,
                Height = 132,
                Fill = new SolidColorBrush(Color.FromArgb(165, 255, 255, 255)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            imageGrid.Children.Add(studioCircle);

            // Floor shadow under garment
            var floorShadow = new Ellipse
            {
                Width = 74,
                Height = 11,
                Fill = new SolidColorBrush(Color.FromArgb(22, 26, 33, 56)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 15)
            };
            imageGrid.Children.Add(floorShadow);

            // Garment Visual Container
            var garmentScale = new ScaleTransform { ScaleX = 1.0, ScaleY = 1.0, CenterX = 62, CenterY = 62 };
            var visualContainer = new Grid
            {
                Width = 124,
                Height = 124,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                RenderTransform = garmentScale
            };

            bool loadedRealImage = false;
            if (!string.IsNullOrWhiteSpace(product.ImageUrl))
            {
                try
                {
                    Uri? imageUri = null;
                    string trimmedUrl = product.ImageUrl.Trim();

                    if (trimmedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        trimmedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                        trimmedUrl.StartsWith("ms-appx://", StringComparison.OrdinalIgnoreCase))
                    {
                        imageUri = new Uri(trimmedUrl);
                    }
                    else if (File.Exists(trimmedUrl))
                    {
                        imageUri = new Uri(trimmedUrl);
                    }
                    else
                    {
                        string candidatePath = System.IO.Path.Combine(AppContext.BaseDirectory, trimmedUrl.Replace('/', System.IO.Path.DirectorySeparatorChar));
                        if (File.Exists(candidatePath))
                        {
                            imageUri = new Uri(candidatePath);
                        }
                        else
                        {
                            // Tự động ghép link Supabase Storage nhóm: bucket item-pic
                            string? projectRef = GetSupabaseProjectRef();
                            if (!string.IsNullOrEmpty(projectRef))
                            {
                                string relative = trimmedUrl.TrimStart('/');
                                if (relative.StartsWith("images/", StringComparison.OrdinalIgnoreCase))
                                {
                                    relative = "item-pic/" + relative.Substring("images/".Length);
                                }
                                else if (!relative.StartsWith("item-pic/", StringComparison.OrdinalIgnoreCase))
                                {
                                    relative = "item-pic/" + relative;
                                }
                                string supabaseStorageUrl = $"https://{projectRef}.supabase.co/storage/v1/object/public/{relative}";
                                imageUri = new Uri(supabaseStorageUrl);
                            }
                        }
                    }

                    if (imageUri != null)
                    {
                        var img = new Image
                        {
                            Source = new BitmapImage(imageUri),
                            Stretch = Stretch.UniformToFill
                        };
                        img.ImageFailed += (s, e) =>
                        {
                            visualContainer.Children.Clear();
                            visualContainer.Children.Add(BuildGarmentIllustration(product));
                        };
                        visualContainer.Children.Add(img);
                        loadedRealImage = true;
                    }
                }
                catch
                {
                    loadedRealImage = false;
                }
            }

            if (!loadedRealImage)
            {
                visualContainer.Children.Add(BuildGarmentIllustration(product));
            }

            imageGrid.Children.Add(visualContainer);

            // Top-left 3D Status Pill Badge (Using larger custom SVG icon)
            if (!string.IsNullOrWhiteSpace(product.BadgeText))
            {
                var (badgeBg, badgeFg, badgeLip) = product.BadgeKind switch
                {
                    "Sale" => ("#FF4D8A", "#FFFFFF", "#D42660"),
                    "New" => ("#29B6F6", "#FFFFFF", "#0284C7"),
                    "Hot" => ("#F59F00", "#FFFFFF", "#D97706"),
                    "Best" => ("#FFEAF2", "#E11D62", "#FFB8D2"),
                    _ => ("#FF4D8A", "#FFFFFF", "#D42660")
                };

                var badgeStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 5,
                    VerticalAlignment = VerticalAlignment.Center
                };

                if (product.BadgeKind == "Best")
                {
                    badgeStack.Children.Add(CreateSvgIcon("heart_filled.svg", 13));
                }
                else if (product.BadgeKind == "New")
                {
                    badgeStack.Children.Add(CreateSvgIcon("sparkle.svg", 13));
                }

                badgeStack.Children.Add(new TextBlock
                {
                    Text = product.BadgeText,
                    FontSize = 11,
                    FontWeight = FontWeights.ExtraBold,
                    Foreground = BrushFromHex(badgeFg),
                    VerticalAlignment = VerticalAlignment.Center
                });

                var badgeBorder = new Border
                {
                    Background = BrushFromHex(badgeBg),
                    BorderBrush = BrushFromHex(badgeLip),
                    BorderThickness = new Thickness(1, 1, 1, 2.2),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(10, 4, 10, 4),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(10, 10, 0, 0),
                    Child = badgeStack
                };
                imageGrid.Children.Add(badgeBorder);
            }

            // Top-right 3D Tactile Wishlist Heart Button (Glass pill with ~50% opacity & moderate elevation)
            var heartImg = CreateSvgIcon(product.IsFavorite ? "heart_filled.svg" : "heart_outline.svg", 17);

            var heartBtn = new Button
            {
                Width = 34,
                Height = 34,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(17),
                Background = new SolidColorBrush(Color.FromArgb(140, 255, 255, 255)),
                BorderBrush = product.IsFavorite ? BrushFromHex("#FFB8D2") : borderNormal,
                BorderThickness = new Thickness(1, 1, 1, 1.8),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 8, 8, 0),
                Content = heartImg
            };
            AttachTactilePress(heartBtn, 1.8, 6f);
            ToolTipService.SetToolTip(heartBtn, "Yêu thích");

            heartBtn.Click += (s, e) =>
            {
                StoreCatalogService.ToggleFavorite(product.Id);
                heartImg.Source = new SvgImageSource(new Uri(
                    product.IsFavorite ? "ms-appx:///Assets/Icons/heart_filled.svg" : "ms-appx:///Assets/Icons/heart_outline.svg"));
                heartBtn.BorderBrush = product.IsFavorite ? BrushFromHex("#FFB8D2") : borderNormal;
                onFavoriteChanged?.Invoke(product);
            };
            imageGrid.Children.Add(heartBtn);

            // Make image area clickable for Quick-View modal
            imageGrid.PointerReleased += async (s, e) =>
            {
                if (e.OriginalSource is FrameworkElement fe && IsInsideButton(fe)) return;
                if (cardBorder.XamlRoot != null)
                {
                    await ShowProductQuickViewAsync(cardBorder.XamlRoot, product, onAddedToCart);
                }
            };

            rootStack.Children.Add(imageGrid);

            // ── 2. MINIMAL, CLEAN PRODUCT INFO AREA ──
            var infoStack = new StackPanel
            {
                Padding = new Thickness(14, 10, 14, 14),
                Spacing = 6
            };

            // Row 1: Concise Product Title
            var titleBlock = new TextBlock
            {
                Text = product.Name,
                FontSize = 13.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = textPrimary,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            ToolTipService.SetToolTip(titleBlock, product.Name);
            infoStack.Children.Add(titleBlock);

            // Row 2: Color Swatches (Left) + Larger 15px SVG Star Rating (Right)
            var metaRow = new Grid();
            var swatchesStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 5,
                VerticalAlignment = VerticalAlignment.Center
            };
            foreach (var colorOpt in product.Colors.Take(3))
            {
                var dot = new Border
                {
                    Width = 13,
                    Height = 13,
                    CornerRadius = new CornerRadius(6.5),
                    Background = BrushFromHex(colorOpt.Hex),
                    BorderBrush = new SolidColorBrush(Colors.White),
                    BorderThickness = new Thickness(1.5)
                };
                ToolTipService.SetToolTip(dot, colorOpt.Name);
                swatchesStack.Children.Add(dot);
            }
            metaRow.Children.Add(swatchesStack);

            var ratingBadge = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 4,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            ratingBadge.Children.Add(CreateSvgIcon("star.svg", 15));
            ratingBadge.Children.Add(new TextBlock
            {
                Text = $"{product.Rating:0.0}",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#4A5578"),
                VerticalAlignment = VerticalAlignment.Center
            });
            metaRow.Children.Add(ratingBadge);
            infoStack.Children.Add(metaRow);

            // Row 3: Price + Real Tactile 3D Push Button (+ Giỏ)
            var priceGrid = new Grid { Margin = new Thickness(0, 3, 0, 0) };
            var priceStack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Spacing = 0,
                VerticalAlignment = VerticalAlignment.Center
            };

            priceStack.Children.Add(new TextBlock
            {
                Text = product.PriceFormatted,
                FontSize = 15,
                FontWeight = FontWeights.ExtraBold,
                Foreground = primaryBrush
            });

            if (product.HasDiscount)
            {
                priceStack.Children.Add(new TextBlock
                {
                    Text = product.OriginalPriceFormatted,
                    FontSize = 10.5,
                    Foreground = BrushFromHex("#7E8BA8"),
                    TextDecorations = Windows.UI.Text.TextDecorations.Strikethrough
                });
            }
            priceGrid.Children.Add(priceStack);

            // Tactile 3D Push Button (+ Giỏ) with larger 17px SVG bag icon
            var btnIcon = CreateSvgIcon("bag_add.svg", 17);
            var addBtnText = new TextBlock
            {
                Text = "Giỏ",
                FontSize = 12.5,
                FontWeight = FontWeights.ExtraBold,
                Foreground = new SolidColorBrush(Colors.White),
                VerticalAlignment = VerticalAlignment.Center
            };

            var btnContentStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                VerticalAlignment = VerticalAlignment.Center
            };
            btnContentStack.Children.Add(btnIcon);
            btnContentStack.Children.Add(addBtnText);

            var addCartBtn = new Button
            {
                Height = 34,
                Padding = new Thickness(12, 0, 12, 0),
                CornerRadius = new CornerRadius(17),
                Background = (Brush)Application.Current.Resources["PrimaryGradientBrush"],
                BorderBrush = (Brush)Application.Current.Resources["Primary3DLipBrush"],
                BorderThickness = new Thickness(1.0, 1.0, 1.0, 2.2),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Content = btnContentStack
            };
            AttachTactilePress(addCartBtn, 2.2, 6f);
            ToolTipService.SetToolTip(addCartBtn, "Thêm vào giỏ hàng");

            addCartBtn.Click += async (s, e) =>
            {
                StoreCatalogService.AddToCart(product);
                onAddedToCart?.Invoke(product);
                btnIcon.Source = new SvgImageSource(new Uri("ms-appx:///Assets/Icons/check_circle.svg"));
                addBtnText.Text = "Xong";
                addCartBtn.Background = BrushFromHex("#10B981");
                addCartBtn.BorderBrush = BrushFromHex("#047857");
                await System.Threading.Tasks.Task.Delay(750);
                btnIcon.Source = new SvgImageSource(new Uri("ms-appx:///Assets/Icons/bag_add.svg"));
                addBtnText.Text = "Giỏ";
                addCartBtn.Background = (Brush)Application.Current.Resources["PrimaryGradientBrush"];
                addCartBtn.BorderBrush = (Brush)Application.Current.Resources["Primary3DLipBrush"];
            };

            priceGrid.Children.Add(addCartBtn);
            infoStack.Children.Add(priceGrid);

            rootStack.Children.Add(infoStack);
            cardBorder.Child = rootStack;

            // Hover elevation micro-interaction on Glass Card
            cardBorder.PointerEntered += (s, e) =>
            {
                cardBorder.BorderBrush = borderHover;
                cardBorder.Translation = new Vector3(0, -3f, 16f);
                garmentScale.ScaleX = 1.05;
                garmentScale.ScaleY = 1.05;
            };

            cardBorder.PointerExited += (s, e) =>
            {
                cardBorder.BorderBrush = borderNormal;
                cardBorder.Translation = new Vector3(0, 0f, 8f);
                garmentScale.ScaleX = 1.0;
                garmentScale.ScaleY = 1.0;
            };

            return cardBorder;
        }

        private static bool IsInsideButton(DependencyObject? element)
        {
            while (element != null)
            {
                if (element is Button) return true;
                element = VisualTreeHelper.GetParent(element);
            }
            return false;
        }

        /// <summary>
        /// Vẽ minh họa trang phục thời trang sắc nét theo từng dòng sản phẩm của Catstume.
        /// </summary>
        public static Canvas BuildGarmentIllustration(ProductItem product)
        {
            var canvas = new Canvas { Width = 120, Height = 120 };
            var primary = BrushFromHex(product.GarmentPrimaryHex);
            var secondary = BrushFromHex(product.GarmentSecondaryHex);
            var accent = BrushFromHex(product.GarmentAccentHex);
            var white = new SolidColorBrush(Colors.White);
            var navy = BrushFromHex("#181826");

            switch (product.IllustrationType)
            {
                case "Hoodie":
                {
                    var leftEar = new Polygon { Points = new PointCollection { new Point(36, 22), new Point(32, 8), new Point(46, 16) }, Fill = primary };
                    var rightEar = new Polygon { Points = new PointCollection { new Point(84, 22), new Point(88, 8), new Point(74, 16) }, Fill = primary };
                    var leftEarInner = new Polygon { Points = new PointCollection { new Point(37, 19), new Point(35, 11), new Point(44, 16) }, Fill = accent };
                    var rightEarInner = new Polygon { Points = new PointCollection { new Point(83, 19), new Point(85, 11), new Point(76, 16) }, Fill = accent };
                    canvas.Children.Add(leftEar);
                    canvas.Children.Add(rightEar);
                    canvas.Children.Add(leftEarInner);
                    canvas.Children.Add(rightEarInner);

                    var hood = new Ellipse { Width = 48, Height = 26, Fill = secondary };
                    Canvas.SetLeft(hood, 36); Canvas.SetTop(hood, 14);
                    canvas.Children.Add(hood);

                    var leftSleeve = new Polygon { Points = new PointCollection { new Point(30, 32), new Point(12, 66), new Point(24, 72), new Point(34, 48) }, Fill = secondary };
                    var rightSleeve = new Polygon { Points = new PointCollection { new Point(90, 32), new Point(108, 66), new Point(96, 72), new Point(86, 48) }, Fill = secondary };
                    canvas.Children.Add(leftSleeve);
                    canvas.Children.Add(rightSleeve);

                    var body = new Rectangle { Width = 60, Height = 64, RadiusX = 12, RadiusY = 12, Fill = primary };
                    Canvas.SetLeft(body, 30); Canvas.SetTop(body, 30);
                    canvas.Children.Add(body);

                    var neck = new Ellipse { Width = 28, Height = 12, Fill = accent };
                    Canvas.SetLeft(neck, 46); Canvas.SetTop(neck, 24);
                    canvas.Children.Add(neck);

                    var str1 = new Rectangle { Width = 2.5, Height = 16, RadiusX = 1, RadiusY = 1, Fill = white };
                    Canvas.SetLeft(str1, 53); Canvas.SetTop(str1, 34);
                    var str2 = new Rectangle { Width = 2.5, Height = 16, RadiusX = 1, RadiusY = 1, Fill = white };
                    Canvas.SetLeft(str2, 64); Canvas.SetTop(str2, 34);
                    canvas.Children.Add(str1);
                    canvas.Children.Add(str2);

                    var pocket = new Polygon
                    {
                        Points = new PointCollection { new Point(40, 68), new Point(80, 68), new Point(84, 86), new Point(36, 86) },
                        Fill = secondary,
                        Opacity = 0.75
                    };
                    canvas.Children.Add(pocket);

                    var pawMain = new Ellipse { Width = 10, Height = 8, Fill = white };
                    Canvas.SetLeft(pawMain, 68); Canvas.SetTop(pawMain, 48);
                    canvas.Children.Add(pawMain);
                    break;
                }

                case "LuckyCatTee":
                {
                    var leftSleeve = new Polygon { Points = new PointCollection { new Point(32, 26), new Point(10, 46), new Point(20, 60), new Point(34, 48) }, Fill = secondary };
                    var rightSleeve = new Polygon { Points = new PointCollection { new Point(88, 26), new Point(110, 46), new Point(100, 60), new Point(86, 48) }, Fill = secondary };
                    canvas.Children.Add(leftSleeve);
                    canvas.Children.Add(rightSleeve);

                    var body = new Rectangle { Width = 58, Height = 68, RadiusX = 8, RadiusY = 8, Fill = primary };
                    Canvas.SetLeft(body, 31); Canvas.SetTop(body, 24);
                    canvas.Children.Add(body);

                    var collarOuter = new Ellipse { Width = 30, Height = 14, Fill = white };
                    Canvas.SetLeft(collarOuter, 45); Canvas.SetTop(collarOuter, 18);
                    var collarInner = new Ellipse { Width = 22, Height = 9, Fill = BrushFromHex(product.StudioBgHex) };
                    Canvas.SetLeft(collarInner, 49); Canvas.SetTop(collarInner, 19);
                    canvas.Children.Add(collarOuter);
                    canvas.Children.Add(collarInner);

                    var catHead = new Ellipse { Width = 28, Height = 24, Fill = white };
                    Canvas.SetLeft(catHead, 46); Canvas.SetTop(catHead, 44);
                    var catEarL = new Polygon { Points = new PointCollection { new Point(48, 48), new Point(46, 37), new Point(56, 44) }, Fill = white };
                    var catEarR = new Polygon { Points = new PointCollection { new Point(72, 48), new Point(74, 37), new Point(64, 44) }, Fill = white };
                    var eyeL = new Ellipse { Width = 4, Height = 4, Fill = navy };
                    Canvas.SetLeft(eyeL, 53); Canvas.SetTop(eyeL, 53);
                    var eyeR = new Ellipse { Width = 4, Height = 4, Fill = navy };
                    Canvas.SetLeft(eyeR, 63); Canvas.SetTop(eyeR, 53);
                    var nose = new Ellipse { Width = 4, Height = 3, Fill = BrushFromHex("#F43F6E") };
                    Canvas.SetLeft(nose, 58); Canvas.SetTop(nose, 57);
                    canvas.Children.Add(catEarL);
                    canvas.Children.Add(catEarR);
                    canvas.Children.Add(catHead);
                    canvas.Children.Add(eyeL);
                    canvas.Children.Add(eyeR);
                    canvas.Children.Add(nose);
                    break;
                }

                case "BabydollDress":
                case "FloralDress":
                {
                    var puffL = new Ellipse { Width = 22, Height = 24, Fill = secondary };
                    Canvas.SetLeft(puffL, 26); Canvas.SetTop(puffL, 22);
                    var puffR = new Ellipse { Width = 22, Height = 24, Fill = secondary };
                    Canvas.SetLeft(puffR, 72); Canvas.SetTop(puffR, 22);
                    canvas.Children.Add(puffL);
                    canvas.Children.Add(puffR);

                    var bodice = new Rectangle { Width = 38, Height = 24, RadiusX = 6, RadiusY = 6, Fill = primary };
                    Canvas.SetLeft(bodice, 41); Canvas.SetTop(bodice, 22);
                    canvas.Children.Add(bodice);

                    var skirt = new Polygon
                    {
                        Points = new PointCollection { new Point(41, 43), new Point(79, 43), new Point(96, 96), new Point(24, 96) },
                        Fill = primary
                    };
                    canvas.Children.Add(skirt);

                    var ruffle = new Polygon
                    {
                        Points = new PointCollection { new Point(27, 86), new Point(93, 86), new Point(96, 96), new Point(24, 96) },
                        Fill = secondary
                    };
                    canvas.Children.Add(ruffle);

                    var waistBand = new Rectangle { Width = 40, Height = 5, RadiusX = 2, RadiusY = 2, Fill = white };
                    Canvas.SetLeft(waistBand, 40); Canvas.SetTop(waistBand, 41);
                    var bowL = new Polygon { Points = new PointCollection { new Point(60, 43), new Point(50, 38), new Point(50, 49) }, Fill = white };
                    var bowR = new Polygon { Points = new PointCollection { new Point(60, 43), new Point(70, 38), new Point(70, 49) }, Fill = white };
                    canvas.Children.Add(waistBand);
                    canvas.Children.Add(bowL);
                    canvas.Children.Add(bowR);
                    break;
                }

                case "PleatedSkirt":
                {
                    var waist = new Rectangle { Width = 52, Height = 12, RadiusX = 4, RadiusY = 4, Fill = primary };
                    Canvas.SetLeft(waist, 34); Canvas.SetTop(waist, 26);
                    canvas.Children.Add(waist);

                    var skirtBody = new Polygon
                    {
                        Points = new PointCollection { new Point(34, 36), new Point(86, 36), new Point(98, 88), new Point(22, 88) },
                        Fill = primary
                    };
                    canvas.Children.Add(skirtBody);

                    for (int i = 0; i < 4; i++)
                    {
                        double topX = 44 + i * 10;
                        double botX = 38 + i * 14;
                        var pleat = new Line { X1 = topX, Y1 = 38, X2 = botX, Y2 = 86, Stroke = secondary, StrokeThickness = 2 };
                        canvas.Children.Add(pleat);
                    }
                    break;
                }

                case "CargoPants":
                case "Jeans":
                {
                    var waist = new Rectangle { Width = 54, Height = 12, RadiusX = 4, RadiusY = 4, Fill = secondary };
                    Canvas.SetLeft(waist, 33); Canvas.SetTop(waist, 18);
                    canvas.Children.Add(waist);

                    var legL = new Polygon
                    {
                        Points = new PointCollection { new Point(33, 28), new Point(60, 28), new Point(56, 96), new Point(26, 96) },
                        Fill = primary
                    };
                    var legR = new Polygon
                    {
                        Points = new PointCollection { new Point(60, 28), new Point(87, 28), new Point(94, 96), new Point(64, 96) },
                        Fill = primary
                    };
                    canvas.Children.Add(legL);
                    canvas.Children.Add(legR);

                    var pockL = new Rectangle { Width = 10, Height = 16, RadiusX = 3, RadiusY = 3, Fill = secondary };
                    Canvas.SetLeft(pockL, 28); Canvas.SetTop(pockL, 52);
                    var pockR = new Rectangle { Width = 10, Height = 16, RadiusX = 3, RadiusY = 3, Fill = secondary };
                    Canvas.SetLeft(pockR, 82); Canvas.SetTop(pockR, 52);
                    canvas.Children.Add(pockL);
                    canvas.Children.Add(pockR);
                    break;
                }

                case "Shirt":
                case "BomberJacket":
                {
                    var slvL = new Polygon { Points = new PointCollection { new Point(32, 26), new Point(14, 64), new Point(26, 70), new Point(36, 46) }, Fill = secondary };
                    var slvR = new Polygon { Points = new PointCollection { new Point(88, 26), new Point(106, 64), new Point(94, 70), new Point(84, 46) }, Fill = secondary };
                    canvas.Children.Add(slvL);
                    canvas.Children.Add(slvR);

                    var body = new Rectangle { Width = 56, Height = 64, RadiusX = 8, RadiusY = 8, Fill = primary };
                    Canvas.SetLeft(body, 32); Canvas.SetTop(body, 26);
                    canvas.Children.Add(body);

                    var placket = new Rectangle { Width = 6, Height = 64, Fill = white };
                    Canvas.SetLeft(placket, 57); Canvas.SetTop(placket, 26);
                    canvas.Children.Add(placket);

                    var colL = new Polygon { Points = new PointCollection { new Point(46, 22), new Point(60, 34), new Point(48, 38) }, Fill = white };
                    var colR = new Polygon { Points = new PointCollection { new Point(74, 22), new Point(60, 34), new Point(72, 38) }, Fill = white };
                    canvas.Children.Add(colL);
                    canvas.Children.Add(colR);
                    break;
                }

                default:
                {
                    var dome = new Ellipse { Width = 68, Height = 48, Fill = primary };
                    Canvas.SetLeft(dome, 26); Canvas.SetTop(dome, 32);
                    canvas.Children.Add(dome);

                    var brim = new Rectangle { Width = 78, Height = 14, RadiusX = 7, RadiusY = 7, Fill = secondary };
                    Canvas.SetLeft(brim, 24); Canvas.SetTop(brim, 64);
                    canvas.Children.Add(brim);

                    var topBtn = new Ellipse { Width = 10, Height = 6, Fill = secondary };
                    Canvas.SetLeft(topBtn, 55); Canvas.SetTop(topBtn, 29);
                    canvas.Children.Add(topBtn);

                    var badge = new Ellipse { Width = 18, Height = 18, Fill = white };
                    Canvas.SetLeft(badge, 51); Canvas.SetTop(badge, 43);
                    canvas.Children.Add(badge);
                    break;
                }
            }

            return canvas;
        }

        public static async System.Threading.Tasks.Task ShowProductQuickViewAsync(
            XamlRoot xamlRoot,
            ProductItem product,
            Action<ProductItem>? onAddedToCart = null)
        {
            string selectedSize = product.Sizes.FirstOrDefault() ?? "M";
            string selectedColor = product.Colors.FirstOrDefault()?.Name ?? "Hồng Pastel";
            int quantity = 1;

            var dialogContent = new Grid { Width = 490, ColumnSpacing = 20 };
            dialogContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            dialogContent.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var previewBorder = new Border
            {
                Height = 220,
                CornerRadius = new CornerRadius(18),
                Background = BrushFromHex(product.StudioBgHex),
                BorderBrush = (Brush)Application.Current.Resources["Glass3DBorderBrush"],
                BorderThickness = new Thickness(1.2, 1.2, 1.2, 3),
                Child = BuildGarmentIllustration(product)
            };
            Grid.SetColumn(previewBorder, 0);
            dialogContent.Children.Add(previewBorder);

            var detailsStack = new StackPanel { Spacing = 10 };
            detailsStack.Children.Add(new TextBlock
            {
                Text = product.CategoryName.ToUpperInvariant(),
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = BrushFromHex("#7C82A1")
            });
            detailsStack.Children.Add(new TextBlock
            {
                Text = product.Name,
                FontSize = 17,
                FontWeight = FontWeights.ExtraBold,
                Foreground = BrushFromHex("#181826"),
                TextWrapping = TextWrapping.Wrap
            });
            detailsStack.Children.Add(new TextBlock
            {
                Text = product.PriceFormatted,
                FontSize = 18,
                FontWeight = FontWeights.ExtraBold,
                Foreground = BrushFromHex("#D81B60")
            });

            var sizeCombo = new ComboBox
            {
                Header = "Size:",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemsSource = product.Sizes,
                SelectedIndex = 0
            };
            sizeCombo.SelectionChanged += (s, e) =>
            {
                if (sizeCombo.SelectedItem is string sz) selectedSize = sz;
            };
            detailsStack.Children.Add(sizeCombo);

            var colorNames = product.Colors.Select(c => c.Name).ToList();
            if (colorNames.Count > 0)
            {
                var colorCombo = new ComboBox
                {
                    Header = "Màu sắc:",
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    ItemsSource = colorNames,
                    SelectedIndex = 0
                };
                colorCombo.SelectionChanged += (s, e) =>
                {
                    if (colorCombo.SelectedItem is string cl) selectedColor = cl;
                };
                detailsStack.Children.Add(colorCombo);
            }

            Grid.SetColumn(detailsStack, 1);
            dialogContent.Children.Add(detailsStack);

            var dialog = new ContentDialog
            {
                XamlRoot = xamlRoot,
                Title = "Tùy chọn sản phẩm",
                Content = dialogContent,
                PrimaryButtonText = "Thêm vào giỏ",
                CloseButtonText = "Đóng",
                DefaultButton = ContentDialogButton.Primary
            };

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                StoreCatalogService.AddToCart(product, selectedSize, selectedColor, quantity);
                onAddedToCart?.Invoke(product);
            }
        }   

        private static string? GetSupabaseProjectRef()
        {
            string? user = AppConfig.Get("DB_USER");
            if (!string.IsNullOrWhiteSpace(user) && user.Contains('.'))
            {
                return user.Substring(user.IndexOf('.') + 1).Trim();
            }

            string? connStr = AppConfig.Get("CATSTUME_DB");
            if (!string.IsNullOrWhiteSpace(connStr))
            {
                var match = System.Text.RegularExpressions.Regex.Match(connStr, @"Username=postgres\.([^;]+)");
                if (match.Success) return match.Groups[1].Value.Trim();
            }

            return null;
        }
    }
}
