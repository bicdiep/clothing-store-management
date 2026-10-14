using System;
using System.Collections.Generic;
using Npgsql;
using catstume.Core;

namespace catstume.Customers
{
    /// <summary>
    /// Truy cập bảng customers. Chỉ làm việc với DB, không kiểm tra nghiệp vụ.
    /// Giả định cột: customer_id, full_name, phone, email, address, created_at, is_active
    /// </summary>
    public class CustomerRepository
    {
        // Dùng lớp kết nối chung của Thư (Core/Database.cs), đọc cấu hình từ file .env
        private static NpgsqlConnection CreateConnection() => Database.CreateConnection();

        private const string SelectColumns =
            "customer_id, full_name, phone, email, address, created_at, is_active";

        private static Customer Map(NpgsqlDataReader r) => new Customer
        {
            CustomerId = r.GetInt32(0),
            FullName = r.GetString(1),
            Phone = r.GetString(2),
            Email = r.IsDBNull(3) ? "" : r.GetString(3),
            Address = r.IsDBNull(4) ? "" : r.GetString(4),
            CreatedAt = r.GetDateTime(5),
            IsActive = r.GetBoolean(6)
        };

        public List<Customer> GetAll()
        {
            var list = new List<Customer>();
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                $"SELECT {SelectColumns} FROM customers ORDER BY customer_id DESC", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public Customer GetById(int id)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                $"SELECT {SelectColumns} FROM customers WHERE customer_id = @id", conn);
            cmd.Parameters.AddWithValue("id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        /// <summary>
        /// Tìm khách đang hoạt động theo tên (không phân biệt hoa thường) hoặc SĐT.
        /// Dùng cho màn hình Tạo đơn hàng.
        /// </summary>
        public List<Customer> SearchActive(string keyword, int limit)
        {
            // Escape ký tự đặc biệt của LIKE để người dùng gõ "%" hay "_" không bị hiểu sai
            string pattern = "%" + keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

            var list = new List<Customer>();
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                $@"SELECT {SelectColumns} FROM customers
                   WHERE is_active = TRUE
                     AND (full_name ILIKE @kw OR phone LIKE @kw)
                   ORDER BY full_name
                   LIMIT @limit", conn);
            cmd.Parameters.AddWithValue("kw", pattern);
            cmd.Parameters.AddWithValue("limit", limit);
            using var r = cmd.ExecuteReader();
            while (r.Read()) list.Add(Map(r));
            return list;
        }

        public int Insert(Customer c)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                @"INSERT INTO customers (full_name, phone, email, address, is_active)
                  VALUES (@name, @phone, @email, @address, @active)
                  RETURNING customer_id", conn);
            AddFields(cmd, c);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public void Update(Customer c)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                @"UPDATE customers
                  SET full_name = @name, phone = @phone, email = @email,
                      address = @address, is_active = @active
                  WHERE customer_id = @id", conn);
            AddFields(cmd, c);
            cmd.Parameters.AddWithValue("id", c.CustomerId);
            cmd.ExecuteNonQuery();
        }

        public bool HasOrders(int customerId)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                "SELECT EXISTS (SELECT 1 FROM orders WHERE customer_id = @id)", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            return (bool)cmd.ExecuteScalar();
        }

        public void Delete(int customerId)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                "DELETE FROM customers WHERE customer_id = @id", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            cmd.ExecuteNonQuery();
        }

        public void Deactivate(int customerId)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new NpgsqlCommand(
                "UPDATE customers SET is_active = FALSE WHERE customer_id = @id", conn);
            cmd.Parameters.AddWithValue("id", customerId);
            cmd.ExecuteNonQuery();
        }

        private static void AddFields(NpgsqlCommand cmd, Customer c)
        {
            cmd.Parameters.AddWithValue("name", c.FullName);
            cmd.Parameters.AddWithValue("phone", c.Phone);
            // Email/địa chỉ rỗng thì lưu NULL
            cmd.Parameters.AddWithValue("email",
                string.IsNullOrEmpty(c.Email) ? (object)DBNull.Value : c.Email);
            cmd.Parameters.AddWithValue("address",
                string.IsNullOrEmpty(c.Address) ? (object)DBNull.Value : c.Address);
            cmd.Parameters.AddWithValue("active", c.IsActive);
        }
    }
}