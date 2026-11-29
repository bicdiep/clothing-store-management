using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using catstume.Api.Authorization;
using catstume.Api.Data;
using catstume.Core.DTOs.Categories;

namespace catstume.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        /// <summary>
        /// Lấy toàn bộ danh mục kèm số lượng sản phẩm liên kết (hỗ trợ tìm kiếm theo từ khóa).
        /// </summary>
        [Authorize(Policy = AuthPolicies.AllRoles)]
        [HttpGet]
        public async Task<ActionResult<List<CategoryDto>>> GetAll([FromQuery] string? keyword = "")
        {
            var list = new List<CategoryDto>();
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
            string kw = string.IsNullOrWhiteSpace(keyword) ? "" : $"%{keyword.Trim()}%";
            cmd.Parameters.AddWithValue("kw", kw);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new CategoryDto
                {
                    CategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Description = reader.GetString(2),
                    IsActive = reader.GetBoolean(3),
                    ProductCount = Convert.ToInt32(reader.GetInt64(4))
                });
            }

            return Ok(list);
        }

        /// <summary>
        /// Lấy thông tin chi tiết một danh mục theo ID.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AllRoles)]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<CategoryDto>> GetById(int id)
        {
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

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
            cmd.Parameters.AddWithValue("id", id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Ok(new CategoryDto
                {
                    CategoryId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Description = reader.GetString(2),
                    IsActive = reader.GetBoolean(3),
                    ProductCount = Convert.ToInt32(reader.GetInt64(4))
                });
            }

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Không tìm thấy danh mục",
                Detail = $"Không tìm thấy danh mục với mã #{id}."
            });
        }

        /// <summary>
        /// Thêm mới một danh mục vào cơ sở dữ liệu.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpPost]
        public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateCategoryRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

            // Kiểm tra trùng tên (không phân biệt chữ hoa/thường)
            using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM categories WHERE LOWER(TRIM(name)) = LOWER(TRIM(@name))", conn))
            {
                checkCmd.Parameters.AddWithValue("name", request.Name.Trim());
                long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync() ?? 0);
                if (count > 0)
                {
                    return BadRequest(new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Trùng tên danh mục",
                        Detail = $"Danh mục '{request.Name.Trim()}' đã tồn tại trong hệ thống."
                    });
                }
            }

            string insertSql = @"
                INSERT INTO categories (name, description, is_active)
                VALUES (@name, @desc, true)
                RETURNING category_id;";

            using var cmd = new NpgsqlCommand(insertSql, conn);
            cmd.Parameters.AddWithValue("name", request.Name.Trim());
            cmd.Parameters.AddWithValue("desc", (object?)request.Description?.Trim() ?? DBNull.Value);

            int newId = Convert.ToInt32(await cmd.ExecuteScalarAsync());

            return CreatedAtAction(nameof(GetById), new { id = newId }, new CategoryDto
            {
                CategoryId = newId,
                Name = request.Name.Trim(),
                Description = request.Description?.Trim() ?? string.Empty,
                IsActive = true,
                ProductCount = 0
            });
        }

        /// <summary>
        /// Cập nhật thông tin danh mục.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

            // Kiểm tra trùng tên với danh mục khác
            using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM categories WHERE LOWER(TRIM(name)) = LOWER(TRIM(@name)) AND category_id <> @id", conn))
            {
                checkCmd.Parameters.AddWithValue("name", request.Name.Trim());
                checkCmd.Parameters.AddWithValue("id", id);
                long count = Convert.ToInt64(await checkCmd.ExecuteScalarAsync() ?? 0);
                if (count > 0)
                {
                    return BadRequest(new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Trùng tên danh mục",
                        Detail = $"Tên danh mục '{request.Name.Trim()}' đã được sử dụng bởi danh mục khác."
                    });
                }
            }

            string updateSql = @"
                UPDATE categories 
                SET name = @name, 
                    description = @desc, 
                    is_active = @isActive
                WHERE category_id = @id";

            using var cmd = new NpgsqlCommand(updateSql, conn);
            cmd.Parameters.AddWithValue("name", request.Name.Trim());
            cmd.Parameters.AddWithValue("desc", (object?)request.Description?.Trim() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("isActive", request.IsActive);
            cmd.Parameters.AddWithValue("id", id);

            int rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
            {
                return NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Không tìm thấy danh mục",
                    Detail = $"Không tìm thấy danh mục #{id} để cập nhật."
                });
            }

            return NoContent();
        }

        /// <summary>
        /// Xóa một danh mục khỏi hệ thống (chặn xóa nếu đang có sản phẩm liên kết).
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

            // Kiểm tra ràng buộc sản phẩm liên kết
            using (var checkCmd = new NpgsqlCommand("SELECT COUNT(*) FROM products WHERE category_id = @id", conn))
            {
                checkCmd.Parameters.AddWithValue("id", id);
                long pCount = Convert.ToInt64(await checkCmd.ExecuteScalarAsync() ?? 0);
                if (pCount > 0)
                {
                    return BadRequest(new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Không thể xóa danh mục",
                        Detail = $"Danh mục đang chứa {pCount} sản phẩm liên kết. Bạn không thể xóa danh mục này."
                    });
                }
            }

            using var cmd = new NpgsqlCommand("DELETE FROM categories WHERE category_id = @id", conn);
            cmd.Parameters.AddWithValue("id", id);

            int rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
            {
                return NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Không tìm thấy danh mục",
                    Detail = $"Không tìm thấy danh mục #{id} để xóa."
                });
            }

            return NoContent();
        }

        /// <summary>
        /// Bật/tắt trạng thái hoạt động của danh mục.
        /// </summary>
        [Authorize(Policy = AuthPolicies.AdminOrManager)]
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> ToggleStatus(int id, [FromQuery] bool isActive)
        {
            using var conn = ApiDbConnection.CreateConnection();
            await conn.OpenAsync();

            string sql = "UPDATE categories SET is_active = @isActive WHERE category_id = @id";
            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("isActive", isActive);
            cmd.Parameters.AddWithValue("id", id);

            int rows = await cmd.ExecuteNonQueryAsync();
            if (rows == 0)
            {
                return NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Không tìm thấy danh mục",
                    Detail = $"Không tìm thấy danh mục #{id} để cập nhật trạng thái."
                });
            }

            return NoContent();
        }
    }
}
