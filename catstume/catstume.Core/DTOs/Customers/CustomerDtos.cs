using System;

namespace catstume.Core.DTOs.Customers
{
    /// <summary>Khách hàng trả về cho Client.</summary>
    public class CustomerDto
    {
        public int CustomerId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Body của POST /api/customers.
    /// FullName/Phone để nullable để mọi trường hợp null/rỗng đi qua CustomerValidator của server
    /// (trả ProblemDetails tiếng Việt có detail), thay vì bị ModelState chặn bằng thông báo tiếng Anh.
    /// </summary>
    public class CreateCustomerRequest
    {
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Body của PUT /api/customers/{id}. FullName/Phone nullable: xem ghi chú ở CreateCustomerRequest.</summary>
    public class UpdateCustomerRequest
    {
        public string? FullName { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public bool IsActive { get; set; } = true;
    }

    /// <summary>Kết quả DELETE: xóa hẳn hay chỉ chuyển sang ngưng (soft delete).</summary>
    public class CustomerDeleteResultDto
    {
        /// <summary>true = đã xóa hẳn; false = khách đã có đơn nên chỉ chuyển sang ngưng.</summary>
        public bool Deleted { get; set; }
    }

    /// <summary>Một đơn hàng trong lịch sử mua của khách.</summary>
    public class CustomerOrderDto
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
        public string Note { get; set; } = string.Empty;
    }

    /// <summary>Tổng chi tiêu của khách (không tính đơn Cancelled).</summary>
    public class CustomerSpendingDto
    {
        public decimal TotalSpent { get; set; }
        public int ValidOrderCount { get; set; }
        public int CancelledOrderCount { get; set; }
        public DateTime? LastOrderDate { get; set; }
    }
}
