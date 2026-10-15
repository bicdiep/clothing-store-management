namespace catstume.Orders.Models
{
    public class CustomerInfo
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }

        // ComboBox hiển thị bằng ToString()
        public override string ToString() { return FullName + " - " + Phone; }
    }
}
