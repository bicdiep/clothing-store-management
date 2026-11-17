namespace catstume.Core.DTOs.Inventory
{
    public class ReceiveStockRequest
    {
        public int VariantId { get; set; }
        public int Quantity { get; set; }
        public string? Note { get; set; }
    }
}
