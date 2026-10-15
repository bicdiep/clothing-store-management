namespace catstume.Orders.Models
{
    public class OrderLine
    {
        public int VariantId { get; set; }
        public string ProductName { get; set; }   // chỉ để hiển thị
        public string Size { get; set; }          // chỉ để hiển thị
        public string Color { get; set; }         // chỉ để hiển thị
        public decimal UnitPrice { get; set; }    // giá chụp lúc thêm -> order_items.unit_price
        public int Quantity { get; set; }
        public int AvailableStock { get; set; }   // tồn lúc thêm, để cảnh báo trên UI
        public string? ImageUrl { get; set; }

        // Luôn tính ra, không cho nhập tay
        public decimal LineTotal { get { return UnitPrice * Quantity; } }
        public bool IsOverStock { get { return Quantity > AvailableStock; } }
    }
}
