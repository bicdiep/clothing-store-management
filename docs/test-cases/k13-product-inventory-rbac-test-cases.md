# BẢNG TEST CASE PHÂN QUYỀN RBAC MODULE SẢN PHẨM & TỒN KHO [Task K13]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Catstume – Quản lý cửa hàng quần áo (Kiến trúc 3 tầng)
- **Người thực hiện:** Nguyễn Đình Trung Kiên (MSSV: 24120195)
- **Mã công việc:** K13 – Phân quyền Sản phẩm, Tồn kho
- **Ngày kiểm thử:** 17/11/2026
- **Môi trường:** `catstume.Api` (.NET 8, `http://localhost:5000`) kết nối Supabase PostgreSQL chung (đã chạy migration `002_final.sql`), kiểm thử gọi HTTP trực tiếp (không qua UI) bằng 4 tài khoản demo: `admin` (`Admin`), `manager` (`Manager`), `staff` (`Sales`), `warehouse` (`Warehouse`).

---

## 1. Tổng hợp kết quả kiểm thử

| Phạm vi | Tổng lượt kiểm tra | Pass | Fail | Tỷ lệ đạt |
| :--- | :---: | :---: | :---: | :---: |
| Ma trận 17 endpoints × 6 trạng thái xác thực (`NoToken`, `InvalidToken`, `Admin`, `Manager`, `Sales`, `Warehouse`) | 102 | 102 | 0 | 100% |
| Kiểm thử bổ sung trên sản phẩm thật (`productId = 25`, khôi phục trạng thái gốc sau khi test) | 4 | 4 | 0 | 100% |
| **Tổng cộng** | **106** | **106** | **0** | **100%** |

---

## 2. Ma trận kết quả HTTP thực tế theo từng Endpoint (17 endpoints)

> Ghi chú: Với các endpoint ghi (`POST`/`PUT`/`DELETE`) dùng cho kiểm tra quyền qua cổng `[Authorize]`, các vai trò **được phép** gửi ID không tồn tại (`999999`) hoặc payload kiểm tra để xác nhận request đã vượt qua tầng phân quyền vào tới Controller (`400`/`404`, không bị `401`/`403`) mà không tạo dữ liệu rác trên Supabase chung; các vai trò **không được phép** bị chặn ngay tại middleware Authorization (`403`, `Content-Type: application/problem+json`). Riêng `PUT /api/products/25/status` và `DELETE /api/products/25` được chạy trực tiếp trên bản ghi thật `productId = 25` (sau đó khôi phục `isActive = true`).

| Mã | Endpoint | Policy | Không token | Token sai | Admin | Manager | Sales | Warehouse |
| :-: | :--- | :--- | :-: | :-: | :-: | :-: | :-: | :-: |
| E01 | `GET /api/products` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E02 | `GET /api/products/25` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E03 | `GET /api/products/categories` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E04 | `POST /api/products` | `AdminOrManager` | 401 | 401 | 400 (qua quyền) | 400 (qua quyền) | **403** | **403** |
| E05 | `PUT /api/products/999999` | `AdminOrManager` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | **403** |
| E06 | `DELETE /api/products/999999` | `AdminOrManager` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | **403** |
| E07 | `PUT /api/products/999999/status` | `InventoryStaff` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | 404 (qua quyền) |
| E08 | `GET /api/products/low-stock?threshold=10` | `InventoryStaff` | 401 | 401 | 200 | 200 | **403** | 200 |
| E09 | `GET /api/variants/174` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E10 | `GET /api/products/25/variants` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E11 | `POST /api/products/999999/variants` | `AdminOrManager` | 401 | 401 | 400 (qua quyền) | 400 (qua quyền) | **403** | **403** |
| E12 | `PUT /api/products/999999/variants/999999` | `AdminOrManager` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | **403** |
| E13 | `DELETE /api/products/999999/variants/999999` | `AdminOrManager` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | **403** |
| E14 | `GET /api/inventory` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E15 | `GET /api/inventory/movements?limit=5` | `AllRoles` | 401 | 401 | 200 | 200 | 200 | 200 |
| E16 | `POST /api/inventory/receive` | `InventoryStaff` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | 404 (qua quyền) |
| E17 | `POST /api/inventory/adjust` | `InventoryStaff` | 401 | 401 | 404 (qua quyền) | 404 (qua quyền) | **403** | 404 (qua quyền) |

