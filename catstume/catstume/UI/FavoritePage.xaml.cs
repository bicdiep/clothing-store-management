using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using catstume.Core;
using catstume.Shared;

namespace catstume.UI
{
    public sealed partial class FavoritePage : Page
    {
        public FavoritePage()
        {
            InitializeComponent();
            Loaded += FavoritePage_Loaded;
            Unloaded += FavoritePage_Unloaded;
        }

        private void FavoritePage_Loaded(object sender, RoutedEventArgs e)
        {
            StoreCatalogService.StateChanged += OnStateChanged;

            ProductCardFactory.AttachGlassElevation(FavoriteHeaderGlass, 18f);
            ProductCardFactory.AttachGlassElevation(EmptyFavoriteCard, 16f);
            ProductCardFactory.AttachTactilePress(AddAllFavBtn, 3.6, 10f);
            ProductCardFactory.AttachTactilePress(BackHomeFavBtn, 3.6, 10f);

            RenderFavorites();
        }

        private void FavoritePage_Unloaded(object sender, RoutedEventArgs e)
        {
            StoreCatalogService.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged()
        {
            DispatcherQueue.TryEnqueue(RenderFavorites);
        }

        private void RenderFavorites()
        {
            FavoriteProductsWrapPanel.Children.Clear();
            var favs = StoreCatalogService.Products.Where(p => p.IsFavorite).ToList();

            FavoriteSubheaderText.Text = $"{favs.Count} SP";

            if (favs.Count == 0)
            {
                EmptyFavoriteCard.Visibility = Visibility.Visible;
                return;
            }

            EmptyFavoriteCard.Visibility = Visibility.Collapsed;
            foreach (var p in favs)
            {
                FavoriteProductsWrapPanel.Children.Add(
                    ProductCardFactory.CreateProductCard(p, null, _ => RenderFavorites()));
            }
        }

        private void AddAllFavoritesToCart_Click(object sender, RoutedEventArgs e)
        {
            var favs = StoreCatalogService.Products.Where(p => p.IsFavorite).ToList();
            foreach (var p in favs)
            {
                StoreCatalogService.AddToCart(p);
            }
            MainWindow.Current?.ToggleCartDrawer(true);
        }

        private void BackToHome_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Current?.NavigateToTag("Home");
        }
    }
}
