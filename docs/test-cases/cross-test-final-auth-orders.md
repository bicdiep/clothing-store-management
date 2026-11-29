# BÁO CÁO KIỂM THỬ CHÉO VÒNG 2 (CUỐI KỲ): MODULE ĐĂNG NHẬP, PHÂN QUYỀN & ĐƠN HÀNG [K16]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Catstume – Quản lý cửa hàng quần áo (Kiến trúc 3 tầng)
- **Người kiểm thử độc lập (Vòng 2):** Nguyễn Đình Trung Kiên (MSSV: 24120195)
- **Người phát triển module:** Lê Huỳnh Anh Thư (Leader – Tasks T12–T19)
- **Phạm vi kiểm thử:**
  - Server API: `AuthController.cs`, `OrdersController.cs`, `OrderRepository.cs`, `OrderPricing.cs`, `AuthPolicies.cs`, `ExceptionHandlingMiddleware.cs`
  - Client WinUI 3: `ApiClient.cs`, `AuthService.cs`, `LoginPage.xaml.cs`, `ApiOrderService.cs`, `OrderServices.cs`, `OrdersPage.xaml.cs`, `CreateOrderPage.xaml.cs`, `OrderPermissions.cs`
- **Ngày thực hiện:** 27/11/2026
- **Phương pháp:**
  1. Gọi HTTP API trực tiếp qua Postman / Newman (`Catstume-Auth.postman_collection.json`, `Catstume-Orders.postman_collection.json`) với đủ 4 vai trò (`admin`, `manager`, `staff`, `warehouse`).
  2. Chạy toàn bộ bộ kiểm thử tự động `catstume.Api.Tests` (`dotnet test`).
  3. Rà soát mã nguồn phía WinUI 3 client để kiểm tra việc loại bỏ kết nối DB trực tiếp và đồng bộ phân quyền giao diện.

---

## 1. Tổng hợp kết quả kiểm thử API & Automated Tests

| Phương thức kiểm thử | Phạm vi | Tổng số ca / Assertions | Pass | Fail | Kết luận |
|---|---| :---: | :---: | :---: | :--- |
| **Newman / Postman (Auth)** | `Catstume-Auth.postman_collection.json` (18 requests) | 28 assertions | 28 | 0 | **PASS 100%** |
| **Newman / Postman (Orders)** | `Catstume-Orders.postman_collection.json` (39 requests) | 48 assertions | 48 | 0 | **PASS 100%** |
| **Automated xUnit (`dotnet test`)** | `OrderPricingTests` (18), `OrderStatusRulesTests` (21), `AuthTests` (22), `RbacMatrixTests` (33), `RoleAccessTests` (12), `OrderValidationTests` (27), `OrderFlowTests` (2) | 135 tests | 135 | 0 | **PASS 100%** |
| **Build WinUI Client (`catstume.csproj`)** | `dotnet build -p:Platform=x64` | 1 solution target | 1 | 0 | **0 Error(s)** |

---

## 2. Bảng Test Case kiểm thử chéo (API trực tiếp & Nghiệp vụ 4 vai trò)

