using System;
using System.Collections.Generic;

namespace catstume.Core.DTOs.Orders
{
    /// <summary>Một dòng trong danh sách đơn hàng.</summary>
    public class OrderSummaryDto
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
        public string? Note { get; set; }
        /// <summary>Id nhân viên lập đơn (null với dữ liệu cũ).</summary>
        public Guid? CreatedBy { get; set; }
        /// <summary>Họ tên nhân viên lập đơn, server lấy từ bảng users (null với dữ liệu cũ).</summary>
        public string? CreatedByName { get; set; }
        /// <summary>Tên đăng nhập của nhân viên lập đơn (null với dữ liệu cũ). Chỉ dùng nội bộ, không in lên hóa đơn.</summary>
        public string? CreatedByUsername { get; set; }
    }

    /// <summary>Một dòng sản phẩm trong chi tiết đơn.</summary>
    public class OrderLineDto
    {
        public string ProductName { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    /// <summary>Chi tiết một đơn: thông tin chung + các dòng sản phẩm.</summary>
    public class OrderDetailDto : OrderSummaryDto
    {
        public List<OrderLineDto> Lines { get; set; } = new();
    }

    /// <summary>Một dòng client gửi lên khi tạo đơn: chỉ mã biến thể và số lượng (giá do server tự lấy).</summary>
    public class CreateOrderLineRequest
    {
        public int VariantId { get; set; }
        public int Quantity { get; set; }
    }

    /// <summary>
    /// Body của POST /api/orders. Không có giá, tổng tiền hay người tạo:
    /// server tự lấy giá từ DB, tự tính tổng và lấy người tạo từ JWT (không tin dữ liệu client).
    /// </summary>
    public class CreateOrderRequest
    {
        public int? CustomerId { get; set; }
        /// <summary>Cash | Transfer | Card (mặc định Cash).</summary>
        public string? PaymentMethod { get; set; }
        public string? Note { get; set; }
        public List<CreateOrderLineRequest> Lines { get; set; } = new();
    }

    public class CreateOrderResponse
    {
        public int OrderId { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>Body của PUT /api/orders/{id}/status.</summary>
    public class UpdateOrderStatusRequest
    {
        public string? Status { get; set; }
    }

    /// <summary>Body của POST /api/orders/{id}/cancel.</summary>
    public class CancelOrderRequest
    {
        public string? Reason { get; set; }
    }
}
