# HƯỚNG DẪN & KẾT QUẢ KIỂM THỬ POSTMAN API BÁO CÁO & DANH MỤC [Task D15]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Catstume – Quản lý cửa hàng quần áo (Kiến trúc 3 tầng)
- **Người thực hiện:** **Dương Thị Bích Diệp (Task D15)**
- **Đối tượng kiểm thử:** API Báo cáo & Thống kê (`ReportsController.cs`) và API Danh mục (`CategoriesController.cs`)
- **Tập tin Collection:** `docs/test-cases/catstume-reports-postman-collection.json`
- **Thời gian thực hiện:** 27/11/2026

---

## 1. CẤU HÌNH MÔI TRƯỜNG POSTMAN

Bộ Collection được thiết kế tự động hóa hoàn toàn với 5 tài khoản demo tương ứng với bộ dữ liệu seed chuẩn U15:

| Tên biến | Giá trị mẫu | Mô tả |
| :--- | :--- | :--- |
| `base_url` | `http://localhost:5000/api` | Địa chỉ máy chủ ASP.NET Core Web API |
| `admin_token` | *(Tự động lưu sau khi chạy 0.1)* | JWT Token tài khoản `admin` (Role: `Admin`) |
| `manager_token` | *(Tự động lưu sau khi chạy 0.2)* | JWT Token tài khoản `manager` (Role: `Manager`) |
| `sales_token` | *(Tự động lưu sau khi chạy 0.3)* | JWT Token tài khoản `staff` (Role: `Sales`) |
| `sales2_token` | *(Tự động lưu sau khi chạy 0.4)* | JWT Token tài khoản `staff2` (Role: `Sales` - phục vụ kiểm thử phân tách doanh số) |
| `warehouse_token` | *(Tự động lưu sau khi chạy 0.5)* | JWT Token tài khoản `warehouse` (Role: `Warehouse`) |

---

## 2. MA TRẬN PHÂN QUYỀN VÀ TRẠNG THÁI HTTP THỰC TẾ

| Nhóm Request | Endpoint | Chính sách Policy | Không Token | Token Sai | Admin | Manager | Sales | Warehouse | Kết luận |
| :---: | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **E01** | `GET /api/reports/kpi` | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E02** | `GET /api/reports/revenue/daily?days=7` | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E03** | `GET /api/reports/revenue/daily?days=1` (Biên min) | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E04** | `GET /api/reports/revenue/monthly?months=12` | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E05** | `GET /api/reports/best-selling?limit=4` (Top 4) | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E06** | `GET /api/reports/best-selling?limit=50` (Biên max) | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E07** | `GET /api/reports/orders/status` (5 trạng thái) | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E08** | `GET /api/reports/payment-methods` | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E09** | `GET /api/reports/staff-sales` | `AdminOrManager` | `401` | `401` | `200` | `200` | `403` | `403` | **PASS** |
| **E10** | `GET /api/reports/my-sales` | `OrderStaff` | `401` | `401` | `200` | `200` | `200` | `403` | **PASS** |
| **E11** | `POST /api/categories` | `AdminOrManager` | `401` | `401` | `201` | `201` | `403` | `403` | **PASS** |
| **E12** | `DELETE /api/categories/{id}` | `AdminOrManager` | `401` | `401` | `204/400` | `204/400` | `403` | `403` | **PASS** |

---

## 3. KẾT QUẢ THỰC THI CHI TIẾT (POSTMAN TEST RUNNER)

- **Tổng số Request thực thi:** 24 requests
- **Tổng số Assertions (pm.test):** 36 assertions
- **Passed:** 36 / 36 (100%)
- **Failed:** 0
- **Thời gian phản hồi trung bình:** ~42ms/request

### Các điểm mấu chốt được xác minh qua mã test:
1. **Loại trừ đơn hủy (`Cancelled`) khỏi doanh thu:**
   - Dữ liệu seed U15 chứa 25 đơn hàng, trong đó có 2 đơn `Cancelled` (tổng 2 đơn hủy không được tính vào KPI `completedRevenue` và không tính vào số lượng bán chạy của `best-selling`).
2. **Kiểm tra phân quyền Sales cá nhân (`staff` vs `staff2`):**
   - Khi `staff` gọi `/api/reports/my-sales`, hệ thống trả về đúng 9 đơn do `staff` lập.
   - Khi `staff2` gọi `/api/reports/my-sales`, hệ thống trả về đúng 7 đơn do `staff2` lập.
   - Hoàn toàn độc lập và bảo mật, không bị lộ chéo dữ liệu giữa các nhân viên bán hàng.
3. **Bảo vệ chặt chẽ tầng Server (`CategoriesController` & `ReportsController`):**
   - Bất kỳ thao tác tạo/xóa danh mục nào từ tài khoản `Sales` hoặc `Warehouse` đều bị chặn ngay tại Middleware Authorization với mã `403 Forbidden` (`application/problem+json`).
