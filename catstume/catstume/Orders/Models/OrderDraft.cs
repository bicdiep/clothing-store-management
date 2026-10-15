using System.Collections.Generic;
using System.Linq;

namespace catstume.Orders.Models
{
    /// <summary>
    /// Đơn đang soạn. Lớp thuần: không biết gì về giao diện hay database,
    /// T5 sẽ dùng lại để kiểm tra và lưu.
    /// </summary>
    public class OrderDraft
    {
        private readonly List<OrderLine> _lines = new List<OrderLine>();

        public int? CustomerId { get; set; }
        public string PaymentMethod { get; set; }
        public string Note { get; set; }

        public IReadOnlyList<OrderLine> Lines { get { return _lines; } }

        public decimal Total { get { return _lines.Sum(l => l.LineTotal); } }

        /// <summary>Thêm biến thể. Trả về null nếu OK, hoặc thông báo lỗi.</summary>
        public string AddVariant(VariantInfo v)
        {
            if (v == null) return "Biến thể không hợp lệ.";
            if (!v.IsActive) return "Sản phẩm này đã ngưng bán.";
            if (v.Stock <= 0) return "Sản phẩm này đã hết hàng.";

            var line = _lines.FirstOrDefault(l => l.VariantId == v.Id);
            if (line != null)
            {
                line.Quantity += 1;   // thêm trùng thì tăng số lượng
            }
            else
            {
                _lines.Add(new OrderLine
                {
                    VariantId = v.Id,
                    ProductName = v.ProductName,
                    Size = v.Size,
                    Color = v.Color,
                    UnitPrice = v.Price,
                    Quantity = 1,
                    AvailableStock = v.Stock,
                    ImageUrl = v.ImageUrl
                });
            }
            return null;
        }

        public bool SetQuantity(int variantId, int quantity)
        {
            if (quantity <= 0) return false;
            var line = _lines.FirstOrDefault(l => l.VariantId == variantId);
            if (line == null) return false;
            line.Quantity = quantity;
            return true;
        }

        public void RemoveLine(int variantId)
        {
            _lines.RemoveAll(l => l.VariantId == variantId);
        }

        /// <summary>Kiểm tra hợp lệ đơn hàng cho T5. Trả về null nếu hợp lệ, hoặc câu thông báo lỗi.</summary>
        public string Validate()
        {
            // 1. Chặn đơn rỗng
            if (_lines.Count == 0) return "Đơn hàng chưa có sản phẩm nào.";

            // 2. Chặn số lượng <= 0
            if (_lines.Any(l => l.Quantity <= 0)) return "Số lượng sản phẩm phải lớn hơn 0.";

            // 3. Chặn cứng vượt tồn kho khả dụng
            var overStockItem = _lines.FirstOrDefault(l => l.Quantity > l.AvailableStock);
            if (overStockItem != null)
            {
                return $"Sản phẩm '{overStockItem.ProductName}' ({overStockItem.Size} - {overStockItem.Color}) " +
                       $"chỉ còn tồn {overStockItem.AvailableStock}, không đủ để bán {overStockItem.Quantity}.";
            }

            return null;
        }
    }
}
