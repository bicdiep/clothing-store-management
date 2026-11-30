using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using catstume.Api.Data;
using catstume.Core.DTOs.Inventory;
using catstume.Core.DTOs.Products;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Xunit;

namespace catstume.Api.Tests;

/// <summary>
/// K16 – Automated integration tests cho module Sản phẩm, Biến thể và Tồn kho (17 endpoints).
/// Mọi bản ghi tạm tạo trong test đều được dọn sạch trong khối finally để không ảnh hưởng DB chung.
/// </summary>
public class ProductInventoryApiTests : ApiTestBase
{
    public ProductInventoryApiTests(WebApplicationFactory<Program> factory) : base(factory) { }

    // =========================================================================
    // 1. SẢN PHẨM: CRUD, TÌM KIẾM, LỌC & VALIDATION (TC-PRD)
    // =========================================================================

    [Fact] // TC-PRD-01: Thêm sản phẩm hợp lệ (chuẩn hóa khoảng trắng) & lấy chi tiết
    public async Task TC_PRD_01_CreateAndGetProduct_Valid_Returns201AndPersists()
    {
        var admin = await AsAdmin();
        int createdId = 0;
        try
        {
            var req = new CreateProductRequest
            {
                CategoryId = 1,
                Name = "  Áo khoác K16 Test  ",
                Brand = "  Catstume Lab ",
                Description = "Mô tả kiểm thử K16",
                Price = 299000m,
                ImageUrl = "https://example.com/k16.png",
                IsActive = true
            };

            var res = await admin.PostAsJsonAsync("/api/products", req);
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);

            var created = (await res.Content.ReadFromJsonAsync<ProductDto>())!;
            createdId = created.ProductId;
            Assert.True(createdId > 0);
            Assert.Equal("Áo khoác K16 Test", created.Name);
            Assert.Equal("Catstume Lab", created.Brand);
            Assert.Equal(299000m, created.Price);
            Assert.True(created.IsActive);

            var detailRes = await admin.GetAsync($"/api/products/{createdId}");
            Assert.Equal(HttpStatusCode.OK, detailRes.StatusCode);
            var detail = (await detailRes.Content.ReadFromJsonAsync<ProductDetailDto>())!;
            Assert.Equal(createdId, detail.ProductId);
            Assert.Empty(detail.Variants);
        }
        finally
        {
            await CleanupProductAsync(createdId);
        }
    }

    [Theory] // TC-PRD-02: Dữ liệu sản phẩm không hợp lệ & biên (tên rỗng, >200 ký tự, giá <= 0, giá lẻ, category <= 0)
    [InlineData("", 150000, 1)]
    [InlineData("   ", 150000, 1)]
    [InlineData("LONG_201", 150000, 1)]
    [InlineData("Áo hợp lệ", 0, 1)]
    [InlineData("Áo hợp lệ", -5000, 1)]
    [InlineData("Áo hợp lệ", 150000.5, 1)]
    [InlineData("Áo hợp lệ", 150000, 0)]
    public async Task TC_PRD_02_CreateProduct_InvalidInput_Returns400(string nameToken, decimal price, int categoryId)
    {
        var admin = await AsAdmin();
        string name = nameToken == "LONG_201" ? new string('A', 201) : nameToken;

        var res = await admin.PostAsJsonAsync("/api/products", new CreateProductRequest
        {
            CategoryId = categoryId,
            Name = name,
            Price = price,
            IsActive = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("application/problem+json", res.Content.Headers.ContentType?.MediaType);
    }

    [Fact] // TC-PRD-03: Biên tên đúng 200 ký tự hợp lệ; cập nhật sản phẩm thật và 404 khi không tồn tại
    public async Task TC_PRD_03_UpdateProduct_Boundary200AndNotFound()
    {
        var manager = await AsManager();
        int createdId = 0;
        try
        {
            string maxName = new string('K', 200);
            var createRes = await manager.PostAsJsonAsync("/api/products", new CreateProductRequest
            {
                CategoryId = 1,
                Name = maxName,
                Price = 1000m,
                IsActive = true
            });
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var created = (await createRes.Content.ReadFromJsonAsync<ProductDto>())!;
            createdId = created.ProductId;
            Assert.Equal(200, created.Name.Length);

            var updateRes = await manager.PutAsJsonAsync($"/api/products/{createdId}", new UpdateProductRequest
            {
                CategoryId = 1,
                Name = "Áo K16 Đã Cập Nhật",
                Price = 250000m,
                IsActive = true
            });
            Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
            var updated = (await updateRes.Content.ReadFromJsonAsync<ProductDto>())!;
            Assert.Equal("Áo K16 Đã Cập Nhật", updated.Name);
            Assert.Equal(250000m, updated.Price);

            var missingRes = await manager.PutAsJsonAsync("/api/products/9999999", new UpdateProductRequest
            {
                CategoryId = 1,
                Name = "Không tồn tại",
                Price = 100000m,
                IsActive = true
            });
            Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
        }
        finally
        {
            await CleanupProductAsync(createdId);
        }
    }

    [Fact] // TC-PRD-04: Soft delete & đổi trạng thái bởi Warehouse (thành công), Sales bị 403
    public async Task TC_PRD_04_DeleteAndSetStatus_SoftDeletesAndRespectsRbac()
    {
        var admin = await AsAdmin();
        var warehouse = await AsWarehouse();
        var sales = await AsSales();
        int createdId = 0;
        try
        {
            var createRes = await admin.PostAsJsonAsync("/api/products", new CreateProductRequest
            {
                CategoryId = 1,
                Name = "SP K16 Status Test",
                Price = 180000m,
                IsActive = true
            });
            createRes.EnsureSuccessStatusCode();
            createdId = (await createRes.Content.ReadFromJsonAsync<ProductDto>())!.ProductId;

            // DELETE -> soft delete (Inactive), vẫn get lại được theo id
            var delRes = await admin.DeleteAsync($"/api/products/{createdId}");
            Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
            var detailAfterDel = (await admin.GetFromJsonAsync<ProductDetailDto>($"/api/products/{createdId}"))!;
            Assert.False(detailAfterDel.IsActive);

            // Warehouse được phép mở bán lại qua PUT /status
            var whStatusRes = await warehouse.PutAsJsonAsync($"/api/products/{createdId}/status", new { isActive = true });
            Assert.Equal(HttpStatusCode.OK, whStatusRes.StatusCode);
            var detailAfterRestore = (await admin.GetFromJsonAsync<ProductDetailDto>($"/api/products/{createdId}"))!;
            Assert.True(detailAfterRestore.IsActive);

            // Sales không có quyền đổi trạng thái -> 403
            var salesStatusRes = await sales.PutAsJsonAsync($"/api/products/{createdId}/status", new { isActive = false });
            Assert.Equal(HttpStatusCode.Forbidden, salesStatusRes.StatusCode);

            // Id không tồn tại -> 404
            Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync("/api/products/9999999")).StatusCode);
        }
        finally
        {
            await CleanupProductAsync(createdId);
        }
    }

    [Fact] // TC-PRD-05: Tìm kiếm & lọc đa tiêu chí, lấy danh mục, và tìm không có kết quả
    public async Task TC_PRD_05_SearchAndFilter_ReturnsMatchingProductsOrEmpty()
    {
        var sales = await AsSales();

        var categories = await sales.GetFromJsonAsync<List<CategoryOptionDto>>("/api/products/categories");
        Assert.NotNull(categories);
        Assert.True(categories.Count >= 5);

        var filtered = await sales.GetFromJsonAsync<List<ProductDto>>(
            "/api/products?keyword=tote&minPrice=100000&maxPrice=200000&isActive=true");
        Assert.NotNull(filtered);
        Assert.Contains(filtered, p => p.Name.Contains("Túi tote", StringComparison.OrdinalIgnoreCase));
        Assert.All(filtered, p =>
        {
            Assert.InRange(p.Price, 100000m, 200000m);
            Assert.True(p.IsActive);
        });

        var empty = await sales.GetFromJsonAsync<List<ProductDto>>("/api/products?keyword=xyzxyz_k16_not_found");
        Assert.NotNull(empty);
        Assert.Empty(empty);
    }

    // =========================================================================
    // 2. BIẾN THỂ SẢN PHẨM: CRUD, CHỐNG TRÙNG & BẢO VỆ FK (TC-VAR)
    // =========================================================================

    [Fact] // TC-VAR-01: Thêm biến thể tồn đầu = 0, sửa biến thể giữ nguyên tồn, xóa biến thể chưa giao dịch
    public async Task TC_VAR_01_VariantLifecycle_CreateUpdateDelete()
    {
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K16 Variant Lifecycle");
            string sku = $"K16-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

            var createRes = await admin.PostAsJsonAsync($"/api/products/{productId}/variants", new CreateVariantRequest
            {
                Sku = sku,
                Size = "M",
                Color = "Đen"
            });
            Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
            var variant = (await createRes.Content.ReadFromJsonAsync<ProductVariantDto>())!;
            Assert.Equal(0, variant.StockQuantity);

            // Nhập tạm 5 để test Update không đụng stock_qty -> sửa màu -> kiểm tra tồn vẫn giữ 5 (hoặc test khi chưa có movement trước rồi mới nhập)
            var updateRes = await admin.PutAsJsonAsync($"/api/products/{productId}/variants/{variant.VariantId}", new UpdateVariantRequest
            {
                Sku = sku + "U",
                Size = "L",
                Color = "Xanh"
            });
            Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
            var updated = (await updateRes.Content.ReadFromJsonAsync<ProductVariantDto>())!;
            Assert.Equal("L", updated.Size);
            Assert.Equal("Xanh", updated.Color);
            Assert.Equal(0, updated.StockQuantity);

            var getVar = await admin.GetAsync($"/api/variants/{variant.VariantId}");
            Assert.Equal(HttpStatusCode.OK, getVar.StatusCode);

            var delRes = await admin.DeleteAsync($"/api/products/{productId}/variants/{variant.VariantId}");
            Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/variants/{variant.VariantId}")).StatusCode);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Fact] // TC-VAR-02: Chặn thiếu trường, vượt độ dài, trùng SKU và trùng size+màu (không phân biệt hoa thường)
    public async Task TC_VAR_02_CreateVariant_ValidationAndDuplicateGuard_Returns400()
    {
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K16 Variant Guard");
            string sku = $"K16G-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

            // Thiếu SKU / Size / Color -> 400
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/products/{productId}/variants",
                new CreateVariantRequest { Sku = "", Size = "M", Color = "Đen" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/products/{productId}/variants",
                new CreateVariantRequest { Sku = sku + "X", Size = "", Color = "Đen" })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync($"/api/products/{productId}/variants",
                new CreateVariantRequest { Sku = sku + "Y", Size = "M", Color = new string('C', 31) })).StatusCode);

            // Tạo biến thể gốc M / Đen
            var okRes = await admin.PostAsJsonAsync($"/api/products/{productId}/variants", new CreateVariantRequest
            {
                Sku = sku,
                Size = "M",
                Color = "Đen"
            });
            Assert.Equal(HttpStatusCode.Created, okRes.StatusCode);

            // Trùng SKU khác size/màu (không phân biệt hoa thường) -> 400
            var dupSkuRes = await admin.PostAsJsonAsync($"/api/products/{productId}/variants", new CreateVariantRequest
            {
                Sku = sku.ToLowerInvariant(),
                Size = "XL",
                Color = "Trắng"
            });
            Assert.Equal(HttpStatusCode.BadRequest, dupSkuRes.StatusCode);

            // Trùng (size, color) không phân biệt hoa thường -> 400
            var dupComboRes = await admin.PostAsJsonAsync($"/api/products/{productId}/variants", new CreateVariantRequest
            {
                Sku = sku + "2",
                Size = "m",
                Color = "đen"
            });
            Assert.Equal(HttpStatusCode.BadRequest, dupComboRes.StatusCode);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Fact] // TC-VAR-03: Chặn xóa biến thể đã có giao dịch (stock_movements / order_items)
    public async Task TC_VAR_03_DeleteVariant_InUse_Returns400()
    {
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K16 Variant InUse");
            string sku = $"K16U-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

            var varRes = await admin.PostAsJsonAsync($"/api/products/{productId}/variants", new CreateVariantRequest
            {
                Sku = sku,
                Size = "S",
                Color = "Be"
            });
            varRes.EnsureSuccessStatusCode();
            var variant = (await varRes.Content.ReadFromJsonAsync<ProductVariantDto>())!;

            // Nhập kho để phát sinh stock_movements
            var rxRes = await admin.PostAsJsonAsync("/api/inventory/receive", new ReceiveStockRequest
            {
                VariantId = variant.VariantId,
                Quantity = 3,
                Note = "Test K16"
            });
            Assert.Equal(HttpStatusCode.OK, rxRes.StatusCode);

            var delRes = await admin.DeleteAsync($"/api/products/{productId}/variants/{variant.VariantId}");
            Assert.Equal(HttpStatusCode.BadRequest, delRes.StatusCode);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    // =========================================================================
    // 3. TỒN KHO & CẢNH BÁO TỒN THẤP (TC-INV)
    // =========================================================================

    [Fact] // TC-INV-01: Nhập kho tăng tồn + ghi stock_movements ('Import'); chặn SL <= 0 và variantId không tồn tại
    public async Task TC_INV_01_ReceiveStock_ValidAndInvalid()
    {
        var warehouse = await AsWarehouse();
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K16 Receive Test");
            var variant = await CreateTempVariantAsync(admin, productId, "S", "Đen");

            var rxRes = await warehouse.PostAsJsonAsync("/api/inventory/receive", new ReceiveStockRequest
            {
                VariantId = variant.VariantId,
                Quantity = 5,
                Note = "Nhập test K16"
            });
            Assert.Equal(HttpStatusCode.OK, rxRes.StatusCode);
            var rxBody = (await rxRes.Content.ReadFromJsonAsync<StockOperationResultDto>())!;
            Assert.Equal(5, rxBody.NewStockQuantity);

            var movements = await warehouse.GetFromJsonAsync<List<StockMovementDto>>($"/api/inventory/movements?variantId={variant.VariantId}&limit=10");
            Assert.NotNull(movements);
            Assert.Contains(movements, m => m.Reason == "Import" && m.ChangeQuantity == 5);

            // Biên: 0 và -5 bị từ chối -> 400
            Assert.Equal(HttpStatusCode.BadRequest, (await warehouse.PostAsJsonAsync("/api/inventory/receive",
                new ReceiveStockRequest { VariantId = variant.VariantId, Quantity = 0 })).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await warehouse.PostAsJsonAsync("/api/inventory/receive",
                new ReceiveStockRequest { VariantId = variant.VariantId, Quantity = -5 })).StatusCode);

            // Variant không tồn tại -> 404
            Assert.Equal(HttpStatusCode.NotFound, (await warehouse.PostAsJsonAsync("/api/inventory/receive",
                new ReceiveStockRequest { VariantId = 9999999, Quantity = 2 })).StatusCode);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Fact] // TC-INV-02: Điều chỉnh kiểm kê ('Adjustment') & biên target = hiện tại không ghi thêm movement = 0
    public async Task TC_INV_02_AdjustStock_ValidBoundaryAndNegativeTarget()
    {
        var warehouse = await AsWarehouse();
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K16 Adjust Test");
            var variant = await CreateTempVariantAsync(admin, productId, "M", "Trắng");

            await warehouse.PostAsJsonAsync("/api/inventory/receive", new ReceiveStockRequest { VariantId = variant.VariantId, Quantity = 10 });

            // Kiểm kê từ 10 -> 6 (chênh lệch -4)
            var adjRes = await warehouse.PostAsJsonAsync("/api/inventory/adjust", new AdjustStockRequest
            {
                VariantId = variant.VariantId,
                TargetStock = 6,
                Note = "Kiểm kê K16"
            });
            Assert.Equal(HttpStatusCode.OK, adjRes.StatusCode);
            Assert.Equal(6, (await adjRes.Content.ReadFromJsonAsync<StockOperationResultDto>())!.NewStockQuantity);

            var movements1 = await warehouse.GetFromJsonAsync<List<StockMovementDto>>($"/api/inventory/movements?variantId={variant.VariantId}&limit=10");
            Assert.Contains(movements1!, m => m.Reason == "Adjustment" && m.ChangeQuantity == -4);

            // Kiểm kê bằng đúng tồn hiện tại (6 -> 6): thành công, không thêm dòng change_qty = 0
            int countBefore = movements1!.Count;
            var sameRes = await warehouse.PostAsJsonAsync("/api/inventory/adjust", new AdjustStockRequest
            {
                VariantId = variant.VariantId,
                TargetStock = 6
            });
            Assert.Equal(HttpStatusCode.OK, sameRes.StatusCode);
            var movements2 = await warehouse.GetFromJsonAsync<List<StockMovementDto>>($"/api/inventory/movements?variantId={variant.VariantId}&limit=10");
            Assert.Equal(countBefore, movements2!.Count);

            // Tồn thực tế âm -> 400
            Assert.Equal(HttpStatusCode.BadRequest, (await warehouse.PostAsJsonAsync("/api/inventory/adjust",
                new AdjustStockRequest { VariantId = variant.VariantId, TargetStock = -1 })).StatusCode);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Fact] // TC-INV-03: Cảnh báo tồn thấp theo ngưỡng (<= threshold), loại SP Inactive và chặn ngưỡng âm
    public async Task TC_INV_03_LowStock_ThresholdBoundaryAndInactiveExclusion()
    {
        var warehouse = await AsWarehouse();
        var admin = await AsAdmin();
        int activeProdId = 0;
        int inactiveProdId = 0;
        try
        {
            activeProdId = await CreateTempProductAsync(admin, "SP K16 LowStock Active");
            var vAt5 = await CreateTempVariantAsync(admin, activeProdId, "S", "Đen");
            var vAt6 = await CreateTempVariantAsync(admin, activeProdId, "M", "Đen");
            await warehouse.PostAsJsonAsync("/api/inventory/receive", new ReceiveStockRequest { VariantId = vAt5.VariantId, Quantity = 5 });
            await warehouse.PostAsJsonAsync("/api/inventory/receive", new ReceiveStockRequest { VariantId = vAt6.VariantId, Quantity = 6 });

            // Sản phẩm ngưng bán có tồn 0 -> không được cảnh báo
            inactiveProdId = await CreateTempProductAsync(admin, "SP K16 LowStock Inactive", isActive: false);
            var vInactive = await CreateTempVariantAsync(admin, inactiveProdId, "L", "Đen");

            var low5 = await warehouse.GetFromJsonAsync<List<InventoryItemDto>>("/api/products/low-stock?threshold=5");
            Assert.NotNull(low5);
            Assert.Contains(low5, i => i.VariantId == vAt5.VariantId);
            Assert.DoesNotContain(low5, i => i.VariantId == vAt6.VariantId);
            Assert.DoesNotContain(low5, i => i.VariantId == vInactive.VariantId);

            // Ngưỡng âm -> 400
            Assert.Equal(HttpStatusCode.BadRequest, (await warehouse.GetAsync("/api/products/low-stock?threshold=-1")).StatusCode);
        }
        finally
        {
            await CleanupProductAsync(activeProdId);
            await CleanupProductAsync(inactiveProdId);
        }
    }

    // =========================================================================
    // 4. PHÂN QUYỀN 4 VAI TRÒ & 401/403 TRÊN MODULE SẢN PHẨM/KHO (TC-RBAC-SP)
    // =========================================================================

    [Fact] // TC-RBAC-SP-01: Token sai chữ ký trả 401; Sales & Warehouse không sửa được SP/Biến thể; Sales không thao tác kho
    public async Task TC_RBAC_SP_InvalidTokenAndRoleMatrix_EnforcedByServer()
    {
        var invalidClient = Anonymous();
        invalidClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid.jwt.signature");
        Assert.Equal(HttpStatusCode.Unauthorized, (await invalidClient.GetAsync("/api/products")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await invalidClient.GetAsync("/api/inventory")).StatusCode);

        var sales = await AsSales();
        var warehouse = await AsWarehouse();

        // Sales & Warehouse bị chặn CRUD Products & Variants (403)
        Assert.Equal(HttpStatusCode.Forbidden, (await warehouse.PutAsJsonAsync("/api/products/25", new UpdateProductRequest { CategoryId = 1, Name = "X", Price = 1000 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await warehouse.PostAsJsonAsync("/api/products/25/variants", new CreateVariantRequest { Sku = "X", Size = "M", Color = "Đen" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sales.PutAsJsonAsync("/api/products/25/variants/1", new UpdateVariantRequest { Sku = "X", Size = "M", Color = "Đen" })).StatusCode);

        // Sales bị chặn low-stock (403); Warehouse được phép (200)
        Assert.Equal(HttpStatusCode.Forbidden, (await sales.GetAsync("/api/products/low-stock?threshold=5")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await warehouse.GetAsync("/api/products/low-stock?threshold=5")).StatusCode);
    }

    // =========================================================================
    // K17: HỒI QUY CÁC LỖI TỪ KIỂM THỬ CHÉO
    // =========================================================================

    [Theory]
    [InlineData(false, 1_000_000_000_000_000L, 1, null)] // BUG-K-01
    [InlineData(true, 1_000_000_000_000L, 1, null)]
    [InlineData(false, 150000L, 999999, null)] // BUG-K-02
    [InlineData(true, 150000L, 999999, null)]
    [InlineData(false, 150000L, 1, "ftp://a/b.png")] // BUG-K-03
    [InlineData(true, 150000L, 1, "ftp://a/b.png")]
    public async Task K17_ProductWrite_InvalidInput_Returns400(bool update, long price, int categoryId, string? imageUrl)
    {
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            var request = new CreateProductRequest
            {
                CategoryId = categoryId,
                Name = "SP K17 Invalid",
                Price = price,
                ImageUrl = imageUrl
            };

            if (update)
                productId = await CreateTempProductAsync(admin, "SP K17 Original");

            using var response = update
                ? await admin.PutAsJsonAsync($"/api/products/{productId}", request)
                : await admin.PostAsJsonAsync("/api/products", request);

            if (!update && response.StatusCode == HttpStatusCode.Created)
                productId = (await response.Content.ReadFromJsonAsync<ProductDto>())!.ProductId;

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            if (update)
            {
                var product = await admin.GetFromJsonAsync<ProductDetailDto>($"/api/products/{productId}");
                Assert.Equal("SP K17 Original", product!.Name);
                Assert.Equal(150000m, product.Price);
                Assert.Equal(1, product.CategoryId);
                Assert.Null(product.ImageUrl);
            }
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Fact]
    public async Task K17_ProductWrite_AcceptsMaxPriceAndHttpImage()
    {
        var admin = await AsAdmin();
        int productId = 0;
        try
        {
            var request = new CreateProductRequest
            {
                CategoryId = 1,
                Name = "SP K17 Max Price",
                Price = 999_999_999_999m,
                ImageUrl = " https://example.com/k17.png "
            };
            using var created = await admin.PostAsJsonAsync("/api/products", request);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            productId = (await created.Content.ReadFromJsonAsync<ProductDto>())!.ProductId;

            request.ImageUrl = "http://example.com/k17.png";
            using var updated = await admin.PutAsJsonAsync($"/api/products/{productId}", request);
            Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

            var product = await admin.GetFromJsonAsync<ProductDetailDto>($"/api/products/{productId}");
            Assert.Equal(999_999_999_999m, product!.Price);
            Assert.Equal(request.ImageUrl, product.ImageUrl);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Fact] // BUG-K-04
    public async Task K17_CreateVariant_UnknownProduct_Returns404()
    {
        var admin = await AsAdmin();
        using var response = await admin.PostAsJsonAsync("/api/products/999999/variants", new CreateVariantRequest
        {
            Sku = $"K17-{Guid.NewGuid():N}",
            Size = "M",
            Color = "Đen"
        });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact] // BUG-K-05
    public async Task K17_ReceiveStock_ConcurrentReceiptsAtLimit_OnlyOneCommits()
    {
        var admin = await AsAdmin();
        var warehouse = await AsWarehouse();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K17 Stock Limit");
            var variant = await CreateTempVariantAsync(admin, productId, "M", "Đen");
            using var setup = await warehouse.PostAsJsonAsync("/api/inventory/receive",
                new ReceiveStockRequest { VariantId = variant.VariantId, Quantity = 1 });
            setup.EnsureSuccessStatusCode();

            using var overflow = await warehouse.PostAsJsonAsync("/api/inventory/receive",
                new ReceiveStockRequest { VariantId = variant.VariantId, Quantity = int.MaxValue });
            Assert.Equal(HttpStatusCode.BadRequest, overflow.StatusCode);

            var request = new ReceiveStockRequest { VariantId = variant.VariantId, Quantity = int.MaxValue - 1 };
            var responses = await Task.WhenAll(
                warehouse.PostAsJsonAsync("/api/inventory/receive", request),
                warehouse.PostAsJsonAsync("/api/inventory/receive", request));
            using var first = responses[0];
            using var second = responses[1];
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.BadRequest);

            var persisted = await warehouse.GetFromJsonAsync<ProductVariantDto>($"/api/variants/{variant.VariantId}");
            Assert.Equal(int.MaxValue, persisted!.StockQuantity);
            var movements = await warehouse.GetFromJsonAsync<List<StockMovementDto>>($"/api/inventory/movements?variantId={variant.VariantId}");
            Assert.Equal(2, movements!.Count);
            Assert.Single(movements, m => m.ChangeQuantity == int.MaxValue - 1);
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    [Theory] // BUG-K-06
    [InlineData(false)]
    [InlineData(true)]
    public async Task K17_StockMovement_RejectsLongNoteWithoutChangingStock(bool adjust)
    {
        var admin = await AsAdmin();
        var warehouse = await AsWarehouse();
        int productId = 0;
        try
        {
            productId = await CreateTempProductAsync(admin, "SP K17 Movement Note");
            var variant = await CreateTempVariantAsync(admin, productId, "M", "Đen");
            string boundaryNote = string.Concat(Enumerable.Repeat("🧥", 300));

            using var accepted = await PostMovementAsync($" {boundaryNote} ", 1);
            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
            using var rejected = await PostMovementAsync(new string('a', 5000), 2);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

            var persisted = await warehouse.GetFromJsonAsync<ProductVariantDto>($"/api/variants/{variant.VariantId}");
            Assert.Equal(1, persisted!.StockQuantity);
            var movements = await warehouse.GetFromJsonAsync<List<StockMovementDto>>($"/api/inventory/movements?variantId={variant.VariantId}");
            Assert.Equal(boundaryNote, Assert.Single(movements!).Note);

            Task<HttpResponseMessage> PostMovementAsync(string note, int quantity) => adjust
                ? warehouse.PostAsJsonAsync("/api/inventory/adjust", new AdjustStockRequest
                    { VariantId = variant.VariantId, TargetStock = quantity, Note = note })
                : warehouse.PostAsJsonAsync("/api/inventory/receive", new ReceiveStockRequest
                    { VariantId = variant.VariantId, Quantity = quantity, Note = note });
        }
        finally
        {
            await CleanupProductAsync(productId);
        }
    }

    // =========================================================================
    // HELPERS
    // =========================================================================

    private static async Task<int> CreateTempProductAsync(HttpClient admin, string name, bool isActive = true)
    {
        var res = await admin.PostAsJsonAsync("/api/products", new CreateProductRequest
        {
            CategoryId = 1,
            Name = name,
            Price = 150000m,
            IsActive = isActive
        });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<ProductDto>())!.ProductId;
    }

    private static async Task<ProductVariantDto> CreateTempVariantAsync(HttpClient admin, int productId, string size, string color)
    {
        string sku = $"K16T-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        var res = await admin.PostAsJsonAsync($"/api/products/{productId}/variants", new CreateVariantRequest
        {
            Sku = sku,
            Size = size,
            Color = color
        });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<ProductVariantDto>())!;
    }

    private static async Task CleanupProductAsync(int productId)
    {
        if (productId <= 0) return;
        await using var conn = await new DbConnectionFactory().OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();

        const string sql = @"
            DELETE FROM stock_movements WHERE variant_id IN (SELECT variant_id FROM product_variants WHERE product_id = @pid);
            DELETE FROM product_variants WHERE product_id = @pid;
            DELETE FROM products WHERE product_id = @pid;";
        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("pid", productId);
        await cmd.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }
}
