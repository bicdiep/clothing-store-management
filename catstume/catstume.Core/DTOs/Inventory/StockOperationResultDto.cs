namespace catstume.Core.DTOs.Inventory
{
    public class StockOperationResultDto
    {
        public int VariantId { get; set; }
        public int NewStockQuantity { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
