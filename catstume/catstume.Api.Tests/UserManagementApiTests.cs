using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using catstume.Core.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>
/// U17 – Test case Quản lý người dùng qua API (docs/test-cases/u17-customers-users-db-test-cases.md, mã TC-USR-xx).
/// Tài khoản test có username "u17test_xxxxxx" và bị xóa hẳn khi lớp test chạy xong (không đụng 5 tài khoản demo).
/// </summary>
public class UserManagementApiTests : ApiTestBase, IAsyncLifetime
{
    private const string TestPassword = "U17Test@123";

    public UserManagementApiTests(WebApplicationFactory<Program> factory) : base(factory) { }

    public Task InitializeAsync() => Task.CompletedTask;
    public Task DisposeAsync() => U17TestData.DeleteTestUsersAsync();

    private static object NewUser(string? username, string? fullName = "Nhân viên test U17", string? email = null,
                                  string? password = TestPassword, string? role = "Sales")
        => new { username, fullName, email, password, role };

    private static async Task<UserDto> CreateTestUserAsync(HttpClient admin, string role = "Sales")
    {
        var res = await admin.PostAsJsonAsync("/api/users", NewUser(U17TestData.FreshUsername(), role: role));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<UserDto>())!;
    }

    private async Task<HttpResponseMessage> RawLoginAsync(string username, string password)
        => await Anonymous().PostAsJsonAsync("/api/auth/login", new { username, password });

    private async Task<HttpClient> ClientWithTokenOf(string username, string password)
    {
        var res = await RawLoginAsync(username, password);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var c = Anonymous();
        c.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await res.Content.ReadFromJsonAsync<LoginResponse>())!.Token);
        return c;
    }

    // ---------- TC-USR-01..03: chỉ Admin ----------
    public static IEnumerable<object[]> AllEndpoints() => new[]
    {
        new object[] { "GET", "/api/users" },
        new object[] { "GET", $"/api/users/{Guid.Empty}" },
        new object[] { "POST", "/api/users" },
        new object[] { "PUT", $"/api/users/{Guid.Empty}/status" },
        new object[] { "PUT", $"/api/users/{Guid.Empty}/role" },
        new object[] { "POST", $"/api/users/{Guid.Empty}/reset-password" },
    };

    private static Task<HttpResponseMessage> Send(HttpClient c, string method, string url) => method switch
    {
        "POST" when url.EndsWith("reset-password") => c.PostAsJsonAsync(url, new { newPassword = "BiChan@123" }),
        "POST" => c.PostAsJsonAsync(url, NewUser("u17test_bichan")),
        "PUT" when url.EndsWith("status") => c.PutAsJsonAsync(url, new { isActive = false }),
        "PUT" => c.PutAsJsonAsync(url, new { role = "Admin" }),
        _ => c.GetAsync(url)
    };

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task TC_USR_01_NoToken_Or_InvalidToken_Returns401(string method, string url)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(Anonymous(), method, url)).StatusCode);
        var bad = Anonymous();
        bad.DefaultRequestHeaders.Authorization = new("Bearer", "invalid.jwt.token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await Send(bad, method, url)).StatusCode);
    }

    [Theory]
    [MemberData(nameof(AllEndpoints))]
    public async Task TC_USR_02_NonAdmin_Returns403(string method, string url)
    {
        foreach (var c in new[] { await AsManager(), await AsSales(), await AsWarehouse() })
        {
            var res = await Send(c, method, url);
            Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
            Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task TC_USR_03_Admin_ListUsers_HidesPasswordHash()
    {
        var res = await (await AsAdmin()).GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        string json = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("$2a$", json);
        Assert.Contains("\"username\":\"warehouse\"", json);
    }

    // ---------- TC-USR-04: thêm hợp lệ + vai trò viết thường được chuẩn hóa ----------
    [Fact]
    public async Task TC_USR_04_Create_Valid_ThenNewUserCanLogin()
    {
        var admin = await AsAdmin();
        string username = U17TestData.FreshUsername();
        var res = await admin.PostAsJsonAsync("/api/users",
            NewUser("  " + username + "  ", email: username + "@example.com", role: "warehouse"));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = (await res.Content.ReadFromJsonAsync<UserDto>())!;
        Assert.Equal(username, created.Username);
        Assert.Equal("Warehouse", created.Role);
        Assert.True(created.IsActive);

        var login = await RawLoginAsync(username, TestPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal("Warehouse", (await login.Content.ReadFromJsonAsync<LoginResponse>())!.User.Role);
    }

    // ---------- TC-USR-05: trùng tên đăng nhập / email (không phân biệt hoa thường) ----------
    [Fact]
    public async Task TC_USR_05_Create_DuplicateUsernameOrEmail_Returns409()
    {
        var admin = await AsAdmin();

        var dupUser = await admin.PostAsJsonAsync("/api/users", NewUser("ADMIN"));
        Assert.Equal(HttpStatusCode.Conflict, dupUser.StatusCode);
        Assert.Contains("đã tồn tại", await U17TestData.DetailAsync(dupUser));

        var dupEmail = await admin.PostAsJsonAsync("/api/users",
            NewUser(U17TestData.FreshUsername(), email: "Admin@Catstume.Local"));
        Assert.Equal(HttpStatusCode.Conflict, dupEmail.StatusCode);
        Assert.Equal("Email này đã được dùng cho một tài khoản khác.", await U17TestData.DetailAsync(dupEmail));
    }

    // ---------- TC-USR-06: dữ liệu không hợp lệ / quá dài ----------
    [Theory]
    [InlineData("ab", "Nhân viên", TestPassword, "Sales", "Tên đăng nhập dài 3-50 ký tự")]           // 2 ký tự
    [InlineData("LONG_USERNAME", "Nhân viên", TestPassword, "Sales", "Tên đăng nhập dài 3-50 ký tự")] // 51 ký tự
    [InlineData("uyên", "Nhân viên", TestPassword, "Sales", "Tên đăng nhập dài 3-50 ký tự")]          // có dấu
    [InlineData("nhan vien", "Nhân viên", TestPassword, "Sales", "Tên đăng nhập dài 3-50 ký tự")]     // có dấu cách
    [InlineData("", "Nhân viên", TestPassword, "Sales", "Tên đăng nhập không được để trống.")]
    [InlineData("u17test_ok", "   ", TestPassword, "Sales", "Họ tên không được để trống.")]
    [InlineData("u17test_ok", "LONG_NAME", TestPassword, "Sales", "Họ tên tối đa 100 ký tự.")]         // 101 ký tự
    [InlineData("u17test_ok", "Nhân viên", "12345", "Sales", "ít nhất 6 ký tự")]
    [InlineData("u17test_ok", "Nhân viên", "      ", "Sales", "Mật khẩu không được để trống.")]
    [InlineData("u17test_ok", "Nhân viên", "LONG_PASSWORD", "Sales", "Mật khẩu quá dài")]              // 73 byte
    [InlineData("u17test_ok", "Nhân viên", "LONG_UNICODE_PASSWORD", "Sales", "Mật khẩu quá dài")]      // 25 ký tự có dấu = 75 byte
    [InlineData("u17test_ok", "Nhân viên", TestPassword, "SuperAdmin", "Vai trò phải là một trong")]
    [InlineData("u17test_ok", "Nhân viên", TestPassword, null, "Vai trò phải là một trong")]
    [InlineData("u17test_ok", "Nhân viên", TestPassword, "Sales", "Email không đúng định dạng.", "khongphaimail")]
    [InlineData("u17test_ok", "Nhân viên", TestPassword, "Sales", "Email không đúng định dạng.", "a b@c.com")]
    [InlineData("u17test_ok", "Nhân viên", TestPassword, "Sales", "Email tối đa 100 ký tự.", "LONG_EMAIL")]  // 101 ký tự
    public async Task TC_USR_06_Create_InvalidData_Returns400(string username, string fullName, string password, string? role,
                                                              string expected, string? email = null)
    {
        if (username == "LONG_USERNAME") username = new string('a', 51);
        if (fullName == "LONG_NAME") fullName = new string('Ữ', 101);
        if (password == "LONG_PASSWORD") password = new string('p', 73);
        if (password == "LONG_UNICODE_PASSWORD") password = new string('ữ', 25);
        if (email == "LONG_EMAIL") email = new string('a', 95) + "@b.com";

        var res = await (await AsAdmin()).PostAsJsonAsync("/api/users", NewUser(username, fullName, email, password, role));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains(expected, await U17TestData.DetailAsync(res));
    }

    [Fact]
    public async Task TC_USR_07_Create_Boundary_Username50_FullName100_Password72_Accepted()
    {
        var admin = await AsAdmin();
        string username = (U17TestData.FreshUsername() + new string('x', 50))[..50];
        string password = new string('p', 72);
        var res = await admin.PostAsJsonAsync("/api/users", NewUser(username, new string('Ữ', 100), password: password));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RawLoginAsync(username, password)).StatusCode);
    }

    // ---------- TC-USR-08: khóa / mở khóa ----------
    [Fact]
    public async Task TC_USR_08_Lock_BlocksLoginAndOldToken_UnlockRestores()
    {
        var admin = await AsAdmin();
        var user = await CreateTestUserAsync(admin);
        var userClient = await ClientWithTokenOf(user.Username, TestPassword);
        Assert.Equal(HttpStatusCode.OK, (await userClient.GetAsync("/api/auth/me")).StatusCode);

        var lockRes = await admin.PutAsJsonAsync($"/api/users/{user.Id}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, lockRes.StatusCode);
        Assert.False((await lockRes.Content.ReadFromJsonAsync<UserDto>())!.IsActive);

        // Token cũ bị từ chối ngay, không phải chờ hết hạn
        Assert.Equal(HttpStatusCode.Unauthorized, (await userClient.GetAsync("/api/auth/me")).StatusCode);

        var login = await RawLoginAsync(user.Username, TestPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        Assert.Contains("khóa", await U17TestData.DetailAsync(login));

        Assert.Equal(HttpStatusCode.OK,
            (await admin.PutAsJsonAsync($"/api/users/{user.Id}/status", new { isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RawLoginAsync(user.Username, TestPassword)).StatusCode);
    }

    // ---------- TC-USR-09: Admin không tự khóa / tự đổi vai trò / tự đặt lại mật khẩu ----------
    [Fact]
    public async Task TC_USR_09_Admin_CannotLockChangeRoleOrResetSelf()
    {
        var admin = await AsAdmin();
        var me = (await admin.GetFromJsonAsync<UserDto>("/api/auth/me"))!;

        var selfLock = await admin.PutAsJsonAsync($"/api/users/{me.Id}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.BadRequest, selfLock.StatusCode);
        Assert.Equal("Bạn không thể tự khóa tài khoản của chính mình.", await U17TestData.DetailAsync(selfLock));

        var selfRole = await admin.PutAsJsonAsync($"/api/users/{me.Id}/role", new { role = "Sales" });
        Assert.Equal(HttpStatusCode.BadRequest, selfRole.StatusCode);
        Assert.Equal("Bạn không thể tự đổi vai trò của chính mình.", await U17TestData.DetailAsync(selfRole));

        var selfReset = await admin.PostAsJsonAsync($"/api/users/{me.Id}/reset-password", new { newPassword = "Moi@12345" });
        Assert.Equal(HttpStatusCode.BadRequest, selfReset.StatusCode);

        // Tài khoản admin vẫn hoạt động bình thường
        Assert.Equal(HttpStatusCode.OK, (await RawLoginAsync("admin", "Admin@123")).StatusCode);
    }

    // ---------- TC-USR-10: gán vai trò ----------
    [Fact]
    public async Task TC_USR_10_ChangeRole_RevokesOldToken_NewLoginHasNewRole()
    {
        var admin = await AsAdmin();
        var user = await CreateTestUserAsync(admin, "Sales");
        var oldClient = await ClientWithTokenOf(user.Username, TestPassword);
        Assert.Equal(HttpStatusCode.OK, (await oldClient.GetAsync("/api/customers?limit=1")).StatusCode);

        var res = await admin.PutAsJsonAsync($"/api/users/{user.Id}/role", new { role = "Warehouse" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("Warehouse", (await res.Content.ReadFromJsonAsync<UserDto>())!.Role);

        Assert.Equal(HttpStatusCode.Unauthorized, (await oldClient.GetAsync("/api/customers?limit=1")).StatusCode);

        var newClient = await ClientWithTokenOf(user.Username, TestPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await newClient.GetAsync("/api/customers?limit=1")).StatusCode);

        var bad = await admin.PutAsJsonAsync($"/api/users/{user.Id}/role", new { role = "Boss" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    // ---------- TC-USR-11: đặt lại mật khẩu ----------
    [Fact]
    public async Task TC_USR_11_ResetPassword_OldFails_NewWorks()
    {
        var admin = await AsAdmin();
        var user = await CreateTestUserAsync(admin);

        // Mật khẩu mới không hợp lệ: ngắn, toàn khoảng trắng, null, quá 72 byte (ASCII và có dấu)
        var invalid = new (string? Password, string Expected)[]
        {
            ("123", "ít nhất 6 ký tự"),
            ("        ", "Mật khẩu không được để trống."),
            (null, "Mật khẩu không được để trống."),
            (new string('p', 73), "Mật khẩu quá dài"),
            (new string('ữ', 25), "Mật khẩu quá dài"),   // 25 ký tự nhưng 75 byte UTF-8
        };
        foreach (var (pw, expected) in invalid)
        {
            var bad = await admin.PostAsJsonAsync($"/api/users/{user.Id}/reset-password", new { newPassword = pw });
            Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
            Assert.Contains(expected, await U17TestData.DetailAsync(bad));
        }
        // Các lần bị từ chối không làm đổi mật khẩu
        Assert.Equal(HttpStatusCode.OK, (await RawLoginAsync(user.Username, TestPassword)).StatusCode);

        var ok = await admin.PostAsJsonAsync($"/api/users/{user.Id}/reset-password", new { newPassword = "DatLai@456" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RawLoginAsync(user.Username, TestPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RawLoginAsync(user.Username, "DatLai@456")).StatusCode);
    }

    // ---------- TC-USR-12: body thiếu / id không tồn tại / bộ lọc sai ----------
    [Fact]
    public async Task TC_USR_12_MissingBody_NotFound_BadFilter()
    {
        var admin = await AsAdmin();
        var user = await CreateTestUserAsync(admin);

        var empty = await admin.PutAsJsonAsync($"/api/users/{user.Id}/status", new { });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Contains("Thiếu trường isActive", await U17TestData.DetailAsync(empty));
        Assert.True((await admin.GetFromJsonAsync<UserDto>($"/api/users/{user.Id}"))!.IsActive);

        var missing = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/users/{missing}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"/api/users/{missing}/status", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.PutAsJsonAsync($"/api/users/{missing}/role", new { role = "Sales" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await admin.PostAsJsonAsync($"/api/users/{missing}/reset-password", new { newPassword = "DatLai@456" })).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/users?role=Boss")).StatusCode);
        var sales = (await admin.GetFromJsonAsync<List<UserDto>>("/api/users?role=sales&isActive=true"))!;
        Assert.NotEmpty(sales);
        Assert.All(sales, u => { Assert.Equal("Sales", u.Role); Assert.True(u.IsActive); });
    }

    // ---------- TC-USR-13: tìm theo từ khóa (username / họ tên / email, không phân biệt hoa thường) ----------
    [Fact]
    public async Task TC_USR_13_Search_ByKeyword()
    {
        var admin = await AsAdmin();
        var user = await CreateTestUserAsync(admin);

        // Theo username, viết hoa
        var byUsername = (await admin.GetFromJsonAsync<List<UserDto>>($"/api/users?keyword={user.Username.ToUpperInvariant()}"))!;
        Assert.Single(byUsername);
        Assert.Equal(user.Id, byUsername[0].Id);

        // Theo họ tên (một phần, viết hoa): "KHO" chỉ có trong họ tên "Nhân viên kho", không có trong username/email
        var byName = (await admin.GetFromJsonAsync<List<UserDto>>("/api/users?keyword=KHO"))!;
        Assert.Contains(byName, u => u.Username == "warehouse");
        Assert.All(byName, u => Assert.Contains("kho", (u.Username + u.FullName + u.Email).ToLowerInvariant()));

        // Theo email: đủ 5 tài khoản demo có đuôi @catstume.local
        var byEmail = (await admin.GetFromJsonAsync<List<UserDto>>("/api/users?keyword=%40catstume.local"))!;
        Assert.True(byEmail.Count >= 5);
        Assert.All(byEmail, u => Assert.EndsWith("@catstume.local", u.Email!, StringComparison.OrdinalIgnoreCase));

        // Kết hợp từ khóa + vai trò
        var combined = (await admin.GetFromJsonAsync<List<UserDto>>("/api/users?keyword=staff&role=Sales"))!;
        Assert.Contains(combined, u => u.Username == "staff");
        Assert.All(combined, u => Assert.Equal("Sales", u.Role));

        // "%" là ký tự thường (đã escape LIKE), không phải "khớp tất cả"; từ khóa không tồn tại => rỗng
        Assert.Empty((await admin.GetFromJsonAsync<List<UserDto>>("/api/users?keyword=%25"))!);
        Assert.Empty((await admin.GetFromJsonAsync<List<UserDto>>("/api/users?keyword=khongcotaikhoannay9999"))!);
    }
}
