using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Npgsql;

namespace catstume.Core
{
    public sealed class CategoryItem
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string IconSvg { get; set; } = string.Empty;
        public string Glyph { get; set; } = "\uE8FD";
        public int ProductCount { get; set; }
    }

    public sealed class ProductColorOption
    {
        public string Name { get; set; } = string.Empty;
        public string Hex { get; set; } = "#F43F5E";
    }

    public sealed class ProductItem
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = "Catstume";
        public string StyleTag { get; set; } = "Unisex";
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public string? ImageUrl { get; set; }
        public string IllustrationType { get; set; } = "Hoodie";
        public string StudioBgHex { get; set; } = "#FFF0F5";
        public string GarmentPrimaryHex { get; set; } = "#F43F5E";
        public string GarmentSecondaryHex { get; set; } = "#FDA4AF";
        public string GarmentAccentHex { get; set; } = "#FFFFFF";
        public string? BadgeText { get; set; }
        public string BadgeKind { get; set; } = "None"; // Sale, New, Hot, Best
        public double Rating { get; set; } = 4.9;
        public int SoldCount { get; set; } = 120;
        public int StockQty { get; set; } = 45;
        public bool IsFavorite { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsNewArrival { get; set; }
        public List<string> Sizes { get; set; } = new() { "S", "M", "L", "XL" };
        public List<ProductColorOption> Colors { get; set; } = new();

        public bool HasDiscount => OriginalPrice.HasValue && OriginalPrice.Value > Price;
        public string PriceFormatted => FormatVnd(Price);
        public string OriginalPriceFormatted => OriginalPrice.HasValue ? FormatVnd(OriginalPrice.Value) : string.Empty;
        public string MetaSubtitle => $"{CategoryName} · {StyleTag}";
        public string RatingSummary => $"★ {Rating:0.0} ({SoldCount})";

        public static string FormatVnd(decimal amount)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:N0}đ", amount).Replace(",", ".");
        }
    }

    public sealed class CartItem
    {
        public ProductItem Product { get; set; } = null!;
        public string SelectedSize { get; set; } = "M";
        public string SelectedColor { get; set; } = "Hồng Pastel";
        public int Quantity { get; set; } = 1;
        public decimal Subtotal => Product.Price * Quantity;
        public string SubtotalFormatted => ProductItem.FormatVnd(Subtotal);
    }

    public sealed class VoucherItem
    {
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string ConditionText { get; set; } = string.Empty;
        public string BadgeText { get; set; } = string.Empty;
        public decimal DiscountValue { get; set; }
        public decimal MinOrderValue { get; set; }
        public string AccentHex { get; set; } = "#E11D48";
        public string SoftBgHex { get; set; } = "#FFF0F5";
        public bool IsSaved { get; set; }
    }

    public sealed class OrderRecord
    {
        public int OrderId { get; set; }
        public string OrderCode => $"#CAT-{OrderId:D4}";
        public string CustomerName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = "Completed";
        public string PaymentMethod { get; set; } = "Transfer";
        public decimal TotalAmount { get; set; }
        public string ItemsSummary { get; set; } = string.Empty;
        public int ItemCount { get; set; } = 1;

        public string OrderDateFormatted => OrderDate.ToString("dd/MM/yyyy HH:mm");
        public string TotalFormatted => ProductItem.FormatVnd(TotalAmount);

        public string StatusVietnamese => Status switch
        {
            "Pending" => "Chờ xác nhận",
            "Confirmed" => "Đã xác nhận",
            "Shipping" => "Đang giao hàng",
            "Completed" => "Hoàn thành",
            "Cancelled" => "Đã hủy",
            _ => Status
        };

        public string PaymentVietnamese => PaymentMethod switch
        {
            "Cash" => "Tiền mặt (COD)",
            "Transfer" => "Chuyển khoản QR",
            "Card" => "Thẻ ngân hàng",
            _ => PaymentMethod
        };
    }

    /// <summary>
    /// Quản lý dữ liệu sản phẩm, danh mục, yêu thích, giỏ hàng, voucher và đơn hàng.
    /// Tự động đồng bộ từ Database nếu được cấu hình, hoặc sử dụng bộ dữ liệu chuẩn từ seed.sql.
    /// </summary>
    public static class StoreCatalogService
    {
        private static readonly List<CategoryItem> _categories = new();
        private static readonly List<ProductItem> _products = new();
        private static readonly List<CartItem> _cart = new();
        private static readonly List<VoucherItem> _vouchers = new();
        private static readonly List<OrderRecord> _orders = new();
        private static bool _initialized;

        public static string? AppliedVoucherCode { get; private set; } = "CATSTUME50";
        public static string CurrentSearchQuery { get; set; } = string.Empty;
        public static string CurrentCategoryCode { get; set; } = "all";

        public static event Action? StateChanged;

        public static IReadOnlyList<CategoryItem> Categories
        {
            get { EnsureInitialized(); return _categories; }
        }

        public static IReadOnlyList<ProductItem> Products
        {
            get { EnsureInitialized(); return _products; }
        }

        public static IReadOnlyList<CartItem> CartItems
        {
            get { EnsureInitialized(); return _cart; }
        }

        public static IReadOnlyList<VoucherItem> Vouchers
        {
            get { EnsureInitialized(); return _vouchers; }
        }

        public static IReadOnlyList<OrderRecord> Orders
        {
            get { EnsureInitialized(); return _orders; }
        }

        public static int TotalCartCount
        {
            get { EnsureInitialized(); return _cart.Sum(i => i.Quantity); }
        }

        public static int TotalFavoriteCount
        {
            get { EnsureInitialized(); return _products.Count(p => p.IsFavorite); }
        }

        public static decimal CartSubtotal
        {
            get { EnsureInitialized(); return _cart.Sum(i => i.Subtotal); }
        }

        public static decimal CartDiscount
        {
            get
            {
                EnsureInitialized();
                if (string.IsNullOrEmpty(AppliedVoucherCode)) return 0m;
                var v = _vouchers.FirstOrDefault(x => x.Code.Equals(AppliedVoucherCode, StringComparison.OrdinalIgnoreCase));
                if (v == null || CartSubtotal < v.MinOrderValue) return 0m;
                return v.DiscountValue;
            }
        }

        public static decimal CartFinalTotal => Math.Max(0m, CartSubtotal - CartDiscount);

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            SeedCatalogData();
            _ = SyncFromDatabaseAsync();
        }

        public static void NotifyStateChanged()
        {
            StateChanged?.Invoke();
        }

        public static void ToggleFavorite(int productId)
        {
            EnsureInitialized();
            var product = _products.FirstOrDefault(p => p.Id == productId);
            if (product != null)
            {
                product.IsFavorite = !product.IsFavorite;
                NotifyStateChanged();
            }
        }

        public static void AddToCart(ProductItem product, string? size = null, string? color = null, int quantity = 1)
        {
            EnsureInitialized();
            string chosenSize = size ?? product.Sizes.FirstOrDefault() ?? "M";
            string chosenColor = color ?? product.Colors.FirstOrDefault()?.Name ?? "Hồng Pastel";

            var existing = _cart.FirstOrDefault(c =>
                c.Product.Id == product.Id &&
                c.SelectedSize == chosenSize &&
                c.SelectedColor == chosenColor);

            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                _cart.Add(new CartItem
                {
                    Product = product,
                    SelectedSize = chosenSize,
                    SelectedColor = chosenColor,
                    Quantity = quantity
                });
            }

            NotifyStateChanged();
        }

        public static void UpdateCartQuantity(CartItem item, int delta)
        {
            EnsureInitialized();
            if (!_cart.Contains(item)) return;
            item.Quantity += delta;
            if (item.Quantity <= 0)
            {
                _cart.Remove(item);
            }
            NotifyStateChanged();
        }

        public static void ClearCart()
        {
            EnsureInitialized();
            _cart.Clear();
            NotifyStateChanged();
        }

        public static bool ApplyVoucher(string code)
        {
            EnsureInitialized();
            var voucher = _vouchers.FirstOrDefault(v => v.Code.Equals(code?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (voucher == null) return false;
            voucher.IsSaved = true;
            AppliedVoucherCode = voucher.Code;
            NotifyStateChanged();
            return true;
        }

        public static OrderRecord? CheckoutCart(string customerName, string paymentMethod)
        {
            EnsureInitialized();
            if (_cart.Count == 0) return null;

            int nextId = _orders.Count > 0 ? _orders.Max(o => o.OrderId) + 1 : 25;
            string summary = string.Join(", ", _cart.Select(c => $"{c.Product.Name} ({c.SelectedSize}) x{c.Quantity}"));
            int count = _cart.Sum(c => c.Quantity);
            decimal total = CartFinalTotal;

            var newOrder = new OrderRecord
            {
                OrderId = nextId,
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Nguyễn Minh Anh" : customerName,
                OrderDate = DateTime.Now,
                Status = "Pending",
                PaymentMethod = paymentMethod,
                TotalAmount = total,
                ItemsSummary = summary,
                ItemCount = count
            };

            _orders.Insert(0, newOrder);
            _cart.Clear();
            NotifyStateChanged();
            return newOrder;
        }

        public static async Task<bool> SyncFromDatabaseAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(AppConfig.Get("DB_HOST"))) return false;
                using var conn = Database.CreateConnection();
                await conn.OpenAsync();

                // 1. Đồng bộ danh mục từ bảng categories trong Supabase
                var dbCategories = new List<CategoryItem>();
                string catSql = @"
                    SELECT c.category_id, c.name, COALESCE(c.description, '') AS description, COUNT(p.product_id) AS product_count
                    FROM categories c
                    LEFT JOIN products p ON c.category_id = p.category_id AND (p.status = 'Active' OR p.status IS NULL)
                    WHERE c.is_active = true
                    GROUP BY c.category_id, c.name, c.description
                    ORDER BY c.category_id ASC";

                using (var cmd = new NpgsqlCommand(catSql, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int id = reader.GetInt32(0);
                        string name = reader.GetString(1);
                        string desc = reader.GetString(2);
                        int count = Convert.ToInt32(reader.GetInt64(3));

                        dbCategories.Add(new CategoryItem
                        {
                            Id = id,
                            Code = id.ToString(),
                            Name = name,
                            Subtitle = string.IsNullOrWhiteSpace(desc) ? $"{count} sản phẩm" : desc,
                            IconSvg = ResolveCategoryIcon(name),
                            ProductCount = count
                        });
                    }
                }

                if (dbCategories.Count == 0) return false;

                // 2. Đồng bộ sản phẩm từ bảng products trong Supabase
                string prodSql = @"
                    SELECT p.product_id, p.category_id, c.name AS category_name, p.name,
                           COALESCE(p.brand, 'Catstume') AS brand,
                           COALESCE(p.description, '') AS description,
                           p.price, p.image_url, p.status,
                           COALESCE(SUM(pv.stock_qty), 0) AS total_stock
                    FROM products p
                    JOIN categories c ON c.category_id = p.category_id
                    LEFT JOIN product_variants pv ON pv.product_id = p.product_id
                    WHERE (p.status = 'Active' OR p.status IS NULL) AND c.is_active = true
                    GROUP BY p.product_id, p.category_id, c.name, p.name, p.brand, p.description, p.price, p.image_url, p.status
                    ORDER BY p.product_id ASC";

                var dbProducts = new List<ProductItem>();
                using (var cmd = new NpgsqlCommand(prodSql, conn))
                using (var reader = await cmd.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        int pId = reader.GetInt32(0);
                        int cId = reader.GetInt32(1);
                        string cName = reader.GetString(2);
                        string pName = reader.GetString(3);
                        string brand = reader.GetString(4);
                        string desc = reader.GetString(5);
                        decimal price = reader.GetDecimal(6);
                        string? img = reader.IsDBNull(7) ? null : reader.GetString(7);
                        int stock = Convert.ToInt32(reader.GetInt64(9));

                        dbProducts.Add(new ProductItem
                        {
                            Id = pId,
                            CategoryId = cId,
                            CategoryCode = cId.ToString(),
                            CategoryName = cName,
                            Name = pName,
                            Brand = brand,
                            Description = desc,
                            Price = price,
                            ImageUrl = img,
                            StockQty = stock,
                            IllustrationType = ResolveIllustrationType(cName, pName),
                            BadgeText = stock <= 5 && stock > 0 ? "Sắp hết" : null,
                            BadgeKind = stock <= 5 && stock > 0 ? "Sale" : "None"
                        });
                    }
                }

                // 3. Lấy biến thể size & màu từ bảng product_variants
                try
                {
                    string varSql = "SELECT pv.product_id, pv.size, pv.color FROM product_variants pv ORDER BY pv.variant_id ASC";
                    using var cmdVar = new NpgsqlCommand(varSql, conn);
                    using var readerVar = await cmdVar.ExecuteReaderAsync();
                    var prodDict = dbProducts.ToDictionary(p => p.Id);
                    while (await readerVar.ReadAsync())
                    {
                        int pId = readerVar.GetInt32(0);
                        string size = readerVar.GetString(1);
                        string color = readerVar.GetString(2);
                        if (prodDict.TryGetValue(pId, out var prod))
                        {
                            if (!prod.Sizes.Contains(size)) prod.Sizes.Add(size);
                            if (!prod.Colors.Any(col => col.Name == color))
                            {
                                prod.Colors.Add(new ProductColorOption
                                {
                                    Name = color,
                                    Hex = ResolveColorHex(color)
                                });
                            }
                        }
                    }
                }
                catch
                {
                    // Giữ kích thước mặc định nếu bảng variants chưa query được
                }

                int totalProdCount = dbProducts.Count;
                var allCat = new CategoryItem
                {
                    Id = 0,
                    Code = "all",
                    Name = "Tất cả",
                    Subtitle = $"{totalProdCount} thiết kế",
                    IconSvg = "ms-appx:///Assets/Icons/category.svg",
                    ProductCount = totalProdCount
                };

                _categories.Clear();
                _categories.Add(allCat);
                _categories.AddRange(dbCategories);

                _products.Clear();
                _products.AddRange(dbProducts);

                NotifyStateChanged();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[StoreCatalogService] Supabase sync fallback: {ex.Message}");
                return false;
            }
        }

        public static string ResolveCategoryIcon(string name)
        {
            string lower = name.ToLowerInvariant();
            if (lower.Contains("thun") || lower.Contains("polo") || lower.Contains("tee")) return "ms-appx:///Assets/Icons/tshirt.svg";
            if (lower.Contains("sơ mi") || lower.Contains("so mi") || lower.Contains("shirt")) return "ms-appx:///Assets/Icons/shirt.svg";
            if (lower.Contains("khoác") || lower.Contains("khoac") || lower.Contains("jacket") || lower.Contains("bomber") || lower.Contains("len") || lower.Contains("hoodie")) return "ms-appx:///Assets/Icons/jacket.svg";
            if (lower.Contains("váy") || lower.Contains("vay") || lower.Contains("đầm") || lower.Contains("dam") || lower.Contains("dress")) return "ms-appx:///Assets/Icons/dress.svg";
            if (lower.Contains("quần") || lower.Contains("quan") || lower.Contains("jean") || lower.Contains("short") || lower.Contains("tây")) return "ms-appx:///Assets/Icons/pants.svg";
            if (lower.Contains("phụ kiện") || lower.Contains("phu kien") || lower.Contains("mũ") || lower.Contains("nón") || lower.Contains("túi") || lower.Contains("accessory")) return "ms-appx:///Assets/Icons/accessory.svg";
            return "ms-appx:///Assets/Icons/category.svg";
        }

        public static string ResolveIllustrationType(string categoryName, string productName)
        {
            string lower = (categoryName + " " + productName).ToLowerInvariant();
            if (lower.Contains("hoodie")) return "Hoodie";
            if (lower.Contains("bomber") || lower.Contains("khoác")) return "Bomber";
            if (lower.Contains("sơ mi") || lower.Contains("so mi") || lower.Contains("linen") || lower.Contains("oxford")) return "LinenShirt";
            if (lower.Contains("babydoll") || lower.Contains("đầm") || lower.Contains("dam")) return "BabydollDress";
            if (lower.Contains("chân váy") || lower.Contains("váy")) return "Skirt";
            if (lower.Contains("jeans") || lower.Contains("jean") || lower.Contains("cargo") || lower.Contains("quần")) return "CargoPants";
            if (lower.Contains("túi") || lower.Contains("mũ") || lower.Contains("phụ kiện")) return "BowAccessory";
            if (lower.Contains("thun") || lower.Contains("tee") || lower.Contains("polo")) return "LuckyCatTee";
            return "Hoodie";
        }

        public static string ResolveColorHex(string colorName)
        {
            string lower = colorName.ToLowerInvariant();
            if (lower.Contains("đen") || lower.Contains("black")) return "#1E293B";
            if (lower.Contains("trắng") || lower.Contains("white")) return "#F8FAFC";
            if (lower.Contains("xám") || lower.Contains("grey") || lower.Contains("gray")) return "#94A3B8";
            if (lower.Contains("hồng") || lower.Contains("pink")) return "#F43F6E";
            if (lower.Contains("xanh dương") || lower.Contains("blue")) return "#38BDF8";
            if (lower.Contains("xanh navy") || lower.Contains("navy")) return "#1E3A8A";
            if (lower.Contains("be") || lower.Contains("kem") || lower.Contains("beige")) return "#E6CCB2";
            return "#F43F6E";
        }

        private static void SeedCatalogData()
        {
            _categories.Clear();
            _products.Clear();
            _vouchers.Clear();
            _orders.Clear();
            _cart.Clear();

            // 1. Categories (matching seed.sql + Phụ kiện Catstume)
            _categories.AddRange(new[]
            {
                new CategoryItem { Id = 0, Code = "all", Name = "Tất cả", Subtitle = "16 thiết kế", IconSvg = "ms-appx:///Assets/Icons/category.svg", Glyph = "\uE8FD", ProductCount = 16 },
                new CategoryItem { Id = 6, Code = "jacket", Name = "Áo khoác", Subtitle = "Hoodie & Bomber", IconSvg = "ms-appx:///Assets/Icons/jacket.svg", Glyph = "\uE7C8", ProductCount = 4 },
                new CategoryItem { Id = 1, Code = "tshirt", Name = "Áo thun", Subtitle = "Basic & Oversize", IconSvg = "ms-appx:///Assets/Icons/tshirt.svg", Glyph = "\uE8D5", ProductCount = 3 },
                new CategoryItem { Id = 5, Code = "dress", Name = "Váy & Đầm", Subtitle = "Babydoll & Chân váy", IconSvg = "ms-appx:///Assets/Icons/dress.svg", Glyph = "\uE82D", ProductCount = 4 },
                new CategoryItem { Id = 2, Code = "shirt", Name = "Áo sơ mi", Subtitle = "Linen & Pastel", IconSvg = "ms-appx:///Assets/Icons/shirt.svg", Glyph = "\uE815", ProductCount = 2 },
                new CategoryItem { Id = 3, Code = "pants", Name = "Quần & Jean", Subtitle = "Cargo, Jean & Kaki", IconSvg = "ms-appx:///Assets/Icons/pants.svg", Glyph = "\uE88A", ProductCount = 2 },
                new CategoryItem { Id = 7, Code = "accessory", Name = "Phụ kiện", Subtitle = "Mũ & Túi nơ", IconSvg = "ms-appx:///Assets/Icons/accessory.svg", Glyph = "\uE719", ProductCount = 1 }
            });

            // 2. Products (combining HomePage signature products + seed.sql catalog)
            _products.AddRange(new[]
            {
                new ProductItem
                {
                    Id = 101,
                    CategoryId = 6,
                    CategoryCode = "jacket",
                    CategoryName = "Áo khoác",
                    Name = "Áo khoác Hoodie Catstume tai mèo",
                    Brand = "Catstume",
                    StyleTag = "Unisex · Form rộng",
                    Description = "Chất nỉ bông cotton 380gsm dày dặn, mềm mịn, mũ thêu tai mèo nổi 3D đặc trưng của Catstume.",
                    Price = 399000m,
                    OriginalPrice = 459000m,
                    IllustrationType = "Hoodie",
                    StudioBgHex = "#FFF0F5",
                    GarmentPrimaryHex = "#F43F6E",
                    GarmentSecondaryHex = "#FF94B8",
                    GarmentAccentHex = "#FFE4EC",
                    BadgeText = "Yêu thích",
                    BadgeKind = "Best",
                    Rating = 4.9,
                    SoldCount = 342,
                    StockQty = 75,
                    IsFavorite = true,
                    IsFeatured = true,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Hồng Raspberry", Hex = "#F43F6E" },
                        new() { Name = "Kem Sữa", Hex = "#FFF3E0" },
                        new() { Name = "Xám Khói", Hex = "#94A3B8" }
                    }
                },
                new ProductItem
                {
                    Id = 2,
                    CategoryId = 1,
                    CategoryCode = "tshirt",
                    CategoryName = "Áo thun",
                    Name = "Áo thun Oversize in hình Lucky Cat",
                    Brand = "Catstume",
                    StyleTag = "Oversize · Cotton 2 chiều",
                    Description = "Áo thun cotton 100% thấm hút thoáng mát, họa tiết mèo thần tài vẫy tay may mắn in lụa cao cấp.",
                    Price = 199000m,
                    OriginalPrice = 249000m,
                    ImageUrl = "images/ao-thun-oversize-in-hinh-meo.jpg",
                    IllustrationType = "LuckyCatTee",
                    StudioBgHex = "#F0F9FF",
                    GarmentPrimaryHex = "#38BDF8",
                    GarmentSecondaryHex = "#0284C7",
                    GarmentAccentHex = "#E0F2FE",
                    BadgeText = "-20%",
                    BadgeKind = "Sale",
                    Rating = 4.9,
                    SoldCount = 518,
                    StockQty = 62,
                    IsFavorite = true,
                    IsFeatured = true,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Xanh Sky", Hex = "#38BDF8" },
                        new() { Name = "Trắng Kem", Hex = "#F8FAFC" },
                        new() { Name = "Be Hạnh Nhân", Hex = "#E6CCB2" }
                    }
                },
                new ProductItem
                {
                    Id = 104,
                    CategoryId = 5,
                    CategoryCode = "dress",
                    CategoryName = "Váy & Đầm",
                    Name = "Váy Babydoll nơ lưng tiểu thư",
                    Brand = "Catstume",
                    StyleTag = "Nữ · Pastel Chic",
                    Description = "Thiết kế cổ vuông tay phồng nhẹ nhàng, điểm nhấn nơ bản to sau lưng giúp tôn dáng ngọt ngào.",
                    Price = 349000m,
                    OriginalPrice = null,
                    IllustrationType = "BabydollDress",
                    StudioBgHex = "#FFF2F7",
                    GarmentPrimaryHex = "#FF6B9D",
                    GarmentSecondaryHex = "#FFB3C6",
                    GarmentAccentHex = "#FFF0F5",
                    BadgeText = "MỚI",
                    BadgeKind = "New",
                    Rating = 5.0,
                    SoldCount = 215,
                    StockQty = 48,
                    IsFavorite = true,
                    IsFeatured = true,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Hồng Đào", Hex = "#FF6B9D" },
                        new() { Name = "Trắng Tinh", Hex = "#FFFFFF" },
                        new() { Name = "Xanh Pastel", Hex = "#BAE6FD" }
                    }
                },
                new ProductItem
                {
                    Id = 103,
                    CategoryId = 3,
                    CategoryCode = "pants",
                    CategoryName = "Quần & Jean",
                    Name = "Quần Cargo ống rộng túi hộp",
                    Brand = "Catstume",
                    StyleTag = "Unisex · Streetwear",
                    Description = "Form baggy năng động, cạp chun có dây rút thoải mái, dễ phối cùng áo thun oversize hoặc croptop.",
                    Price = 299000m,
                    OriginalPrice = 349000m,
                    IllustrationType = "CargoPants",
                    StudioBgHex = "#F5F0FF",
                    GarmentPrimaryHex = "#8B5CF6",
                    GarmentSecondaryHex = "#C4B5FD",
                    GarmentAccentHex = "#EDE9FE",
                    BadgeText = "-14%",
                    BadgeKind = "Sale",
                    Rating = 4.8,
                    SoldCount = 189,
                    StockQty = 64,
                    IsFavorite = false,
                    IsFeatured = true,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Tím Lavender", Hex = "#8B5CF6" },
                        new() { Name = "Be Kem", Hex = "#D6CCC2" },
                        new() { Name = "Đen", Hex = "#1E293B" }
                    }
                },
                new ProductItem
                {
                    Id = 19,
                    CategoryId = 2,
                    CategoryCode = "shirt",
                    CategoryName = "Áo sơ mi",
                    Name = "Sơ mi kẻ sọc Pastel thêu mèo",
                    Brand = "Canifa × Catstume",
                    StyleTag = "Nữ · Dạo phố",
                    Description = "Áo sơ mi form rộng kẻ sọc hồng - xanh pastel dịu mắt, chất cotton poplin ít nhăn.",
                    Price = 269000m,
                    OriginalPrice = null,
                    ImageUrl = "images/so-mi-ke-soc-nu.jpg",
                    IllustrationType = "Shirt",
                    StudioBgHex = "#F0F9FF",
                    GarmentPrimaryHex = "#60A5FA",
                    GarmentSecondaryHex = "#BFDBFE",
                    GarmentAccentHex = "#FFF0F5",
                    BadgeText = "MỚI",
                    BadgeKind = "New",
                    Rating = 4.8,
                    SoldCount = 146,
                    StockQty = 48,
                    IsFavorite = false,
                    IsFeatured = true,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Sọc Xanh Sky", Hex = "#60A5FA" },
                        new() { Name = "Sọc Hồng Phấn", Hex = "#FDA4AF" }
                    }
                },
                new ProductItem
                {
                    Id = 105,
                    CategoryId = 7,
                    CategoryCode = "accessory",
                    CategoryName = "Phụ kiện",
                    Name = "Mũ lưỡi trai thêu chữ Catstume",
                    Brand = "Catstume",
                    StyleTag = "Unisex · Freesize",
                    Description = "Mũ kaki cotton mềm mại, form chuẩn Hàn Quốc với logo Catstume thêu nổi tinh tế phía trước.",
                    Price = 149000m,
                    OriginalPrice = 179000m,
                    IllustrationType = "CapAccessory",
                    StudioBgHex = "#FFFBEB",
                    GarmentPrimaryHex = "#F59E0B",
                    GarmentSecondaryHex = "#FDE68A",
                    GarmentAccentHex = "#FEF3C7",
                    BadgeText = "HOT",
                    BadgeKind = "Hot",
                    Rating = 4.9,
                    SoldCount = 410,
                    StockQty = 55,
                    IsFavorite = false,
                    IsFeatured = true,
                    IsNewArrival = false,
                    Sizes = new() { "Freesize" },
                    Colors = new()
                    {
                        new() { Name = "Vàng Bơ", Hex = "#F59E0B" },
                        new() { Name = "Hồng Pastel", Hex = "#FDA4AF" },
                        new() { Name = "Xanh Baby", Hex = "#7DD3FC" }
                    }
                },
                new ProductItem
                {
                    Id = 18,
                    CategoryId = 5,
                    CategoryCode = "dress",
                    CategoryName = "Váy & Đầm",
                    Name = "Đầm suông cổ vuông Xanh Pastel",
                    Brand = "Catstume",
                    StyleTag = "Nữ · Thanh lịch",
                    Description = "Chất liệu thoải mái, form suông che khuyết điểm tốt, gam màu xanh mây pastel cực tôn da.",
                    Price = 419000m,
                    OriginalPrice = 479000m,
                    ImageUrl = "images/dam-suong-co-vuong.jpg",
                    IllustrationType = "FloralDress",
                    StudioBgHex = "#F0F9FF",
                    GarmentPrimaryHex = "#38BDF8",
                    GarmentSecondaryHex = "#BAE6FD",
                    GarmentAccentHex = "#FFFFFF",
                    BadgeText = "-12%",
                    BadgeKind = "Sale",
                    Rating = 4.9,
                    SoldCount = 178,
                    StockQty = 113,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Xanh Pastel", Hex = "#7DD3FC" },
                        new() { Name = "Trắng Kem", Hex = "#FFFFFF" }
                    }
                },
                new ProductItem
                {
                    Id = 190,
                    CategoryId = 5,
                    CategoryCode = "dress",
                    CategoryName = "Váy & Đầm",
                    Name = "Chân váy xếp ly Tennis kèm nơ",
                    Brand = "Catstume",
                    StyleTag = "Nữ · Preppy Kawaii",
                    Description = "Chân váy xếp ly cạp cao tôn dáng, có quần bảo hộ bên trong, dễ dàng mix cùng sơ mi hoặc hoodie.",
                    Price = 279000m,
                    OriginalPrice = null,
                    ImageUrl = "images/chan-vay-xep-ly.jpg",
                    IllustrationType = "PleatedSkirt",
                    StudioBgHex = "#FFF0F5",
                    GarmentPrimaryHex = "#FB7185",
                    GarmentSecondaryHex = "#FECDD3",
                    GarmentAccentHex = "#FFF1F2",
                    BadgeText = "Yêu thích",
                    BadgeKind = "Best",
                    Rating = 4.9,
                    SoldCount = 295,
                    StockQty = 54,
                    IsFavorite = false,
                    IsFeatured = true,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Hồng Phấn", Hex = "#FB7185" },
                        new() { Name = "Be Sữa", Hex = "#E6CCB2" },
                        new() { Name = "Đen", Hex = "#1E293B" }
                    }
                },
                new ProductItem
                {
                    Id = 10,
                    CategoryId = 3,
                    CategoryCode = "pants",
                    CategoryName = "Quần & Jean",
                    Name = "Quần Jean ống rộng cạp cao Nữ",
                    Brand = "Catstume",
                    StyleTag = "Nữ · Hack dáng",
                    Description = "Chất denim cotton mềm có độ đứng form chuẩn, ống suông rộng tạo hiệu ứng chân dài miên man.",
                    Price = 449000m,
                    OriginalPrice = 499000m,
                    ImageUrl = "images/quan-jean-ong-rong-nu.jpg",
                    IllustrationType = "Jeans",
                    StudioBgHex = "#F0F9FF",
                    GarmentPrimaryHex = "#0284C7",
                    GarmentSecondaryHex = "#7DD3FC",
                    GarmentAccentHex = "#E0F2FE",
                    BadgeText = "-10%",
                    BadgeKind = "Sale",
                    Rating = 4.8,
                    SoldCount = 264,
                    StockQty = 93,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Xanh Nhạt", Hex = "#7DD3FC" },
                        new() { Name = "Xanh Đậm", Hex = "#0369A1" }
                    }
                },
                new ProductItem
                {
                    Id = 1,
                    CategoryId = 1,
                    CategoryCode = "tshirt",
                    CategoryName = "Áo thun",
                    Name = "Áo thun Cotton Basic cổ tròn",
                    Brand = "Catstume",
                    StyleTag = "Unisex · Essential",
                    Description = "Chất liệu thoải mái, form đẹp, dễ phối đồ hằng ngày.",
                    Price = 149000m,
                    OriginalPrice = null,
                    ImageUrl = "images/ao-thun-cotton-basic-co-tron.jpg",
                    IllustrationType = "LuckyCatTee",
                    StudioBgHex = "#FFFDF5",
                    GarmentPrimaryHex = "#F43F5E",
                    GarmentSecondaryHex = "#FDA4AF",
                    GarmentAccentHex = "#FFFFFF",
                    BadgeText = null,
                    BadgeKind = "None",
                    Rating = 4.8,
                    SoldCount = 390,
                    StockQty = 92,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Trắng", Hex = "#FFFFFF" },
                        new() { Name = "Hồng Baby", Hex = "#FDA4AF" },
                        new() { Name = "Xám", Hex = "#94A3B8" }
                    }
                },
                new ProductItem
                {
                    Id = 6,
                    CategoryId = 2,
                    CategoryCode = "shirt",
                    CategoryName = "Áo sơ mi",
                    Name = "Sơ mi Linen tay ngắn thoáng mát",
                    Brand = "Routine",
                    StyleTag = "Unisex · Casual",
                    Description = "Vải linen tự nhiên thoáng khí, gam màu kem và xanh nhạt nhẹ nhàng cho ngày nắng.",
                    Price = 289000m,
                    OriginalPrice = null,
                    ImageUrl = "images/so-mi-linen-tay-ngan.jpg",
                    IllustrationType = "Shirt",
                    StudioBgHex = "#FFFBEB",
                    GarmentPrimaryHex = "#38BDF8",
                    GarmentSecondaryHex = "#BAE6FD",
                    GarmentAccentHex = "#FEF3C7",
                    BadgeText = "MỚI",
                    BadgeKind = "New",
                    Rating = 4.7,
                    SoldCount = 132,
                    StockQty = 148,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Be Tự Nhiên", Hex = "#E6CCB2" },
                        new() { Name = "Xanh Nhạt", Hex = "#BAE6FD" }
                    }
                },
                new ProductItem
                {
                    Id = 23,
                    CategoryId = 6,
                    CategoryCode = "jacket",
                    CategoryName = "Áo khoác",
                    Name = "Áo khoác Bomber Pastel phối tay",
                    Brand = "Routine × Catstume",
                    StyleTag = "Unisex · Varsity",
                    Description = "Áo khoác bomber thêu chữ nổi phong cách học đường, lớp lót lụa mềm thoáng.",
                    Price = 549000m,
                    OriginalPrice = 629000m,
                    ImageUrl = "images/ao-khoac-bomber.jpg",
                    IllustrationType = "BomberJacket",
                    StudioBgHex = "#F3EEFF",
                    GarmentPrimaryHex = "#7C4DFF",
                    GarmentSecondaryHex = "#B388FF",
                    GarmentAccentHex = "#FFFFFF",
                    BadgeText = "-13%",
                    BadgeKind = "Sale",
                    Rating = 4.9,
                    SoldCount = 165,
                    StockQty = 110,
                    IsFavorite = false,
                    IsFeatured = true,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Tím Pastel", Hex = "#7C4DFF" },
                        new() { Name = "Hồng Kem", Hex = "#F43F6E" }
                    }
                },
                new ProductItem
                {
                    Id = 20,
                    CategoryId = 5,
                    CategoryCode = "dress",
                    CategoryName = "Váy & Đầm",
                    Name = "Đầm hoa nhí dáng dài Vintage",
                    Brand = "Catstume",
                    StyleTag = "Nữ · Boho Cute",
                    Description = "Đầm voan tơ 2 lớp họa tiết hoa nhí pastel nhẹ nhàng, thắt eo tôn dáng.",
                    Price = 489000m,
                    OriginalPrice = null,
                    ImageUrl = "images/dam-hoa-nhi-dang-dai.jpg",
                    IllustrationType = "FloralDress",
                    StudioBgHex = "#FFF0F5",
                    GarmentPrimaryHex = "#F43F6E",
                    GarmentSecondaryHex = "#FFC2D4",
                    GarmentAccentHex = "#FFF9DB",
                    BadgeText = "MỚI",
                    BadgeKind = "New",
                    Rating = 4.9,
                    SoldCount = 142,
                    StockQty = 26,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Hoa Hồng Phấn", Hex = "#F43F6E" },
                        new() { Name = "Hoa Xanh Mây", Hex = "#38BDF8" }
                    }
                },
                new ProductItem
                {
                    Id = 4,
                    CategoryId = 1,
                    CategoryCode = "tshirt",
                    CategoryName = "Áo thun",
                    Name = "Áo Baby Tee tay dài viền nơ",
                    Brand = "Catstume",
                    StyleTag = "Nữ · Y2K Cute",
                    Description = "Chất thun gân co giãn 4 chiều ôm vừa vặn, đính nơ ruy băng xinh xắn trước ngực.",
                    Price = 179000m,
                    OriginalPrice = 219000m,
                    ImageUrl = "images/ao-thun-tay-dai-om-body.jpg",
                    IllustrationType = "LuckyCatTee",
                    StudioBgHex = "#FFF0F5",
                    GarmentPrimaryHex = "#EC4899",
                    GarmentSecondaryHex = "#FBCFE8",
                    GarmentAccentHex = "#FFFFFF",
                    BadgeText = "-18%",
                    BadgeKind = "Sale",
                    Rating = 4.8,
                    SoldCount = 230,
                    StockQty = 36,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L" },
                    Colors = new()
                    {
                        new() { Name = "Hồng Phấn", Hex = "#EC4899" },
                        new() { Name = "Đen", Hex = "#1E293B" }
                    }
                },
                new ProductItem
                {
                    Id = 21,
                    CategoryId = 6,
                    CategoryCode = "jacket",
                    CategoryName = "Áo khoác",
                    Name = "Áo khoác Denim thêu nơ Catstume",
                    Brand = "Levi's × Catstume",
                    StyleTag = "Nữ · Cropped",
                    Description = "Áo khoác jean wash xanh mây mềm mại, điểm xuyết họa tiết nơ thêu pastel độc quyền.",
                    Price = 649000m,
                    OriginalPrice = 799000m,
                    ImageUrl = "images/ao-khoac-jean.jpg",
                    IllustrationType = "BomberJacket",
                    StudioBgHex = "#F0F9FF",
                    GarmentPrimaryHex = "#0284C7",
                    GarmentSecondaryHex = "#38BDF8",
                    GarmentAccentHex = "#FFE4EC",
                    BadgeText = "-19%",
                    BadgeKind = "Sale",
                    Rating = 4.9,
                    SoldCount = 118,
                    StockQty = 21,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = false,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Xanh Denim", Hex = "#0284C7" }
                    }
                },
                new ProductItem
                {
                    Id = 24,
                    CategoryId = 6,
                    CategoryCode = "jacket",
                    CategoryName = "Áo khoác",
                    Name = "Áo khoác gió 2 lớp Pastel Cloud",
                    Brand = "Catstume",
                    StyleTag = "Unisex · Chống nắng & mưa nhẹ",
                    Description = "Vải dù trượt nước siêu nhẹ, phối màu hồng pastel và xanh da trời chuẩn nhận diện Catstume.",
                    Price = 499000m,
                    OriginalPrice = 649000m,
                    ImageUrl = "images/ao-khoac-gio-2-lop.jpg",
                    IllustrationType = "Hoodie",
                    StudioBgHex = "#F0F9FF",
                    GarmentPrimaryHex = "#38BDF8",
                    GarmentSecondaryHex = "#FDA4AF",
                    GarmentAccentHex = "#FFFFFF",
                    BadgeText = "-23%",
                    BadgeKind = "Sale",
                    Rating = 4.9,
                    SoldCount = 195,
                    StockQty = 48,
                    IsFavorite = false,
                    IsFeatured = false,
                    IsNewArrival = true,
                    Sizes = new() { "S", "M", "L", "XL" },
                    Colors = new()
                    {
                        new() { Name = "Hồng × Xanh Mây", Hex = "#38BDF8" },
                        new() { Name = "Trắng Kem", Hex = "#F8FAFC" }
                    }
                }
            });

            // 3. Initial Cart (3 items matching badge "3")
            _cart.Add(new CartItem { Product = _products[0], SelectedSize = "M", SelectedColor = "Hồng Raspberry", Quantity = 1 });
            _cart.Add(new CartItem { Product = _products[1], SelectedSize = "L", SelectedColor = "Xanh Sky", Quantity = 1 });
            _cart.Add(new CartItem { Product = _products[2], SelectedSize = "S", SelectedColor = "Hồng Đào", Quantity = 1 });

            // 4. Vouchers
            _vouchers.AddRange(new[]
            {
                new VoucherItem
                {
                    Code = "CATSTUME50",
                    Title = "Giảm 50.000đ",
                    Subtitle = "Ưu đãi thành viên mới Catstume Boutique",
                    ConditionText = "Áp dụng cho đơn hàng từ 299.000đ · HSD: 30/11/2026",
                    BadgeText = "ĐANG DÙNG",
                    DiscountValue = 50000m,
                    MinOrderValue = 299000m,
                    AccentHex = "#E11D48",
                    SoftBgHex = "#FFF0F5",
                    IsSaved = true
                },
                new VoucherItem
                {
                    Code = "CLOUD100K",
                    Title = "Giảm 100.000đ",
                    Subtitle = "Siêu sale Bộ sưu tập Pastel Cloud 2026",
                    ConditionText = "Áp dụng cho đơn hàng từ 699.000đ · HSD: 15/11/2026",
                    BadgeText = "HOT",
                    DiscountValue = 100000m,
                    MinOrderValue = 699000m,
                    AccentHex = "#0284C7",
                    SoftBgHex = "#F0F9FF",
                    IsSaved = true
                },
                new VoucherItem
                {
                    Code = "MEOW30K",
                    Title = "Giảm 30.000đ",
                    Subtitle = "Quà tặng từ Mèo Thần Tài Lucky Cat",
                    ConditionText = "Áp dụng cho mọi đơn từ 199.000đ · HSD: 31/12/2026",
                    BadgeText = "DỄ DÙNG",
                    DiscountValue = 30000m,
                    MinOrderValue = 199000m,
                    AccentHex = "#D97706",
                    SoftBgHex = "#FFFBEB",
                    IsSaved = false
                },
                new VoucherItem
                {
                    Code = "DRESS80K",
                    Title = "Giảm 80.000đ",
                    Subtitle = "Ưu đãi dòng sản phẩm Váy Babydoll & Đầm",
                    ConditionText = "Áp dụng cho đơn từ 499.000đ · HSD: 20/11/2026",
                    BadgeText = "MỚI",
                    DiscountValue = 80000m,
                    MinOrderValue = 499000m,
                    AccentHex = "#7C4DFF",
                    SoftBgHex = "#F3EEFF",
                    IsSaved = false
                }
            });

            // 5. Orders (matching seed.sql orders)
            _orders.AddRange(new[]
            {
                new OrderRecord
                {
                    OrderId = 25,
                    CustomerName = "Nguyễn Minh Anh",
                    OrderDate = new DateTime(2026, 10, 12, 16, 40, 0),
                    Status = "Shipping",
                    PaymentMethod = "Transfer",
                    TotalAmount = 747000m,
                    ItemsSummary = "Áo khoác Hoodie Catstume tai mèo (M) x1, Váy Babydoll nơ lưng (S) x1",
                    ItemCount = 2
                },
                new OrderRecord
                {
                    OrderId = 24,
                    CustomerName = "Trần Quốc Bảo",
                    OrderDate = new DateTime(2026, 10, 10, 9, 15, 0),
                    Status = "Confirmed",
                    PaymentMethod = "Card",
                    TotalAmount = 498000m,
                    ItemsSummary = "Áo thun Oversize in hình Lucky Cat (L) x2, Mũ lưỡi trai Catstume x1",
                    ItemCount = 3
                },
                new OrderRecord
                {
                    OrderId = 23,
                    CustomerName = "Nguyễn Minh Anh",
                    OrderDate = new DateTime(2026, 10, 3, 14, 35, 0),
                    Status = "Completed",
                    PaymentMethod = "Cash",
                    TotalAmount = 2096000m,
                    ItemsSummary = "Áo khoác gió 2 lớp Pastel Cloud (L) x2, Quần Cargo ống rộng (M) x2",
                    ItemCount = 4
                },
                new OrderRecord
                {
                    OrderId = 22,
                    CustomerName = "Ngô Khánh Linh",
                    OrderDate = new DateTime(2026, 9, 29, 19, 20, 0),
                    Status = "Pending",
                    PaymentMethod = "Transfer",
                    TotalAmount = 688000m,
                    ItemsSummary = "Đầm suông cổ vuông Xanh Pastel (S) x1, Sơ mi kẻ sọc Pastel (M) x1",
                    ItemCount = 2
                },
                new OrderRecord
                {
                    OrderId = 21,
                    CustomerName = "Huỳnh Mỹ Duyên",
                    OrderDate = new DateTime(2026, 9, 27, 12, 40, 0),
                    Status = "Completed",
                    PaymentMethod = "Card",
                    TotalAmount = 1047000m,
                    ItemsSummary = "Đầm hoa nhí dáng dài Vintage (M) x1, Áo khoác Bomber Pastel (M) x1",
                    ItemCount = 2
                }
            });
        }
    }
}
