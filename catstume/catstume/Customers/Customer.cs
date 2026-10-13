using System;
 
namespace catstume.Customers
{
    public class Customer
    {
        public int CustomerId { get; set; }
        public string FullName { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public string Address { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; } = true;
 
        // Dùng để hiển thị trên DataGrid
        public string StatusText => IsActive ? "Đang hoạt động" : "Ngưng";
    }
}