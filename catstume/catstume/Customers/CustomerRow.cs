using Microsoft.UI.Xaml;

namespace catstume.Customers
{
    /// <summary>Dòng hiển thị trong danh sách: bọc Customer kèm STT và cờ "mới thêm" (chỉ dùng cho UI).</summary>
    public class CustomerRow
    {
        public CustomerRow(Customer customer, int stt, bool isNew)
        {
            Customer = customer;
            Stt = stt;
            IsNew = isNew;
        }

        public Customer Customer { get; }
        public int Stt { get; }
        public bool IsNew { get; }
        public string CodeText => "#" + Customer.CustomerId;
        public Visibility NewVisibility => IsNew ? Visibility.Visible : Visibility.Collapsed;
    }
}
