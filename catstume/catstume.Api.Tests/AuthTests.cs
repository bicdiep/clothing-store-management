using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using catstume.Core.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace catstume.Api.Tests;

/// <summary>
/// T19 - Test case Đăng nhập (nhóm TC-AUTH trong docs/test-cases/t19-auth-rbac-orders-test-cases.md).
/// Không đổi mật khẩu thật: các ca đổi mật khẩu chỉ kiểm tra nhánh bị từ chối trước khi ghi DB.
/// </summary>
public class AuthTests : ApiTestBase
{
    public AuthTests(WebApplicationFactory<Program> factory) : base(factory) { }

    private Task<HttpResponseMessage> Login(string? u, string? p)
        => Anonymous().PostAsJsonAsync("/api/auth/login", new { username = u, password = p });

    [Theory] // TC-AUTH-01
    [InlineData("admin", "Admin@123", "Admin")]
    [InlineData("manager", "Manager@123", "Manager")]
    [InlineData("staff", "Staff@123", "Sales")]
    [InlineData("warehouse", "Warehouse@123", "Warehouse")]
    public async Task Login_DemoAccounts_ReturnsTokenAndRole(string u, string p, string role)
    {
        var res = await Login(u, p);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = (await res.Content.ReadFromJsonAsync<LoginResponse>())!;
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        Assert.Equal("Bearer", body.TokenType);
        Assert.True(body.ExpiresIn > 0);
        Assert.Equal(role, body.User.Role);
    }

    [Fact] // TC-AUTH-02
    public async Task Login_UsernameIsCaseInsensitive()
        => Assert.Equal(HttpStatusCode.OK, (await Login("ADMIN", "Admin@123")).StatusCode);

    [Fact] // TC-AUTH-03
    public async Task Login_WrongPassword_Returns401()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Login("admin", "SaiMatKhau!1")).StatusCode);

    [Fact] // TC-AUTH-04
    public async Task Login_UnknownUser_Returns401_WithSameMessageAsWrongPassword()
    {
        var unknown = await Login("khong_ton_tai_xyz", "Admin@123");
        var wrong = await Login("admin", "SaiMatKhau!1");
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        // Không lộ việc tài khoản có tồn tại hay không: hai thông báo giống nhau
        var a = (await unknown.Content.ReadFromJsonAsync<ProblemDetailsDto>())!.Detail;
        var b = (await wrong.Content.ReadFromJsonAsync<ProblemDetailsDto>())!.Detail;
        Assert.Equal(a, b);
    }

    [Theory] // TC-AUTH-05
    [InlineData("", "Admin@123")]
    [InlineData("admin", "")]
    [InlineData("   ", "   ")]
    [InlineData(null, null)]
    public async Task Login_EmptyFields_Returns400(string? u, string? p)
        => Assert.Equal(HttpStatusCode.BadRequest, (await Login(u, p)).StatusCode);

    [Theory] // TC-AUTH-06 (chống SQL injection: truy vấn có tham số nên chỉ bị coi là sai thông tin)
    [InlineData("admin' OR '1'='1", "x")]
    [InlineData("admin'; DROP TABLE users;--", "x")]
    public async Task Login_SqlInjectionInput_Returns401NotServerError(string u, string p)
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Login(u, p)).StatusCode);

    [Fact] // TC-AUTH-07
    public async Task Me_WithValidToken_ReturnsOwnProfile()
    {
        var c = await AsSales();
        var res = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var me = (await res.Content.ReadFromJsonAsync<UserDto>())!;
        Assert.Equal("staff", me.Username, ignoreCase: true);
        Assert.Equal("Sales", me.Role);
    }

    [Fact] // TC-AUTH-08
    public async Task Me_WithoutToken_Returns401()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Anonymous().GetAsync("/api/auth/me")).StatusCode);

    [Fact] // TC-AUTH-09
    public async Task Me_WithTamperedToken_Returns401()
    {
        var c = await AsAdmin();
        var token = c.DefaultRequestHeaders.Authorization!.Parameter!;
        var tampered = token[..^3] + (token.EndsWith("AAA") ? "BBB" : "AAA");   // sửa chữ ký
        var bad = Anonymous();
        bad.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);
        Assert.Equal(HttpStatusCode.Unauthorized, (await bad.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact] // TC-AUTH-10
    public async Task ChangePassword_WithoutToken_Returns401()
    {
        var res = await Anonymous().PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = "a", newPassword = "bcdefg", confirmPassword = "bcdefg" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Theory] // TC-AUTH-11 (mọi trường hợp đều bị từ chối trước khi ghi DB)
    [InlineData("Staff@123", "12345", "12345")]            // mật khẩu mới quá ngắn
    [InlineData("Staff@123", "MatKhauMoi@1", "KhacNhau@1")] // xác nhận không khớp
    [InlineData("Staff@123", "Staff@123", "Staff@123")]    // trùng mật khẩu cũ
    [InlineData("SaiMatKhauCu", "MatKhauMoi@1", "MatKhauMoi@1")] // mật khẩu hiện tại sai
    [InlineData("", "MatKhauMoi@1", "MatKhauMoi@1")]       // thiếu mật khẩu hiện tại
    public async Task ChangePassword_InvalidInput_Returns400(string current, string next, string confirm)
    {
        var c = await AsSales();
        var res = await c.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = current, newPassword = next, confirmPassword = confirm });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }
}
