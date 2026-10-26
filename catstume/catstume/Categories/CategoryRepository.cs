using System;
using System.Collections.Generic;
using Npgsql;
using catstume.Core;

namespace catstume.Categories
{
    /// <summary>
    /// Repository thao tác trực tiếp với bảng categories trong PostgreSQL (Supabase).
    /// Đáp ứng các yêu cầu D3-D4: Thêm, sửa, xóa, tìm kiếm, kiểm tra ràng buộc sản phẩm.
    /// </summary>
    public class CategoryRepository
    {
        private static NpgsqlConnection CreateConnection() => Database.CreateConnection();

        /// <summary>
        /// Lấy toàn bộ danh mục kèm số lượng sản phẩm liên kết.
        /// Hỗ trợ tìm kiếm theo từ khóa (tên danh mục hoặc mô tả).
        /// </summary>
        public List<Category> GetAll(string searchKeyword = "")
        {
            var list = new List<Category>();
            using var conn = CreateConnection();
            conn.Open();

            string sql = @"
                SELECT c.category_id, 
                       c.name, 
                       COALESCE(c.description, '') AS description, 
                       c.is_active, 
                       COUNT(p.product_id) AS product_count
                FROM categories c
                LEFT JOIN products p ON c.category_id = p.category_id
                WHERE (@kw = '' OR c.name ILIKE @kw OR c.description ILIKE @kw)
                GROUP BY c.category_id, c.name, c.description, c.is_active
                ORDER BY c.category_id ASC";

            using var cmd = new NpgsqlCommand(sql, conn);
            string kw = string.IsNullOrWhiteSpace(searchKeyword) ? "" : $"%{searchKeyword.Trim()}%";
            cmd.Parameters.AddWithValue("kw", kw);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Category
                {
                    CategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Description = reader.GetString(2),
                    IsActive = reader.GetBoolean(3),
                    ProductCount = Convert.ToInt32(reader.GetInt64(4))
                });
            }

            return list;
        }

        /// <summary>
        /// Lấy một danh mục theo ID.
        /// </summary>
        public Category? GetById(int categoryId)
        {
            using var conn = CreateConnection();
            conn.Open();

            string sql = @"
                SELECT c.category_id, 
                       c.name, 
                       COALESCE(c.description, '') AS description, 
                       c.is_active, 
                       COUNT(p.product_id) AS product_count
                FROM categories c
                LEFT JOIN products p ON c.category_id = p.category_id
                WHERE c.category_id = @id
                GROUP BY c.category_id, c.name, c.description, c.is_active";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return new Category
                {
                    CategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Description = reader.GetString(2),
                    IsActive = reader.GetBoolean(3),
                    ProductCount = Convert.ToInt32(reader.GetInt64(4))
                };
            }

            return null;
        }

        /// <summary>
        /// Kiểm tra tên danh mục đã tồn tại trong CSDL hay chưa (không phân biệt chữ hoa/thường).
        /// </summary>
        public bool ExistsByName(string name, int? excludeId = null)
        {
            using var conn = CreateConnection();
            conn.Open();

            string sql;
            using var cmd = new NpgsqlCommand();
            cmd.Connection = conn;
            cmd.Parameters.AddWithValue("name", name.Trim());

            if (excludeId.HasValue)
            {
                sql = @"
                    SELECT COUNT(*) 
                    FROM categories 
                    WHERE LOWER(TRIM(name)) = LOWER(TRIM(@name))
                      AND category_id <> @excludeId";
                cmd.Parameters.AddWithValue("excludeId", excludeId.Value);
            }
            else
            {
                sql = @"
                    SELECT COUNT(*) 
                    FROM categories 
                    WHERE LOWER(TRIM(name)) = LOWER(TRIM(@name))";
            }

            cmd.CommandText = sql;
            long count = Convert.ToInt64(cmd.ExecuteScalar() ?? 0);
            return count > 0;
        }

        /// <summary>
        /// Thêm danh mục mới vào cơ sở dữ liệu.
        /// </summary>
        public int Insert(string name, string? description)
        {
            using var conn = CreateConnection();
            conn.Open();

            string sql = @"
                INSERT INTO categories (name, description, is_active)
                VALUES (@name, @desc, TRUE)
                RETURNING category_id";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name.Trim());
            cmd.Parameters.Add(new NpgsqlParameter("desc", NpgsqlTypes.NpgsqlDbType.Text)
            {
                Value = string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description.Trim()
            });

            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        /// <summary>
        /// Cập nhật tên, mô tả và trạng thái hoạt động của danh mục.
        /// </summary>
        public void Update(int categoryId, string name, string? description, bool isActive)
        {
            using var conn = CreateConnection();
            conn.Open();

            string sql = @"
                UPDATE categories
                SET name = @name,
                    description = @desc,
                    is_active = @isActive
                WHERE category_id = @id";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);
            cmd.Parameters.AddWithValue("name", name.Trim());
            cmd.Parameters.Add(new NpgsqlParameter("desc", NpgsqlTypes.NpgsqlDbType.Text)
            {
                Value = string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description.Trim()
            });
            cmd.Parameters.AddWithValue("isActive", isActive);

            cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// Đếm số lượng sản phẩm đang tham chiếu đến danh mục này.
        /// Dùng cho nghiệp vụ D3 để chặn thao tác xóa khi còn sản phẩm.
        /// </summary>
        public int CountProducts(int categoryId)
        {
            using var conn = CreateConnection();
            conn.Open();

            string sql = "SELECT COUNT(*) FROM products WHERE category_id = @id";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);

            return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        }

        /// <summary>
        /// Xóa danh mục khỏi CSDL. Sẽ ném ra ngoại lệ nếu danh mục còn sản phẩm liên kết (Quy tắc D3).
        /// </summary>
        public void Delete(int categoryId)
        {
            int count = CountProducts(categoryId);
            if (count > 0)
            {
                throw new InvalidOperationException($"Không thể xóa danh mục vì đang có {count} sản phẩm liên kết.");
            }

            using var conn = CreateConnection();
            conn.Open();

            string sql = "DELETE FROM categories WHERE category_id = @id";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);

            cmd.ExecuteNonQuery();
        }
    }
}
