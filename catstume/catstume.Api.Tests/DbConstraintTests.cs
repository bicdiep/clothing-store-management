using Npgsql;

namespace catstume.Api.Tests;

/// <summary>
/// U17 – Test case Database (docs/test-cases/u17-customers-users-db-test-cases.md, mã TC-DB-xx).
/// Gọi SQL trực tiếp, bỏ qua tầng API, để chứng minh DB tự chặn dữ liệu sai (lớp bảo vệ thứ hai).
/// Mỗi câu lệnh chạy trong transaction và luôn ROLLBACK nên không làm đổi dữ liệu.
/// </summary>
public class DbConstraintTests
{
    // Hash BCrypt hợp lệ về định dạng (60 ký tự) để chỉ kiểm đúng ràng buộc đang nhắm tới
    private const string FakeBcrypt = "$2a$11$abcdefghijklmnopqrstuuABCDEFGHIJKLMNOPQRSTUVWXYZ01234";

    /// <summary>Chạy lệnh trong transaction rồi rollback; trả về PostgresException (null nếu lệnh chạy được).</summary>
    private static async Task<PostgresException?> RunAndRollbackAsync(string sql)
    {
        await using var conn = await U17TestData.OpenDbAsync();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            await cmd.ExecuteNonQueryAsync();
            return null;
        }
        catch (PostgresException ex)
        {
            return ex;
        }
        finally
        {
            await tx.RollbackAsync();
        }
    }

    private static async Task AssertViolates(string sql, string sqlState, string? constraint = null)
    {
        var ex = await RunAndRollbackAsync(sql);
        Assert.NotNull(ex);
        Assert.Equal(sqlState, ex!.SqlState);
        if (constraint != null) Assert.Equal(constraint, ex.ConstraintName);
    }

    // ---------- customers ----------
    [Fact]
    public Task TC_DB_01_Customers_DuplicatePhone_UniqueViolation()
        => AssertViolates("INSERT INTO customers (full_name, phone) VALUES ('Trùng SĐT', '0900000001')",
                          PostgresErrorCodes.UniqueViolation, "customers_phone_key");

    [Theory]
    [InlineData("abc123")]
    [InlineData("12345678")]       // 8 số
    [InlineData("091234567890")]   // 12 số
    public Task TC_DB_02_Customers_PhoneNotDigits_CheckViolation(string phone)
        => AssertViolates($"INSERT INTO customers (full_name, phone) VALUES ('Test', '{phone}')",
                          PostgresErrorCodes.CheckViolation, "customers_phone_check");

    [Fact]
    public Task TC_DB_03_Customers_BlankName_CheckViolation()
        => AssertViolates("INSERT INTO customers (full_name, phone) VALUES ('   ', '0912345678')",
                          PostgresErrorCodes.CheckViolation, "customers_full_name_check");

    [Fact]
    public async Task TC_DB_04_Customers_LongValues_TooLong()
    {
        await AssertViolates($"INSERT INTO customers (full_name, phone) VALUES ('{new string('A', 101)}', '0912345678')",
                             PostgresErrorCodes.StringDataRightTruncation);
        await AssertViolates($"INSERT INTO customers (full_name, phone, address) VALUES ('Test', '0912345678', '{new string('x', 301)}')",
                             PostgresErrorCodes.StringDataRightTruncation);
        // Biên: 100 ký tự có dấu vẫn vừa VARCHAR(100) (đếm theo ký tự, không theo byte)
        Assert.Null(await RunAndRollbackAsync(
            $"INSERT INTO customers (full_name, phone) VALUES ('{new string('Ữ', 100)}', '0912345678')"));
    }

    [Fact]
    public Task TC_DB_05_Customers_HardDeleteWithOrders_ForeignKeyViolation()
        => AssertViolates(
            @"DELETE FROM customers WHERE customer_id =
                (SELECT customer_id FROM orders WHERE customer_id IS NOT NULL ORDER BY order_id LIMIT 1)",
            PostgresErrorCodes.ForeignKeyViolation, "orders_customer_id_fkey");

    // ---------- users ----------
    [Fact]
    public Task TC_DB_06_Users_DuplicateUsernameIgnoringCase_UniqueViolation()
        => AssertViolates(
            $"INSERT INTO users (username, full_name, password_hash, role) VALUES ('ADMIN', 'Trùng', '{FakeBcrypt}', 'Sales')",
            PostgresErrorCodes.UniqueViolation, "ux_users_username_lower");

    [Fact]
    public Task TC_DB_07_Users_DuplicateEmailIgnoringCase_UniqueViolation()
        => AssertViolates(
            $"INSERT INTO users (username, full_name, email, password_hash, role) VALUES ('u17test_db', 'Trùng', 'STAFF@catstume.local', '{FakeBcrypt}', 'Sales')",
            PostgresErrorCodes.UniqueViolation, "ux_users_email_lower");

    [Theory]
    [InlineData("'Boss'", "'" + FakeBcrypt + "'", "'u17test_db'", "ck_users_role")]
    [InlineData("'Sales'", "'Admin@123'", "'u17test_db'", "ck_users_password_hash_bcrypt")]   // mật khẩu thô
    [InlineData("'Sales'", "'" + FakeBcrypt + "'", "'ab'", "ck_users_username_format")]
    [InlineData("'Sales'", "'" + FakeBcrypt + "'", "'nhân viên'", "ck_users_username_format")]
    [InlineData("'Sales'", "'" + FakeBcrypt + "'", "'u17test_db'", "ck_users_full_name_not_blank", "'   '")]
    [InlineData("'Sales'", "'" + FakeBcrypt + "'", "'u17test_db'", "ck_users_email_format", "'Test'", "'khongphaimail'")]
    [InlineData("'Sales'", "'" + FakeBcrypt + "'", "'u17test_db'", "ck_users_email_format", "'Test'", "'a b@c.com'")]
    public Task TC_DB_08_Users_BadRolePasswordUsernameNameOrEmail_CheckViolation(
        string role, string hash, string username, string constraint, string fullName = "'Test'", string email = "NULL")
        => AssertViolates(
            $"INSERT INTO users (username, full_name, email, password_hash, role) VALUES ({username}, {fullName}, {email}, {hash}, {role})",
            PostgresErrorCodes.CheckViolation, constraint);

    [Fact]
    public Task TC_DB_09a_Users_DeleteUserWhoCreatedOrders_ForeignKeyViolation()
        => AssertViolates("DELETE FROM users WHERE username = 'staff'",
                          PostgresErrorCodes.ForeignKeyViolation, "fk_orders_created_by");

    /// <summary>
    /// FK ai_audit_logs.user_id (ON DELETE RESTRICT): tự dựng dữ liệu trong transaction
    /// (tài khoản chưa lập đơn + 1 dòng nhật ký AI) để chắc chắn lỗi đến từ đúng FK này, rồi rollback.
    /// </summary>
    [Fact]
    public Task TC_DB_09b_Users_DeleteUserWithAiAuditLogs_ForeignKeyViolation()
        => AssertViolates(
            $@"WITH u AS (
                   INSERT INTO users (username, full_name, password_hash, role)
                   VALUES ('u17test_audit', 'Test Audit', '{FakeBcrypt}', 'Warehouse') RETURNING id)
               INSERT INTO ai_audit_logs (user_id, user_role, tool_name, parameters, status)
               SELECT id, 'Warehouse', 'get_inventory', '{{}}'::jsonb, 'allowed' FROM u;
               DELETE FROM users WHERE username = 'u17test_audit';",
            PostgresErrorCodes.ForeignKeyViolation, "fk_ai_audit_logs_user");

    // ---------- seed ----------
    [Fact]
    public async Task TC_DB_10_Seed_MeetsFinalRequirements()
    {
        await using var conn = await U17TestData.OpenDbAsync();
        await using var cmd = new NpgsqlCommand(@"
            SELECT (SELECT COUNT(*) FROM categories),
                   (SELECT COUNT(*) FROM products),
                   (SELECT COUNT(*) FROM customers),
                   (SELECT COUNT(*) FROM orders),
                   (SELECT COUNT(DISTINCT status) FROM orders),
                   (SELECT COUNT(DISTINCT created_by) FROM orders),
                   (SELECT COUNT(*) FROM users
                     WHERE is_active AND (username, role) IN
                       (('admin','Admin'),('manager','Manager'),('staff','Sales'),('warehouse','Warehouse')))", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        Assert.True(await r.ReadAsync());
        Assert.True(r.GetInt64(0) >= 5, "≥ 5 danh mục");
        Assert.True(r.GetInt64(1) >= 20, "≥ 20 sản phẩm");
        Assert.True(r.GetInt64(2) >= 10, "≥ 10 khách hàng");
        Assert.True(r.GetInt64(3) >= 20, "≥ 20 đơn hàng");
        Assert.True(r.GetInt64(4) >= 4, "đơn có nhiều trạng thái");
        Assert.True(r.GetInt64(5) >= 3, "đơn do nhiều nhân viên lập");
        Assert.Equal(4, r.GetInt64(6));
    }
}
