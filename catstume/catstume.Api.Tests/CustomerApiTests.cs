using System.Net;
using System.Net.Http.Json;
using catstume.Core.DTOs.Customers;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>
/// U17 – Test case Khách hàng qua API (docs/test-cases/u17-customers-users-db-test-cases.md, mã TC-CUS-xx).
/// Khách test dùng SĐT 098xxxxxxx ngẫu nhiên và bị xóa hẳn khi xong (chưa có đơn).
/// Riêng TC-CUS-12 xóa mềm một khách seed có đơn rồi khôi phục lại ngay trong finally.
/// </summary>
public class CustomerApiTests : ApiTestBase
{
    public CustomerApiTests(WebApplicationFactory<Program> factory) : base(factory) { }

    private static object Body(string? name, string? phone, string? email = null, string? address = null, bool isActive = true)
        => new { fullName = name, phone, email, address, isActive };

    private static async Task<CustomerDto> ReadCustomer(HttpResponseMessage res)
        => (await res.Content.ReadFromJsonAsync<CustomerDto>())!;

    // ---------- TC-CUS-01: thêm đầy đủ + chuẩn hóa SĐT + xóa hẳn ----------
    [Fact]
    public async Task TC_CUS_01_Create_Valid_NormalizesPhone_ThenHardDelete()
    {
        var c = await AsSales();
        string phone = await U17TestData.FreshPhoneAsync();
        string spaced = $"{phone[..4]} {phone[4..7]}-{phone[7..]}"; // "0981 234-567"
        int id = 0;
        try
        {
            var res = await c.PostAsJsonAsync("/api/customers",
                Body("  Phạm Thị Lan  ", spaced, "lan.u17@example.com", "123 Nguyễn Trãi, Q.1"));
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            var created = await ReadCustomer(res);
            id = created.CustomerId;
            Assert.True(id > 0);
            Assert.Equal("Phạm Thị Lan", created.FullName);
            Assert.Equal(phone, created.Phone);
            Assert.True(created.IsActive);
            Assert.EndsWith($"/api/customers/{id}", res.Headers.Location!.ToString());

            var del = await c.DeleteAsync($"/api/customers/{id}");
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
            Assert.True((await del.Content.ReadFromJsonAsync<CustomerDeleteResultDto>())!.Deleted);
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/customers/{id}")).StatusCode);
            id = 0;
        }
        finally { await U17TestData.DeleteCustomerAsync(c, id); }
    }

    // ---------- TC-CUS-02: chỉ trường bắt buộc ----------
    [Fact]
    public async Task TC_CUS_02_Create_RequiredFieldsOnly_Returns201()
    {
        var c = await AsManager();
        int id = 0;
        try
        {
            var res = await c.PostAsJsonAsync("/api/customers", Body("Võ Minh Khoa", await U17TestData.FreshPhoneAsync()));
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            var created = await ReadCustomer(res);
            id = created.CustomerId;
            Assert.Equal("", created.Email);
            Assert.Equal("", created.Address);
        }
        finally { await U17TestData.DeleteCustomerAsync(c, id); }
    }

    // ---------- TC-CUS-03: họ tên rỗng / toàn khoảng trắng / null ----------
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task TC_CUS_03_Create_BlankName_Returns400(string? name)
    {
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/customers", Body(name, "0933444555"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("Họ tên không được để trống.", await U17TestData.DetailAsync(res));
    }

    // ---------- TC-CUS-04: biên độ dài họ tên 100 / 101 ----------
    [Fact]
    public async Task TC_CUS_04_Name_Boundary_100Ok_101Rejected()
    {
        var c = await AsSales();
        int id = 0;
        try
        {
            var tooLong = await c.PostAsJsonAsync("/api/customers", Body(new string('A', 101), await U17TestData.FreshPhoneAsync()));
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
            Assert.Contains("Họ tên tối đa 100 ký tự.", await U17TestData.DetailAsync(tooLong));

            // 100 ký tự có dấu (mỗi ký tự 1 char nhưng 2-3 byte) vẫn hợp lệ với VARCHAR(100)
            var ok = await c.PostAsJsonAsync("/api/customers", Body(new string('Ữ', 100), await U17TestData.FreshPhoneAsync()));
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
            id = (await ReadCustomer(ok)).CustomerId;
        }
        finally { await U17TestData.DeleteCustomerAsync(c, id); }
    }