---

## 3. Bảng Test Case chi tiết theo chuẩn cuối kỳ

| Test case | Mục tiêu | Input | Expected result | Actual result | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **RBAC-SP-01** | Chặn mọi request không có JWT Token | Gọi cả 17 endpoints Products, Variants, Inventory không gửi header `Authorization` | Cả 17/17 endpoints trả `401 Unauthorized` với `Content-Type: application/problem+json` | Cả 17/17 endpoints trả `401`, `application/problem+json` | **PASS** |
| **RBAC-SP-02** | Chặn mọi request gửi JWT Token sai chữ ký / giả mạo | Gọi cả 17 endpoints với `Authorization: Bearer invalid.jwt.token.signature` | Cả 17/17 endpoints trả `401 Unauthorized` với `application/problem+json` | Cả 17/17 endpoints trả `401`, `application/problem+json` | **PASS** |
| **RBAC-SP-03** | Warehouse xóa sản phẩm trực tiếp qua API bị chặn (Tiêu chí "Xong khi" K13) | Token `warehouse`, gọi `DELETE /api/products/25` | Trả `403 Forbidden` (`application/problem+json`), sản phẩm `#25` không bị thay đổi | Trả `403` (`application/problem+json`), sản phẩm `#25` giữ nguyên `isActive = true` | **PASS** |
| **RBAC-SP-04** | Warehouse không được thêm/sửa sản phẩm hoặc CRUD biến thể | Token `warehouse`, gọi `POST /api/products`, `PUT /api/products/999999`, `POST/PUT/DELETE /api/products/999999/variants` | Cả 5 endpoints trả `403 Forbidden` (`application/problem+json`) | Cả 5 endpoints đều trả `403` (`application/problem+json`) | **PASS** |
| **RBAC-SP-05** | Warehouse được cập nhật tình trạng sản phẩm | Token `warehouse`, gọi `PUT /api/products/25/status` với `{"isActive": false}` rồi khôi phục `{"isActive": true}` | Cả 2 request trả `200 OK`, trạng thái sản phẩm cập nhật và khôi phục đúng | Request 1 trả `200`, Request 2 trả `200`, kiểm tra `GET /api/products/25` có `isActive = true` | **PASS** |
| **RBAC-SP-06** | Warehouse được xem cảnh báo tồn thấp và thao tác nhập/điều chỉnh tồn kho | Token `warehouse`, gọi `GET /api/products/low-stock?threshold=10`, `POST /api/inventory/receive`, `POST /api/inventory/adjust` | `low-stock` trả `200 OK`; `receive` và `adjust` vượt qua `[Authorize]` (không bị `401`/`403`) | `low-stock` trả `200`; `receive` và `adjust` với `variantId=999999` qua quyền vào repository trả `404` | **PASS** |
| **RBAC-SP-07** | Sales chỉ được xem sản phẩm, biến thể, tồn kho và lịch sử kho | Token `staff`, gọi 7 endpoint `GET` (`products`, `products/25`, `products/categories`, `variants/174`, `products/25/variants`, `inventory`, `inventory/movements`) | Cả 7/7 endpoints trả `200 OK` | Cả 7/7 endpoints trả `200 OK` | **PASS** |
| **RBAC-SP-08** | Sales bị chặn mọi thao tác ghi sản phẩm, đổi tình trạng, biến thể, tồn kho và cảnh báo tồn thấp | Token `staff`, gọi 10 endpoints (`POST/PUT/DELETE /api/products`, `PUT /api/products/25/status`, `GET /api/products/low-stock`, `POST/PUT/DELETE variants`, `POST /api/inventory/receive`, `POST /api/inventory/adjust`) | Cả 10/10 endpoints trả `403 Forbidden` (`application/problem+json`) | Cả 10/10 endpoints trả `403` (`application/problem+json`) | **PASS** |
| **RBAC-SP-09** | Admin và Manager có toàn quyền trên 17 endpoints Sản phẩm, Biến thể, Tồn kho | Token `admin` và `manager`, gọi đủ 17 endpoints | Mọi endpoint `GET` trả `200 OK`; mọi endpoint ghi đều vượt qua `[Authorize]` (không có `401`/`403`) | Cả `Admin` (17/17) và `Manager` (17/17) đều đạt kết quả kỳ vọng | **PASS** |
