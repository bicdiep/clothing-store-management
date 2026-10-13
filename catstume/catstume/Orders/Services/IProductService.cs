using System.Collections.Generic;
using catstume.Orders.Models;

namespace catstume.Orders.Services
{
    /// <summary>Kiên cung cấp bản thật (K2).</summary>
    public interface IProductService
    {
        List<VariantInfo> SearchVariants(string keyword);
        VariantInfo? GetVariant(int variantId);
    }
}