    // ---------- TC-CUS-05: biên độ dài địa chỉ 300 / 301 ----------
    [Fact]
    public async Task TC_CUS_05_Address_Boundary_300Ok_301Rejected()
    {
        var c = await AsSales();
        int id = 0;
        try
        {
            var tooLong = await c.PostAsJsonAsync("/api/customers",
                Body("Test Địa Chỉ Dài", await U17TestData.FreshPhoneAsync(), address: new string('x', 301)));
            Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
            Assert.Contains("Địa chỉ tối đa 300 ký tự.", await U17TestData.DetailAsync(tooLong));

            var ok = await c.PostAsJsonAsync("/api/customers",
                Body("Test Địa Chỉ Dài", await U17TestData.FreshPhoneAsync(), address: new string('x', 300)));
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
            id = (await ReadCustomer(ok)).CustomerId;
        }
        finally { await U17TestData.DeleteCustomerAsync(c, id); }
    }

    // ---------- TC-CUS-06: email quá dài / sai định dạng ----------
    [Theory]
    [InlineData("khongphaimailgmail", "Email không hợp lệ")]
    [InlineData("a@b", "Email không hợp lệ")]
    [InlineData("LONG", "Email tối đa 100 ký tự.")]
    public async Task TC_CUS_06_Create_BadEmail_Returns400(string email, string expected)
    {
        if (email == "LONG") email = new string('a', 95) + "@b.com"; // 101 ký tự
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/customers", Body("Test Email", "0955666777", email));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains(expected, await U17TestData.DetailAsync(res));
    }

    // ---------- TC-CUS-07: SĐT sai định dạng (gồm chữ số Unicode) ----------
    [Theory]
    [InlineData("123456789")]       // 9 số, không bắt đầu bằng 0
    [InlineData("09123456789")]     // 11 số
    [InlineData("0912abc456")]      // có chữ
    [InlineData("091234567٨")]      // chữ số Ả Rập (Unicode \d) - phải bị chặn ở API, không để DB báo 500
    [InlineData("+84912345678")]    // dạng quốc tế
    public async Task TC_CUS_07_Create_BadPhone_Returns400(string phone)
    {
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/customers", Body("Test SĐT", phone));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains("Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.", await U17TestData.DetailAsync(res));
    }

    // ---------- TC-CUS-08: SĐT trùng khi thêm (kể cả nhập có dấu cách) ----------
    [Theory]
    [InlineData("0900000001")]
    [InlineData("0900 000 001")]
    public async Task TC_CUS_08_Create_DuplicatePhone_Returns409(string phone)
    {
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/customers", Body("Khách Hàng Trùng", phone));
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("Số điện thoại này đã thuộc về một khách hàng khác.", await U17TestData.DetailAsync(res));
    }

