using System;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using catstume.Core.DTOs.Categories;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace catstume.Api.Tests;

/// <summary>
/// Task D15 – Unit / Integration Tests cho Module Danh mục (CategoriesController).
/// Kiểm thử phân quyền RBAC, các ràng buộc dữ liệu, giá trị biên và toàn vẹn CSDL.
/// </summary>
public class CategoryApiTests : ApiTestBase
{
    public CategoryApiTests(WebApplicationFactory<Program> factory) : base(factory) { }

    // ---------- 401: Chưa đăng nhập ----------
    [Fact]
    public async Task NoToken_GetAllCategories_Returns401()
    {
        var res = await Anonymous().GetAsync("/api/categories");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task NoToken_CreateCategory_Returns401()
    {
        var req = new CreateCategoryRequest { Name = "Test NoToken", Description = "Test" };
        var res = await Anonymous().PostAsJsonAsync("/api/categories", req);
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task InvalidToken_Categories_Returns401()
    {
        var client = Anonymous();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "invalid.token.fake");
        var res = await client.GetAsync("/api/categories");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    // ---------- 200 / 201: Admin / Manager thao tác hợp lệ ----------
    [Fact]
    public async Task TC_CAT_01_Admin_CreateAndUpdateCategory_Success()
    {
        var client = await AsAdmin();
        string uniqueName = "Test-Cat-" + Guid.NewGuid().ToString("N")[..8];
        var createReq = new CreateCategoryRequest { Name = uniqueName, Description = "Mô tả test tự động" };

        // 1. Create
        var postRes = await client.PostAsJsonAsync("/api/categories", createReq);
        Assert.Equal(HttpStatusCode.Created, postRes.StatusCode);
        var created = await postRes.Content.ReadFromJsonAsync<CategoryDto>();
        Assert.NotNull(created);
        Assert.Equal(uniqueName, created.Name);

        // 2. Update
        var updateReq = new UpdateCategoryRequest { Name = uniqueName + "-Upd", Description = "Đã cập nhật", IsActive = true };
        var putRes = await client.PutAsJsonAsync($"/api/categories/{created.CategoryId}", updateReq);
        Assert.Equal(HttpStatusCode.NoContent, putRes.StatusCode);

        // 3. Clean up (Delete)
        var delRes = await client.DeleteAsync($"/api/categories/{created.CategoryId}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
    }

    [Fact]
    public async Task TC_CAT_04_AllRoles_CanGetCategories()
    {
        var adminClient = await AsAdmin();
        var salesClient = await AsSales();
        var whClient = await AsWarehouse();

        Assert.Equal(HttpStatusCode.OK, (await adminClient.GetAsync("/api/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await salesClient.GetAsync("/api/categories")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await whClient.GetAsync("/api/categories")).StatusCode);
    }

    // ---------- 400: Dữ liệu không hợp lệ & Giá trị biên ----------
    [Fact]
    public async Task TC_CAT_06_Admin_CreateCategory_EmptyName_Returns400()
    {
        var client = await AsAdmin();
        var req = new CreateCategoryRequest { Name = "", Description = "Test" };
        var res = await client.PostAsJsonAsync("/api/categories", req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task TC_CAT_08_Admin_CreateCategory_DuplicateName_Returns400()
    {
        var client = await AsAdmin();
        // Lấy danh mục đầu tiên có sẵn
        var listRes = await client.GetFromJsonAsync<CategoryDto[]>("/api/categories");
        Assert.NotNull(listRes);
        Assert.NotEmpty(listRes);

        var req = new CreateCategoryRequest { Name = listRes[0].Name, Description = "Trùng tên" };
        var res = await client.PostAsJsonAsync("/api/categories", req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task TC_CAT_09_DeleteCategory_WithProducts_Returns400()
    {
        var client = await AsAdmin();
        // Tìm một danh mục đang có sản phẩm liên kết
        var listRes = await client.GetFromJsonAsync<CategoryDto[]>("/api/categories");
        Assert.NotNull(listRes);
        var catWithProducts = Array.Find(listRes, c => c.ProductCount > 0);

        if (catWithProducts != null)
        {
            var res = await client.DeleteAsync($"/api/categories/{catWithProducts.CategoryId}");
            Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        }
    }

    [Fact]
    public async Task TC_CAT_10_Admin_CreateCategory_Name1Char_Returns400()
    {
        var client = await AsAdmin();
        var req = new CreateCategoryRequest { Name = "A", Description = "1 ký tự" };
        var res = await client.PostAsJsonAsync("/api/categories", req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    // ---------- 403: Phân quyền RBAC (Sales & Warehouse bị chặn) ----------
    [Fact]
    public async Task TC_CAT_15_Sales_CreateCategory_Returns403()
    {
        var client = await AsSales();
        var req = new CreateCategoryRequest { Name = "Test Sales", Description = "Test" };
        var res = await client.PostAsJsonAsync("/api/categories", req);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TC_CAT_16_Warehouse_CreateCategory_Returns403()
    {
        var client = await AsWarehouse();
        var req = new CreateCategoryRequest { Name = "Test WH", Description = "Test" };
        var res = await client.PostAsJsonAsync("/api/categories", req);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TC_CAT_17_Sales_DeleteCategory_Returns403()
    {
        var client = await AsSales();
        var res = await client.DeleteAsync("/api/categories/9999");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task TC_CAT_17b_Warehouse_DeleteCategory_Returns403()
    {
        var client = await AsWarehouse();
        var res = await client.DeleteAsync("/api/categories/9999");
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }
}
