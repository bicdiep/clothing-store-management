# 🎨 CATSTUME UI/UX DESIGN SYSTEM & AGENT CODING RULES
> **Tài liệu chuẩn hóa giao diện và quy tắc bảo toàn kiến trúc hệ thống dành cho Lập trình viên và AI Agents.**  
> **Phiên bản:** v5.0 (Playful Boutique Fashion • Clean Glassmorphism • 3D Tactile Physics)  
> **Vị trí Theme tập trung:** `ms-appx:///UI/CatstumeTheme.xaml`  
> **Helpers dùng chung:** `catstume.Shared` (`DialogHelper`, `ValidationHelper`)

---

## Ⅰ. NGUYÊN TẮC BẤT DI BẤT DỊCH (STRICT BOUNDARY RULES)

> [!CAUTION]
> **QUY TẮC SỐ 1 CHO CÁC AGENT & DEVELOPER:**
> **Giao diện (UI) chỉ chịu trách nhiệm về hiển thị và trải nghiệm người dùng.**  
> **TUYỆT ĐỐI KHÔNG ĐƯỢC PHÉP thay đổi, can thiệp hoặc làm ảnh hưởng đến các logic Backend bên dưới!**

### 1. Danh sách các thành phần Backend CẤM XÂM PHẠM:
1. **Tầng Cấu hình & Kết nối CSDL (`catstume.Core`):**
   - `AppConfig.cs`: Không sửa đổi logic đọc biến môi trường `.env`.
   - `Database.cs`: Không can thiệp chuỗi kết nối Npgsql, SslMode và các hàm chuyển đổi mã lỗi `PostgresException`.
2. **Tầng Xử lý Dữ liệu & Nghiệp vụ (`Repository` & `Service`):**
   - `ProductRepository.cs`, `ProductService.cs`: Giữ nguyên logic truy vấn PostgreSQL, khóa dòng tồn kho `DeductStock`, `RestoreStock` và `InsertMovement`.
   - `CustomerRepository.cs`, `CustomerService.cs`, `OrderCustomerService.cs`: Giữ nguyên CRUD và các validation Regex.
   - `OrderService.cs`, `OrderServices.cs`: Giữ nguyên Database Transaction (tạo `orders`, `order_items`, cập nhật `product_variants` và `stock_movements`).
3. **Data Contracts / Models:**
   - Các class: `Product`, `Customer`, `OrderDraft`, `OrderLine`, `VariantInfo`, `CategoryOption`, `Money`.
   - Tuyệt đối không xóa, đổi tên thuộc tính hoặc kiểu dữ liệu đã map với schema CSDL.
4. **Không viết logic nghiệp vụ trực tiếp vào code-behind của giao diện (UI):**
   - Các thao tác dữ liệu phải thông qua Service/Repository.
   - Các thông báo popup phải qua `DialogHelper`.
   - Kiểm tra dữ liệu đầu vào form phải qua `ValidationHelper`.

---

## Ⅱ. BRAND VIBE & PHONG CÁCH THIẾT KẾ (DESIGN SYSTEM)

Catstume là ứng dụng cửa hàng thời trang mang phong cách **"Playful Boutique"** hiện đại, kết hợp giữa **Frosted Glassmorphism (Kính mờ)** và **3D Tactile Push-Buttons (Nút bấm nổi 3D có độ nảy tương tác vật lý)**.

### 1. Bảng màu chuẩn (Palette & Color Tokens)

Tất cả màu sắc đã được định nghĩa sẵn trong `CatstumeTheme.xaml`. **Luôn sử dụng `{StaticResource ...}` thay vì viết cứng mã hex!**