    // ---------- TC-CUS-09: sửa SĐT sang SĐT của khách khác ----------
    [Fact]
    public async Task TC_CUS_09_Update_ToOtherCustomersPhone_Returns409_AndKeepsOldPhone()
    {
        var c = await AsSales();
        string phone = await U17TestData.FreshPhoneAsync();
        int id = 0;
        try
        {
            var created = await ReadCustomer(await c.PostAsJsonAsync("/api/customers", Body("Khách Sửa SĐT", phone)));
            id = created.CustomerId;

            var res = await c.PutAsJsonAsync($"/api/customers/{id}", Body("Khách Sửa SĐT", "0900000002"));
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);

            var after = await ReadCustomer(await c.GetAsync($"/api/customers/{id}"));
            Assert.Equal(phone, after.Phone);

            // Sửa hợp lệ (đổi email) vẫn được
            var ok = await c.PutAsJsonAsync($"/api/customers/{id}", Body("Khách Sửa SĐT", phone, "moi.u17@example.com"));
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            Assert.Equal("moi.u17@example.com", (await ReadCustomer(ok)).Email);
        }
        finally { await U17TestData.DeleteCustomerAsync(c, id); }
    }

    // ---------- TC-CUS-10: id không tồn tại ----------
    [Fact]
    public async Task TC_CUS_10_NotFound_Returns404_OnEveryIdEndpoint()
    {
        var c = await AsAdmin();
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/customers/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PutAsJsonAsync("/api/customers/999999", Body("Không Có", "0911000999"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync("/api/customers/999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/customers/999999/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/customers/999999/spending")).StatusCode);
    }

    // ---------- TC-CUS-11: tìm kiếm ----------
    [Fact]
    public async Task TC_CUS_11_Search_ByPhone_Wildcards_Limit()
    {
        var c = await AsSales();

        var byPhone = (await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?keyword=0900000001"))!;
        Assert.Single(byPhone);
        Assert.Equal("Nguyễn Minh Anh", byPhone[0].FullName);

        // "%" phải được hiểu là ký tự thường, không phải "khớp tất cả"
        var percent = (await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?keyword=%25"))!;
        Assert.Empty(percent);

        var none = (await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?keyword=KhachHangKhongCoThat9999XYZ"))!;
        Assert.Empty(none);

        var inactive = (await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?isActive=false"))!;
        Assert.All(inactive, x => Assert.False(x.IsActive));

        // Theo tên, không phân biệt hoa thường (ILIKE)
        var byName = (await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?keyword=MINH%20ANH"))!;
        Assert.Contains(byName, x => x.Phone == "0900000001");
        Assert.All(byName, x => Assert.Contains("minh anh", x.FullName.ToLowerInvariant()));

        // Theo mã khách: từ khóa là số thì khớp cả customer_id
        int id = byPhone[0].CustomerId;
        var byId = (await c.GetFromJsonAsync<List<CustomerDto>>($"/api/customers?keyword={id}"))!;
        Assert.Contains(byId, x => x.CustomerId == id);

        Assert.Single((await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?limit=1"))!);

        // limit lớn hơn 500 không bị từ chối mà bị giới hạn về MaxLimit
        var huge = await c.GetAsync("/api/customers?limit=100000");
        Assert.Equal(HttpStatusCode.OK, huge.StatusCode);
        Assert.True((await huge.Content.ReadFromJsonAsync<List<CustomerDto>>())!.Count <= 500);

        var zero = await c.GetAsync("/api/customers?limit=0");
        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
        Assert.Contains("limit phải lớn hơn 0", await U17TestData.DetailAsync(zero));
    }

    // ---------- TC-CUS-12: xóa khách đã có đơn => xóa mềm ----------
    [Fact]
    public async Task TC_CUS_12_Delete_CustomerWithOrders_SoftDeletes_AndKeepsOrders()
    {
        var c = await AsAdmin();
        var seed = (await c.GetFromJsonAsync<List<CustomerDto>>("/api/customers?keyword=0900000001"))!.Single();
        int ordersBefore = await U17TestData.ScalarIntAsync("SELECT COUNT(*) FROM orders WHERE customer_id = @id", ("id", seed.CustomerId));
        Assert.True(ordersBefore > 0, "Khách seed 0900000001 phải có đơn hàng");
        try
        {
            var del = await c.DeleteAsync($"/api/customers/{seed.CustomerId}");
            Assert.Equal(HttpStatusCode.OK, del.StatusCode);
            Assert.False((await del.Content.ReadFromJsonAsync<CustomerDeleteResultDto>())!.Deleted);

            var after = await ReadCustomer(await c.GetAsync($"/api/customers/{seed.CustomerId}"));
            Assert.False(after.IsActive);
            Assert.Equal(ordersBefore,
                await U17TestData.ScalarIntAsync("SELECT COUNT(*) FROM orders WHERE customer_id = @id", ("id", seed.CustomerId)));
        }
        finally
        {
            await c.PutAsJsonAsync($"/api/customers/{seed.CustomerId}",
                Body(seed.FullName, seed.Phone, seed.Email, seed.Address, true));
        }
    }

    // ---------- TC-CUS-13: Sales chỉ thấy lịch sử / chi tiêu từ đơn mình lập ----------
    // Dùng khách có đơn do NHIỀU người lập (không dùng khách #1 vì cả 2 đơn của khách đó đều do staff lập:
    // khi đó Sales và Admin thấy giống nhau, test không phân biệt được có lọc created_by hay không).
    //   0900000003: D3 (manager, Completed) + D15 (staff, Pending)  -> Admin 2 đơn, staff 1 đơn
    //   0900000002: D2 (staff2, Completed) + D14 (manager, Cancelled) -> staff 0 đơn; đơn hủy không cộng chi tiêu
    // Số kỳ vọng tính từ DB (không ghi cứng) nên vẫn đúng nếu test khác tạo thêm đơn.

    private static async Task<int> CustomerIdByPhoneAsync(string phone)
        => await U17TestData.ScalarIntAsync("SELECT customer_id FROM customers WHERE phone = @p", ("p", phone));

    private static Task<int> CountOrdersAsync(int customerId, string where)
        => U17TestData.ScalarIntAsync(
            $@"SELECT COUNT(*) FROM orders o LEFT JOIN users u ON u.id = o.created_by
               WHERE o.customer_id = @id AND {where}", ("id", customerId));

    private static async Task<decimal> SumSpentAsync(int customerId, string where)
    {
        await using var conn = await U17TestData.OpenDbAsync();
        await using var cmd = new Npgsql.NpgsqlCommand(
            $@"SELECT COALESCE(SUM(o.total_amount), 0) FROM orders o LEFT JOIN users u ON u.id = o.created_by
               WHERE o.customer_id = @id AND o.status <> 'Cancelled' AND {where}", conn);
        cmd.Parameters.AddWithValue("id", customerId);
        return Convert.ToDecimal(await cmd.ExecuteScalarAsync());
    }

    [Fact]
    public async Task TC_CUS_13a_Sales_SeesOnlyOwnOrders_OfCustomerWithMixedCreators()
    {
        var admin = await AsAdmin();
        var sales = await AsSales();
        int id = await CustomerIdByPhoneAsync("0900000003");

        // Điều kiện dữ liệu: khách phải có cả đơn của staff lẫn đơn của người khác
        int ownInDb = await CountOrdersAsync(id, "u.username = 'staff'");
        int othersInDb = await CountOrdersAsync(id, "u.username IS DISTINCT FROM 'staff'");
        Assert.True(ownInDb > 0 && othersInDb > 0, "Khách 0900000003 phải có đơn của staff và của người khác (seed U15)");

        var all = (await admin.GetFromJsonAsync<List<CustomerOrderDto>>($"/api/customers/{id}/orders"))!;
        var own = (await sales.GetFromJsonAsync<List<CustomerOrderDto>>($"/api/customers/{id}/orders"))!;

        Assert.Equal(ownInDb + othersInDb, all.Count);
        Assert.Equal(ownInDb, own.Count);
        Assert.True(all.Count > own.Count, "Admin phải thấy nhiều đơn hơn Sales");
        Assert.All(own, o => Assert.Contains(o.OrderId, all.Select(a => a.OrderId)));

        var allSpent = (await admin.GetFromJsonAsync<CustomerSpendingDto>($"/api/customers/{id}/spending"))!;
        var ownSpent = (await sales.GetFromJsonAsync<CustomerSpendingDto>($"/api/customers/{id}/spending"))!;
        Assert.Equal(await SumSpentAsync(id, "TRUE"), allSpent.TotalSpent);
        Assert.Equal(await SumSpentAsync(id, "u.username = 'staff'"), ownSpent.TotalSpent);
        Assert.True(allSpent.TotalSpent > ownSpent.TotalSpent);
    }

    [Fact]
    public async Task TC_CUS_13b_Sales_SeesNothing_WhenNoOwnOrders_AndCancelledNotCounted()
    {
        var admin = await AsAdmin();
        var sales = await AsSales();
        int id = await CustomerIdByPhoneAsync("0900000002");

        Assert.Equal(0, await CountOrdersAsync(id, "u.username = 'staff'"));
        int cancelledInDb = await CountOrdersAsync(id, "o.status = 'Cancelled'");
        Assert.True(cancelledInDb > 0, "Khách 0900000002 phải có đơn Cancelled (seed U15)");

        var own = (await sales.GetFromJsonAsync<List<CustomerOrderDto>>($"/api/customers/{id}/orders"))!;
        Assert.Empty(own);
        var ownSpent = (await sales.GetFromJsonAsync<CustomerSpendingDto>($"/api/customers/{id}/spending"))!;
        Assert.Equal(0m, ownSpent.TotalSpent);
        Assert.Equal(0, ownSpent.ValidOrderCount);
        Assert.Null(ownSpent.LastOrderDate);

        // Admin thấy đơn hủy trong lịch sử nhưng tổng chi tiêu không cộng đơn hủy
        var all = (await admin.GetFromJsonAsync<List<CustomerOrderDto>>($"/api/customers/{id}/orders"))!;
        Assert.Contains(all, o => o.Status == "Cancelled");
        var allSpent = (await admin.GetFromJsonAsync<CustomerSpendingDto>($"/api/customers/{id}/spending"))!;
        Assert.Equal(cancelledInDb, allSpent.CancelledOrderCount);
        Assert.Equal(all.Where(o => o.Status != "Cancelled").Sum(o => o.TotalAmount), allSpent.TotalSpent);
        Assert.True(allSpent.TotalSpent < all.Sum(o => o.TotalAmount), "Đơn hủy không được cộng vào totalSpent");
    }

    // ---------- TC-CUS-14..16: 401 / 403 theo ma trận quyền ----------
    public static IEnumerable<object[]> AllEndpoints() => new[]
    {
        new object[] { "GET", "/api/customers" },
        new object[] { "GET", "/api/customers/1" },
        new object[] { "POST", "/api/customers" },
        new object[] { "PUT", "/api/customers/999999" },
        new object[] { "DELETE", "/api/customers/999999" },
        new object[] { "GET", "/api/customers/1/orders" },
        new object[] { "GET", "/api/customers/1/spending" },
    };

    private static Task<HttpResponseMessage> Send(HttpClient c, string method, string url) => method switch
    {
        "POST" => c.PostAsJsonAsync(url, Body("Bị Chặn", "0911000111")),
        "PUT" => c.PutAsJsonAsync(url, Body("Bị Chặn", "0911000111")),
        "DELETE" => c.DeleteAsync(url),
        _ => c.GetAsync(url)
    };

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task TC_CUS_14_NoToken_Returns401(string method, string url)
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Send(Anonymous(), method, url)).StatusCode);

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task TC_CUS_15_InvalidToken_Returns401(string method, string url)
    {
        var c = Anonymous();
        c.DefaultRequestHeaders.Authorization = new("Bearer", "invalid.jwt.token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(c, method, url)).StatusCode);
    }

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task TC_CUS_16_Warehouse_Returns403(string method, string url)
    {
        var res = await Send(await AsWarehouse(), method, url);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task TC_CUS_17_Admin_Manager_Sales_CanRead()
    {
        foreach (var c in new[] { await AsAdmin(), await AsManager(), await AsSales() })
        {
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/customers")).StatusCode);
        }
    }
}
