# U15 – Seed dữ liệu cuối kỳ

File: [`catstume/catstume/database/seed.sql`](../catstume/catstume/database/seed.sql)

## 1. Yêu cầu và kết quả

| Yêu cầu (phiếu giao việc) | Seed hiện tại |
|---|---|
| 4 tài khoản demo (admin, manager, staff, warehouse) | 5 tài khoản: thêm `staff2` (Sales) để demo "Sales chỉ thấy đơn của mình" |
| ≥ 5 danh mục | 10 |
| ≥ 20 sản phẩm | 25 (1 sản phẩm `Inactive`), 175 biến thể |
| ≥ 10 khách hàng | 14 (#13 chưa có đơn, #14 đang ngưng) |
| ≥ 20 đơn, nhiều trạng thái, nhiều nhân viên lập | 25 đơn: Completed 9, Confirmed 5, Shipping 5, Pending 4, Cancelled 2 |

Người lập đơn (`orders.created_by`): `staff` 9, `staff2` 7, `manager` 5, `admin` 4, `warehouse` 0 (Warehouse không có quyền lập đơn).
Đơn D021–D025 nằm trong tháng 11/2026 để báo cáo theo tháng hiện tại có dữ liệu. `order_id` 1–25 khớp mã D001–D025 (ghi trong `note`).

## 2. Tài khoản demo

| Tài khoản | Mật khẩu | Vai trò |
|---|---|---|
| `admin` | `Admin@123` | Admin |
| `manager` | `Manager@123` | Manager |
| `staff` | `Staff@123` | Sales |
| `staff2` | `Staff2@123` | Sales |
| `warehouse` | `Warehouse@123` | Warehouse |

Mật khẩu băm bằng `crypt(..., gen_salt('bf', 11))` của pgcrypto, tạo hash `$2a$11$` giống T14 (`BCrypt.Verify` của API kiểm tra được trực tiếp).

## 3. Cách seed xử lý bảng `users`

- **Không** `TRUNCATE users`, vì `ai_audit_logs` tham chiếu `users` (RESTRICT) và để giữ tài khoản cả nhóm tự tạo.
- 5 tài khoản demo được `INSERT ... ON CONFLICT (LOWER(username)) DO UPDATE`: nếu đã có thì đặt lại mật khẩu, vai trò, họ tên, email về mặc định và mở khóa. Vì vậy chạy seed xong là đăng nhập demo chắc chắn được.
- Xóa các tài khoản test còn sót từ U13 (`u13_test_%`), trừ tài khoản đã có nhật ký AI.

## 4. Thứ tự chạy

| Tình huống | Thứ tự |
|---|---|
| DB mới | `schema.sql` → `seed.sql` |
| DB giữa kỳ (chưa có `users`) | `migrations/002_final.sql` → `seed.sql` |
| Chỉ muốn nạp lại dữ liệu mẫu | `seed.sql` |

Nếu chưa có bảng `users` hoặc cột `orders.created_by`, seed dừng ngay với thông báo cần chạy script nào trước.

## 5. Tự kiểm tra trong script

Toàn bộ seed chạy trong một transaction. Nếu một trong các điều kiện sau sai, script báo lỗi và rollback:

- mọi SKU khai báo đều vào được `product_variants`, mọi SKU trong đơn đều tồn tại;
- đủ 25 đơn / 50 dòng chi tiết; tổng tiền đơn khớp chi tiết; lịch sử kho khớp tồn cuối;
- tồn lũy kế của mọi biến thể không âm ở bất kỳ thời điểm nào, và dòng nhập đầu kỳ nằm trước đơn đầu tiên (2026-09-04 08:00);
- đạt ngưỡng tối thiểu (5 danh mục, 20 sản phẩm, 10 khách, 20 đơn) và có đủ 5 trạng thái đơn;
- mọi đơn có người lập, ít nhất 3 người lập khác nhau, không có đơn do Warehouse lập;
- 5 tài khoản demo tồn tại, đang mở, đúng vai trò và đăng nhập được bằng mật khẩu mặc định.

Cuối script in ra bảng số lượng và bảng số đơn theo từng người lập.

## 6. Kết quả chạy thử

Chạy trên PostgreSQL trong bộ nhớ (PGlite 0.5, có pgcrypto):

| # | Kịch bản | Kết quả |
|---|---|---|
| 1 | DB trống: `schema.sql` → `seed.sql` | OK – users 5, categories 10, products 25, variants 175, customers 14, orders 25, order_items 50, stock_movements 227 |
| 2 | Chạy `seed.sql` lần 2 | OK – số liệu y hệt lần 1 |
| 3 | Chạy `002_final.sql` sau seed | OK – không thay đổi dữ liệu |
| 4 | Schema giữa kỳ → `seed.sql` luôn | Báo lỗi "Thiếu bảng users…", không nạp gì |
| 5 | Schema giữa kỳ → `002_final.sql` → `seed.sql` | OK |
| 6 | `staff` bị đổi mật khẩu + khóa + đổi vai trò, có `u13_test_1` và một tài khoản khác → chạy seed | `staff` về lại Sales, mở khóa, `Staff@123` đúng; `u13_test_1` bị xóa; tài khoản khác giữ nguyên |

Test T18 `Sales_SeesOnlyOwnOrders` vẫn đúng: `staff` chỉ thấy 9 đơn của mình, không thấy đơn của `staff2`.

## 7. Sửa theo review PR #55 (Kiên)

| Góp ý | Cách sửa |
|---|---|
| 2.1, 2.2 – README và instructions.txt chưa đồng bộ | Ghi 9 bảng; query kiểm tra đếm thêm 5 tài khoản demo |
| 2.3 – Dòng `Import` đầu kỳ có `created_at = NOW()`, nằm sau các đơn | Đặt 08:00 một ngày trước đơn đầu tiên (2026-09-04) |
| 2.4 – `APP-NAVY-S` (tồn 0) nằm trong đơn hủy D014 nên bị tồn âm 1 trong 1 giờ | D014 đổi dòng này sang `APP-NAVY-M` (cùng giá, tổng đơn không đổi). `APP-NAVY-S` vẫn tồn 0 cho TC-ORD-05 và AI-LIVE-02 |

Thêm kiểm tra tồn lũy kế không âm vào cuối seed. Trước khi sửa D014, kiểm tra này báo lỗi đúng ở `APP-NAVY-S`; sau khi sửa thì seed chạy qua ở mọi kịch bản trong mục 6.
