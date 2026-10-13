using System;
using System.Collections.Generic;
using System.Linq;
using catstume.Orders.Models;
using catstume.Orders.Services;

namespace catstume.Orders.Mock
{
    public class MockProductService : IProductService
    {
        private readonly List<VariantInfo> _data = new List<VariantInfo>();

        public MockProductService()
        {
            var products = new[]
            {
                new { Name = "Áo thun basic",   Price = 150000m, Sizes = new[] { "S", "M", "L" },   Colors = new[] { "Đen", "Trắng" } },
                new { Name = "Áo sơ mi trắng",  Price = 280000m, Sizes = new[] { "M", "L", "XL" },  Colors = new[] { "Trắng" } },
                new { Name = "Quần jeans slim", Price = 400000m, Sizes = new[] { "29", "30", "31" }, Colors = new[] { "Xanh", "Đen" } },
                new { Name = "Váy hoa nhí",     Price = 320000m, Sizes = new[] { "S", "M" },        Colors = new[] { "Hồng", "Vàng" } }
            };

            int id = 1;
            foreach (var p in products)
                foreach (var s in p.Sizes)
                    foreach (var c in p.Colors)
                    {
                        _data.Add(new VariantInfo
                        {
                            Id = id,
                            ProductName = p.Name,
                            Size = s,
                            Color = c,
                            Price = p.Price,
                            Stock = (id * 7) % 15,        // có vài biến thể tồn = 0
                            IsActive = id % 11 != 0       // có vài biến thể ngưng bán
                        });
                        id++;
                    }
        }

        public List<VariantInfo> SearchVariants(string keyword)
        {
            keyword = (keyword ?? "").Trim();
            return _data.Where(v =>
                v.ProductName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                v.Size.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 ||
                v.Color.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        public VariantInfo GetVariant(int variantId)
        {
            return _data.FirstOrDefault(v => v.Id == variantId);
        }
    }
}
