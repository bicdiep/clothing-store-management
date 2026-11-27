# D15 – Hướng dẫn chạy test Danh mục, Báo cáo & Postman

> **Người phụ trách:** Dương Thị Bích Diệp (Task D15) · **Dành cho:** cả nhóm, người chấm đồ án muốn chạy lại
> **Bảng kết quả kiểm thử:**
> - Bảng test Danh mục, Báo cáo & UI: [test-cases/d15-categories-reports-ui-test-cases.md](test-cases/d15-categories-reports-ui-test-cases.md)
> - Báo cáo test chéo module Uyên: [test-cases/d15-cross-test-uyen-modules-report.md](test-cases/d15-cross-test-uyen-modules-report.md)
> - Hướng dẫn & ma trận Postman: [test-cases/d15-postman-reports-guide.md](test-cases/d15-postman-reports-guide.md)
> - File Postman Collection: [postman/Catstume-Reports.postman_collection.json](postman/Catstume-Reports.postman_collection.json)

Có 3 phương thức kiểm thử độc lập:

| Cách | Dùng khi | Cần bật API? | Cần bật WinUI? | Thời gian |
| :--- | :--- | :---: | :---: | :---: |
| **A. Test tự động xUnit (`dotnet test`)** | Kiểm nhanh sau khi sửa code, lấy số liệu khách quan cho bảng kiểm thử | Không (TestServer chạy in-memory) | Không | ~45 giây |
| **B. Postman Collection** | Chụp minh chứng, demo phản hồi HTTP status (200, 401, 403), schema JSON | Có (`http://localhost:5000`) | Không | ~30 giây |
| **C. WinUI 3 Desktop App** | Kiểm thử trực quan giao diện, ẩn/hiện nút theo phân quyền RBAC, trải nghiệm người dùng | Có | Có | ~3–5 phút |

---

## 1. Chuẩn bị (làm một lần)

| Việc | Cách kiểm tra |
| :--- | :--- |
| .NET SDK 8.0 trở lên | `dotnet --list-sdks` |
| File `.env` ở **thư mục gốc repo** | Có chuỗi kết nối PostgreSQL Supabase chung |
| DB đã chạy migration `002_final.sql` + `seed.sql` của U15 | Đủ 10 danh mục, 25 đơn hàng (có 2 đơn `Cancelled`), 14 khách hàng |
| 5 tài khoản demo đăng nhập được | `admin/Admin@123`, `manager/Manager@123`, `staff/Staff@123`, `staff2/Staff2@123`, `warehouse/Warehouse@123` |

---

## 2. Cách A – Test tự động xUnit (`dotnet test`)

Chạy toàn bộ các ca kiểm thử Danh mục và Báo cáo trong dự án `catstume.Api.Tests`:

```bash
cd catstume
dotnet test catstume.Api.Tests --filter "FullyQualifiedName~CategoryApiTests|FullyQualifiedName~ReportApiTests"
```

**Các file test tương ứng:**
- Danh mục: `catstume/catstume.Api.Tests/CategoryApiTests.cs` (13 tests)
- Báo cáo: `catstume/catstume.Api.Tests/ReportApiTests.cs` (15 tests)

**Kết quả kỳ vọng:** `Passed!  - Failed: 0, Passed: 28` (100% Pass).

---

## 3. Cách B – Kiểm thử tự động bằng Postman Collection

1. Mở Postman Desktop $\rightarrow$ chọn **Import** $\rightarrow$ chọn file `docs/postman/Catstume-Reports.postman_collection.json`.
2. Khởi chạy Web API server:
   ```bash
   cd catstume/catstume.Api
   dotnet run --urls=http://localhost:5000
   ```
3. Chạy Collection Runner trên collection **Catstume - Reports & Categories API Test Collection (Task D15)**.

**Kết quả kỳ vọng:**
- **24/24 requests** hoàn thành.
- **36/36 test assertions (pm.test)** đạt trạng thái **PASS (100%)**.

---

## 4. Cách C – Kiểm thử giao diện WinUI 3

1. Mở ứng dụng WinUI 3 Catstume.
2. Đăng nhập lần lượt 3 vai trò để đối chiếu giao diện:
   - **`admin` hoặc `manager`:** Thấy nút **Thêm danh mục**, nút **Sửa**, **Xóa**; xem đầy đủ giao diện **Thống kê & Báo cáo Toàn hệ thống** (4 KPI, doanh thu ngày/tháng, top bán chạy).
   - **`staff` (Sales):** Nút **Thêm danh mục** và các nút **Sửa**, **Xóa** tự động ẩn; trang Báo cáo tự động chuyển sang chế độ **Báo cáo Doanh số Cá nhân**.
   - **`warehouse` (Thủ kho):** Giao diện Danh mục ở chế độ Read-Only; menu Báo cáo hiển thị thông báo từ chối truy cập (Access Denied).