| Phân loại | Tên Resource Token | Mã Hex | Ý nghĩa & Vị trí sử dụng |
|---|---|---|---|
| **Primary (Chủ đạo)** | `PrimaryBrush` / `PrimaryColor` | `#FF4785` | Màu hồng kẹo ngọt (Candy Raspberry Pink) cho logo, nút chính, điểm nhấn |
| | `PrimaryDarkBrush` | `#E11D62` | Đậm hơn khi hover hoặc làm text nhấn mạnh |
| | `PrimarySoftBrush` | `#FFF0F6` | Nền hồng phấn siêu nhạt cho icon badge, container |
| | `PrimaryPaleBrush` | `#FFE4EF` | Nền badge trạng thái, viền mềm |
| **Secondary (Thứ cấp)** | `SecondaryBrush` | `#38BDF8` | Xanh pastel da trời (Pastel Sky Blue) cho chip danh mục, tag, thanh cuộn |
| | `SecondaryDarkBrush` | `#0284C7` | Xanh dương đậm cho text thông tin phụ |
| | `SecondarySoftBrush` | `#EAF6FF` | Nền xanh pastel mềm mại |
| **Nền Canvas & Card** | `AppBgBrush` / `BgMainColor` | `#F4F7FC` | Nền toàn ứng dụng (Pearl-Sky Canvas), sáng sủa, thanh lịch |
| | `GlassCardBrush` | `#EDFFFFFF` | Nền thẻ kính mờ (Frosted Glass), trong trẻo và cao cấp |
| | `GlassSidebarBrush` | `#F5FAFE` | Nền thanh điều hướng Sidebar bên trái |
| **Đường viền (Borders)** | `Glass3DBorderBrush` | `#DCE6F5` | Viền nổi 3D của Card kính (thường dùng độ dày `1.2, 1.2, 1.2, 2.8`) |
| | `Primary3DLipBrush` | `#C2185B` | Gờ đáy nổi 3D của nút bấm chính tạo cảm giác nút nổi vật lý |
| **Văn bản (Typography)** | `TextPrimaryBrush` | `#1A2138` | Màu chữ chính: Xanh đen nửa đêm (Midnight Navy), sắc nét, dễ đọc |
| | `TextSecondaryBrush` | `#4A5578` | Màu chữ phụ, mô tả ngắn |
| | `TextMutedBrush` | `#7E8BA8` | Màu chữ mờ, nhãn phụ, placeholder |
| **Accents (Điểm nhấn)** | `AccentAmberColor` | `#F59F00` | Đánh giá sao, huy hiệu Hot, cảnh báo tồn ít |
| | `AccentMintColor` | `#0CA678` | Trạng thái "Đang bán", "Hoàn thành", "Active" |
| | `AccentPeachColor` | `#FF7A59` | Giảm giá, ưu đãi đặc biệt |

### 2. Phông chữ & Kiểu chữ (Typography)

* **Font gia đình:**
  * Display / Tiêu đề: `Segoe UI Variable Display, Segoe UI` (Độ đậm: `SemiBold`, `Bold`, `ExtraBold`)
  * Body / Nội dung: `Segoe UI Variable Text, Segoe UI`
* **Quy chuẩn cỡ chữ:**
  * **Page Title:** `20 - 24px`, `FontWeight="ExtraBold"`, `Foreground="{StaticResource TextPrimaryBrush}"`
  * **Card Title / Section Header:** `16 - 18px`, `FontWeight="Bold"`
  * **Body / Data Grid Cell:** `13 - 14px`, `FontWeight="Normal"`
  * **Small Badge / Caption:** `11 - 12px`, `FontWeight="SemiBold"`

### 3. Hiệu ứng nổi 3D & Kính (Glassmorphism & 3D Tactile)

* **Bo góc (CornerRadius):**
  * Thẻ lớn (Header Panel, Main Card): `CornerRadius="18"` hoặc `CornerRadius="20"`
  * Thẻ sản phẩm / Hộp nhập liệu: `CornerRadius="14"` hoặc `CornerRadius="12"`
  * Nút bấm dạng Pill / Badge: `CornerRadius="20"` hoặc `CornerRadius="8"`
* **Độ dày viền tạo gờ nổi (3D Lip Border):**
  * Card: `BorderThickness="1.2, 1.2, 1.2, 3.0"` với `BorderBrush="{StaticResource Glass3DBorderBrush}"`
  * Nút bấm: `BorderThickness="1, 1, 1, 2.5"` với `BorderBrush="{StaticResource Primary3DLipBrush}"`
* **Hiệu ứng vật lý nút bấm (`ProductCardFactory`):**
  Khi code-behind trang khởi tạo, gắn hiệu ứng nhấn nút:
  ```csharp
  ProductCardFactory.AttachGlassElevation(MyCardBorder, 10f);
  ProductCardFactory.AttachTactilePress(MyButton, 2.2, 6f);
  ```

---

## Ⅲ. CÁC MẪU GIAO DIỆN CHUẨN (XAML CODE TEMPLATES)

Khi cộng sự hoặc AI Agent xây dựng trang mới (như `InventoryPage`, `ReportsPage`, `CategoriesPage`), hãy tuân theo các template XAML dưới đây:

### 1. Mẫu Khung Header Kính chuẩn (Standard Glass Header)
```xml
<Border Background="{StaticResource GlassCardBrush}"
        BorderBrush="{StaticResource Glass3DBorderBrush}"
        BorderThickness="1.2,1.2,1.2,3.2"
        CornerRadius="20"
        Padding="22,16">
    <Grid>
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="*"/>
            <ColumnDefinition Width="Auto"/>
        </Grid.ColumnDefinitions>

        <StackPanel Grid.Column="0" Orientation="Horizontal" Spacing="14" VerticalAlignment="Center">
            <Border Width="44" Height="44" CornerRadius="14" Background="{StaticResource PrimaryGradientBrush}">
                <FontIcon Glyph="&#xE7BF;" FontSize="20" Foreground="White"/>
            </Border>
            <StackPanel VerticalAlignment="Center">
                <StackPanel Orientation="Horizontal" Spacing="8">
                    <TextBlock Text="Tiêu Đề Trang" FontSize="18.5" FontWeight="ExtraBold" Foreground="{StaticResource TextPrimaryBrush}"/>
                    <Border Background="{StaticResource PrimaryPaleBrush}" CornerRadius="8" Padding="8,2" VerticalAlignment="Center">
                        <TextBlock Text="Phân hệ Quản lý" FontSize="11" FontWeight="Bold" Foreground="{StaticResource PrimaryDarkBrush}"/>
                    </Border>
                </StackPanel>
                <TextBlock Text="Mô tả chức năng ngắn gọn, rõ ràng ở dòng dưới" FontSize="12.5" Foreground="{StaticResource TextSecondaryBrush}"/>
            </StackPanel>
        </StackPanel>

        <!-- Nút hành động chính ở góc phải -->
        <Button x:Name="AddQuickBtn"
                Grid.Column="1"
                Style="{StaticResource PrimaryButtonStyle}"
                Height="42"
                Padding="18,0">
            <StackPanel Orientation="Horizontal" Spacing="8">
                <FontIcon Glyph="&#xE710;" FontSize="14" Foreground="White"/>
                <TextBlock Text="Thêm mới" FontSize="13.5" FontWeight="Bold" Foreground="White"/>
            </StackPanel>
        </Button>
    </Grid>
</Border>
```

### 2. Mẫu Nút Bấm Chính & Phụ (Primary & Secondary Buttons)
```xml
<!-- Nút chính (Candy Pink) -->
<Button Content="Lưu dữ liệu"
        Style="{StaticResource PrimaryButtonStyle}"
        Height="40" Padding="18,0"/>

<!-- Nút phụ (Soft Glass Pill) -->
<Button Content="Hủy bỏ"
        Style="{StaticResource SecondaryButtonStyle}"
        Height="40" Padding="16,0"/>
```

### 3. Quy chuẩn Hộp thoại (`DialogHelper` trong `catstume.Shared`)
**Nghiêm cấm `new ContentDialog()` tự do.** Hãy sử dụng `DialogHelper` để có Semaphore bảo vệ chống crash ứng dụng:
```csharp
using catstume.Shared;

// 1. Báo thành công
await DialogHelper.ShowSuccessAsync("Đã lưu dữ liệu vào hệ thống!", "Thành công", XamlRoot);

// 2. Báo lỗi
await DialogHelper.ShowErrorAsync("Không thể thực hiện do lỗi...", "Đã xảy ra lỗi", XamlRoot);

// 3. Xác nhận thao tác (Xóa / Hủy)
bool confirm = await DialogHelper.ShowConfirmAsync("Bạn có chắc chắn muốn xóa mục này?", "Xác nhận xóa", "Đồng ý", "Hủy", XamlRoot);
if (confirm)
{
    // Gọi Service backend để xóa
}
```

### 4. Quy chuẩn Kiểm tra form nhập liệu (`ValidationHelper` trong `catstume.Shared`)
Trước khi chuyển đối tượng sang Service, dùng `ValidationHelper`:
```csharp
using catstume.Shared;

var checkName = ValidationHelper.CheckRequired(txtName.Text, "Tên");
if (!checkName.IsValid)
{
    await DialogHelper.ShowErrorAsync(checkName.ErrorMessage!, "Thiếu thông tin", XamlRoot);
    return;
}
```

---

## Ⅳ. CHECKLIST DÀNH CHO AGENT / DEVELOPER TRƯỚC KHI COMMIT

- [ ] Toàn bộ màu sắc và style được lấy từ `CatstumeTheme.xaml` (`StaticResource`).
- [ ] Không chỉnh sửa file `Database.cs`, `AppConfig.cs` hay phá vỡ các transaction của `OrderService`.
- [ ] Mọi hộp thoại đều thông qua `DialogHelper` (không dùng `MessageBox` hay gọi `ShowAsync()` trần).
- [ ] File giao diện mới (XAML) được đặt trong folder `catstume/UI/` (hoặc module tương ứng).
- [ ] Đã chạy `dotnet build` và đạt **0 Error**.
