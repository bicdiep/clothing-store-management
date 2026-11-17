namespace catstume.Core.DTOs.Inventory
{
    public class AdjustStockRequest
    {
        public int VariantId { get; set; }
        public int TargetStock { get; set; }
        public string? Note { get; set; }
    }
}