| Test case | Mục tiêu | Input | Expected result | Actual result | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **XT2-AUTH-01** | Đăng nhập đủ 4 tài khoản demo & lấy JWT | `POST /api/auth/login` với `admin`, `manager`, `staff`, `warehouse` | `200 OK`, có JWT Bearer, `expiresIn > 0`, trả đúng role | Cả 4 tài khoản trả `200 OK`, đúng role và JWT hợp lệ | **PASS** |
| **XT2-AUTH-02** | Chặn đăng nhập sai mật khẩu, tài khoản không tồn tại & SQL injection | `SaiMatKhau!1`, `khong_ton_tai_xyz`, `admin' OR '1'='1` | `401 Unauthorized` (không phải `500`), thông báo thống nhất | Cả 3 ca trả `401 Unauthorized` (`application/problem+json`) | **PASS** |
| **XT2-AUTH-03** | Chặn gọi API khi thiếu token / token sửa chữ ký | `GET /api/auth/me`, `GET /api/orders`, `POST /api/orders` không token hoặc token giả | `401 Unauthorized` | Trả `401 Unauthorized` trên toàn bộ endpoint | **PASS** |
| **XT2-AUTH-04** | Chặn đổi mật khẩu sai quy tắc (không ghi DB) | Mật khẩu mới 5 ký tự, xác nhận sai, trùng mật khẩu cũ, mật khẩu cũ sai | `400 Bad Request` | Cả 4 ca trả `400 Bad Request`, mật khẩu demo giữ nguyên | **PASS** |
| **XT2-ORD-01** | Luồng đầy đủ: Sales tạo đơn → trừ tồn → xem chi tiết → đổi trạng thái → Manager hủy → hoàn tồn | `staff` tạo 2 SP → `PUT Confirmed` → `manager` `POST /cancel` | Tạo `201` (`Pending`), tồn giảm 2, `createdBy` ghi từ JWT, hủy `204` hoàn lại đúng tồn | Toàn bộ luồng chạy khớp 100%, tồn kho quay về đúng giá trị cũ | **PASS** |
| **XT2-ORD-02** | Không thể vượt quyền hủy đơn (Sales) hoặc tạo/sửa/hủy (Warehouse) | `staff` gọi `POST /cancel`; `warehouse` gọi `POST /orders`, `PUT /status`, `POST /cancel` | Tất cả trả `403 Forbidden` | Server chặn trả `403 Forbidden` (`application/problem+json`) | **PASS** |
| **XT2-ORD-03** | Cô lập phạm vi dữ liệu `Sales` (chỉ thấy đơn mình lập) | `staff` gọi `GET /api/orders` và `GET/PUT` đơn do `admin` tạo | `GET /orders` chỉ có đơn của `staff`; `GET/PUT` đơn người khác trả `404` | Danh sách chỉ có 1 `createdBy`; xem/sửa đơn khác trả `404` | **PASS** |
| **XT2-ORD-04** | Chặn nhảy cóc trạng thái, hủy qua `PUT /status` & hủy lặp 2 lần | `Pending → Completed`, `PUT status="Cancelled"`, gọi `POST /cancel` lần 2 | Tất cả trả `400 Bad Request`; tồn kho chỉ hoàn đúng 1 lần | Cả 3 ca trả `400 Bad Request`, tồn kho giữ chuẩn xác | **PASS** |
| **XT2-ORD-05** | Biên dữ liệu đơn hàng & rollback transaction khi vượt tồn | Đơn rỗng, SL `0`/`-1`, `variantId` `0`/không tồn tại, `paymentMethod="bitcoin"`, ghi chú `301` ký tự, đặt `tồn + 1` | Tất cả trả `400 Bad Request`; tồn kho không đổi | Toàn bộ ca biên trả `400`, không tạo đơn rác | **PASS** |
| **XT2-ORD-06** | Kiểm tra lọc khoảng ngày & trạng thái đơn | `?status=abc`, `fromDate > toDate`, `fromDate == toDate` | Trạng thái/ngày sai trả `400`; `fromDate == toDate` trả `200` | Trả đúng `400`, `400`, `200` | **PASS** |
| **XT2-CLI-01** | Kiểm tra kiến trúc 3 tầng & phân quyền trên code Client WinUI 3 | Rà soát `OrderServices.cs`, `ApiOrderService.cs`, `OrderPermissions.cs`, `AuthService.cs`, `LoginPage.xaml.cs` | Đơn hàng & Đăng nhập gọi 100% qua `ApiClient`, không mở Npgsql trực tiếp; `OrderPermissions` khớp ma trận quyền | Đạt: `OrderServices.Orders = new ApiOrderService()`, `LoginPage` dùng `AuthService` + DPAPI, `OrderPermissions` khớp server | **PASS** |

---

## 3. Ghi nhận rà soát kỹ thuật (Non-blocking Observations)

1. **Client WinUI đã chuyển các luồng hoạt động sang API, nhưng vẫn còn file/package legacy từ giữa kỳ:**
   - Trong `catstume/catstume/` vẫn còn tồn tại các class cũ (`Core/Database.cs`, `Products/ProductRepository.cs`, `Categories/CategoryRepository.cs`, `Reports/ReportRepository.cs`) và gói `Npgsql` trong `catstume.csproj` (hiện `OrderServices.Orders` đã trỏ qua `ApiOrderService`, các màn hình chính đều gọi `*ApiService`).
   - **Đề xuất (`T20`):** Trước khi đóng gói nộp bài cuối kỳ, trưởng nhóm rà xóa các class `Database` / `*Repository` cũ ở tầng client và gỡ reference `Npgsql` khỏi `catstume.csproj` để đáp ứng sạch tuyệt đối tiêu chí *"Client không còn truy cập trực tiếp DB"*.
2. **Cổng mặc định trong `Catstume-Auth.postman_collection.json`:**
   - Mô tả và biến `baseUrl` mặc định đang ghi `http://localhost:6117` (cổng IIS Express), trong khi `dotnet run --project catstume/catstume.Api` mặc định lắng nghe ở `http://localhost:5000` (theo `launchSettings.json`). Khi chạy Newman cần truyền `--env-var "baseUrl=http://localhost:5000"` (hoặc sửa biến `baseUrl` trong Postman khi chạy thực tế). Đây chỉ là lưu ý cấu hình cổng, không phải lỗi API.

---

## 4. Kết luận nghiệm thu chéo vòng 2

- **Phía API & Server Logic (`T14`, `T15`, `T16`, `T17`):** **ĐẠT 100%** qua kiểm thử trực tiếp bằng Postman/Newman (`28/28` Auth, `48/48` Orders) và `135/135` automated tests (`dotnet test`). Bảo mật JWT, kiểm quyền 4 vai trò ở server, cô lập dữ liệu `Sales` và transaction trừ/hoàn tồn kho hoạt động chính xác, không phát hiện lỗi chặn nghiệm thu.
- **Lưu ý bổ sung:** Khi hoàn tất thao tác bấm tay kiểm tra giao diện WinUI 3 (`LoginPage`, `OrdersPage`, `CreateOrderPage`) bằng 4 vai trò trên desktop, có thể đóng trọn vẹn vòng 2.
