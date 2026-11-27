# BẢNG TEST CASE KHÁCH HÀNG, NGƯỜI DÙNG & DATABASE [Task U17]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Catstume – Quản lý cửa hàng quần áo (Kiến trúc 3 tầng)
- **Người thực hiện:** Nguyễn Thanh Hạ Uyên (MSSV: 24120243)
- **Mã công việc:** U17 – Test case & Postman (phụ thuộc U16)
- **Xong khi:** Bảng test có Actual và Pass/Fail
- **Ngày kiểm thử:** 26/11/2026
- **Môi trường:** `catstume.Api` (.NET 8) kết nối Supabase PostgreSQL chung (đã chạy `002_final.sql` + `seed.sql` của U15). Gọi HTTP trực tiếp (không qua UI) bằng 4 tài khoản demo: `admin` (Admin), `manager` (Manager), `staff` (Sales), `warehouse` (Warehouse).

> **Hướng dẫn chạy lại từ đầu đến dọn dữ liệu, kèm lỗi thường gặp:** [task-u17-test-run-guide.md](../task-u17-test-run-guide.md)

Mỗi test case trong bảng có **test tự động tương ứng** (tên hàm bắt đầu bằng mã test case), nên cột *Actual result* là kết quả chạy thật, không phải điền tay:

| Phạm vi | File test tự động | Postman |
| :--- | :--- | :--- |
| Khách hàng (`TC-CUS-xx`) | [CustomerApiTests.cs](../../catstume/catstume.Api.Tests/CustomerApiTests.cs) | Thư mục `1. Khách hàng` |
| Người dùng (`TC-USR-xx`) | [UserManagementApiTests.cs](../../catstume/catstume.Api.Tests/UserManagementApiTests.cs) | Thư mục `2. Người dùng (chỉ Admin)` |
| Database (`TC-DB-xx`) | [DbConstraintTests.cs](../../catstume/catstume.Api.Tests/DbConstraintTests.cs) | – (SQL trực tiếp) |

---

## 1. Tổng hợp kết quả kiểm thử

| Phạm vi | Số test case | Lượt kiểm tra (gồm các biến thể dữ liệu) | Pass | Fail | Tỷ lệ đạt |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Khách hàng | 17 | 45 | 45 | 0 | 100% |
| Người dùng | 13 | 38 | 38 | 0 | 100% |
| Database | 10 | 19 | 19 | 0 | 100% |
| **Tổng xUnit** | **40** | **102** | **102** | **0** | **100%** |
| Postman collection (chạy tuần tự) | – | 91 request | 91 | 0 | 100% |

Chạy cả bộ test API của nhóm sau khi thêm U17: **137/137 pass** (35 test cũ của T18, U16 + 102 test mới), không test cũ nào bị ảnh hưởng.

---

## 2. Test case Khách hàng (`/api/customers`)

Quyền theo ma trận: Admin, Manager, Sales được dùng; Warehouse nhận `403`.

| Test case | Mục tiêu | Input | Expected result | Actual result | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **TC-CUS-01** | Thêm khách đầy đủ, chuẩn hóa dữ liệu, xóa hẳn khách chưa có đơn | Sales `POST` `{"fullName":"  Phạm Thị Lan  ","phone":"0981 234-567",...}` → `DELETE /api/customers/{id}` | `201`, header `Location` trỏ tới khách mới; họ tên đã trim; SĐT lưu dạng `0981234567`; `isActive = true`. `DELETE` trả `{"deleted": true}`, sau đó `GET` trả `404` | `201`, Location đúng, họ tên/SĐT đã chuẩn hóa; `DELETE` trả `deleted: true`; `GET` trả `404` | **PASS** |
| **TC-CUS-02** | Thêm khách chỉ có trường bắt buộc | Manager `POST` `{"fullName":"Võ Minh Khoa","phone":"098xxxxxxx"}` | `201`; `email`, `address` là chuỗi rỗng | `201`, `email = ""`, `address = ""` | **PASS** |
| **TC-CUS-03** | Chặn họ tên rỗng | `fullName` = `""` / `"   "` / `null` (3 lượt) | `400`, detail "Họ tên không được để trống." | Cả 3 lượt `400`, đúng thông báo | **PASS** |
| **TC-CUS-04** | **[Dữ liệu dài]** Biên độ dài họ tên | `fullName` 101 ký tự `A`; `fullName` 100 ký tự có dấu `Ữ` | 101 ký tự: `400` "Họ tên tối đa 100 ký tự."; 100 ký tự có dấu: `201` (VARCHAR đếm ký tự, không đếm byte) | 101 → `400` đúng thông báo; 100 → `201` | **PASS** |
| **TC-CUS-05** | **[Dữ liệu dài]** Biên độ dài địa chỉ | `address` 301 ký tự; `address` 300 ký tự | 301: `400` "Địa chỉ tối đa 300 ký tự."; 300: `201` | 301 → `400`; 300 → `201` | **PASS** |
| **TC-CUS-06** | Chặn email sai / quá dài | `khongphaimailgmail`; `a@b`; email 101 ký tự (3 lượt) | `400`, "Email không hợp lệ..." hoặc "Email tối đa 100 ký tự." | Cả 3 lượt `400`, đúng thông báo | **PASS** |
| **TC-CUS-07** | Chặn SĐT sai định dạng | `123456789`; `09123456789`; `0912abc456`; `091234567٨` (chữ số Ả Rập); `+84912345678` (5 lượt) | `400` "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0." – chữ số Unicode bị chặn ở API, không để DB báo lỗi `500` | Cả 5 lượt `400`, đúng thông báo | **PASS** |
| **TC-CUS-08** | **[SĐT trùng]** Thêm khách với SĐT đã có | `phone` = `0900000001` và `0900 000 001` (có dấu cách) | `409` "Số điện thoại này đã thuộc về một khách hàng khác." (SĐT được chuẩn hóa trước khi so trùng) | Cả 2 lượt `409`, đúng thông báo | **PASS** |
| **TC-CUS-09** | **[SĐT trùng]** Sửa SĐT sang SĐT của khách khác | `PUT /api/customers/{id}` với `phone = 0900000002`; sau đó sửa email hợp lệ | `409`, SĐT cũ giữ nguyên; lần sửa email hợp lệ trả `200` | `409`, `GET` lại thấy SĐT cũ; sửa email `200` | **PASS** |
| **TC-CUS-10** | Mã khách không tồn tại | `GET`/`PUT`/`DELETE /api/customers/999999`, `/999999/orders`, `/999999/spending` | Cả 5 endpoint `404` | Cả 5 trả `404` | **PASS** |
| **TC-CUS-11** | Tìm kiếm, lọc, giới hạn | `keyword=0900000001`; `keyword=MINH ANH` (viết hoa); `keyword=<mã khách>`; `keyword=%`; từ khóa không tồn tại; `isActive=false`; `limit=1`; `limit=100000`; `limit=0` | Theo SĐT: đúng 1 khách Nguyễn Minh Anh; theo tên: khớp không phân biệt hoa thường; theo mã: có khách đúng mã; `%` không khớp tất cả (đã escape LIKE) → rỗng; không tồn tại → rỗng; chỉ khách ngưng; `limit=1` → 1 dòng; `limit=100000` → `200` và ≤ 500 dòng; `limit=0` → `400` | Đúng toàn bộ kỳ vọng (DB chỉ có ~14 khách nên `limit=100000` chỉ chứng minh không bị từ chối, chưa chứng minh được mức cắt 500) | **PASS** |
| **TC-CUS-12** | Xóa khách đã có đơn → xóa mềm, giữ đơn | Admin `DELETE` khách `0900000001` (có đơn), rồi khôi phục | `{"deleted": false}`; khách `isActive = false`; số đơn của khách không đổi | `deleted: false`, `isActive = false`, số đơn giữ nguyên; đã khôi phục `isActive = true` | **PASS** |
| **TC-CUS-13** | Sales chỉ thấy lịch sử mua / chi tiêu từ đơn mình lập; đơn hủy không cộng vào chi tiêu | **(a)** Khách `0900000003` (D3 do `manager` lập, D15 do `staff` lập); **(b)** khách `0900000002` (D2 do `staff2` lập, D14 `Cancelled` do `manager` lập). Admin và Sales (`staff`) cùng gọi `/orders`, `/spending`. Không dùng khách #1 vì cả 2 đơn của khách đó đều do `staff` lập, Sales và Admin thấy như nhau | (a) **Admin thấy nhiều đơn hơn Sales**, mọi đơn Sales thấy đều nằm trong danh sách của Admin; `totalSpent` của Sales < của Admin, cả hai khớp tổng tính trực tiếp trong DB. (b) Sales thấy **0 đơn**, `totalSpent = 0`, `validOrderCount = 0`; Admin thấy đơn `Cancelled` trong lịch sử, `cancelledOrderCount` khớp DB, `totalSpent` = tổng đơn không hủy | (a) Admin 2 đơn / 1.756.000 đ, Sales 1 đơn / 878.000 đ. (b) Sales 0 đơn, 0 đ; Admin `cancelledOrderCount = 1`, `totalSpent = 568.000` đ (không cộng D14). **Kiểm chứng ngược:** tạm bỏ lọc `created_by` trong controller thì cả (a) và (b) đều FAIL | **PASS** |
| **TC-CUS-14** | **[401]** Không có token | 7 endpoint khách hàng, không header `Authorization` | Cả 7 trả `401` | 7/7 trả `401` | **PASS** |
| **TC-CUS-15** | **[401]** Token sai chữ ký | 7 endpoint, `Bearer invalid.jwt.token` | Cả 7 trả `401` | 7/7 trả `401` | **PASS** |
| **TC-CUS-16** | **[403]** Warehouse bị chặn toàn bộ module Khách hàng | Token `warehouse`, 7 endpoint (xem, thêm, sửa, xóa, lịch sử, chi tiêu) | Cả 7 trả `403`, `application/problem+json` | 7/7 trả `403`, đúng Content-Type | **PASS** |
| **TC-CUS-17** | Admin, Manager, Sales được dùng | 3 token, `GET /api/customers` | Cả 3 trả `200` | 3/3 trả `200` | **PASS** |

---

## 3. Test case Người dùng (`/api/users`, chỉ Admin)

| Test case | Mục tiêu | Input | Expected result | Actual result | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **TC-USR-01** | **[401]** Không token / token sai | 6 endpoint (danh sách, chi tiết, thêm, khóa, đổi vai trò, đặt lại mật khẩu) × 2 trường hợp | Cả 12 lượt `401` | 12/12 trả `401` | **PASS** |
| **TC-USR-02** | **[403]** Người không phải Admin bị chặn | 6 endpoint × token `manager`, `staff`, `warehouse` | Cả 18 lượt `403`, `application/problem+json` | 18/18 trả `403`, đúng Content-Type | **PASS** |
| **TC-USR-03** | Admin xem danh sách, không lộ mật khẩu | Admin `GET /api/users` | `200`; JSON không có trường `password*`, không có chuỗi hash `$2a$` | `200`, không có mật khẩu/hash | **PASS** |
| **TC-USR-04** | Thêm tài khoản hợp lệ, đăng nhập được | `username` có khoảng trắng hai đầu, `role = "warehouse"` (viết thường) | `201`; username đã trim; vai trò chuẩn hóa `Warehouse`; đăng nhập bằng tài khoản mới `200` | `201`, `role = Warehouse`; đăng nhập `200` | **PASS** |
| **TC-USR-05** | Trùng tên đăng nhập / email (không phân biệt hoa thường) | `username = "ADMIN"`; `email = "Admin@Catstume.Local"` | Cả 2 trả `409` với thông báo "đã tồn tại" / "Email này đã được dùng cho một tài khoản khác." | 2/2 trả `409`, đúng thông báo | **PASS** |
| **TC-USR-06** | **[Dữ liệu dài / sai]** Chặn dữ liệu không hợp lệ | 16 lượt: username 2 ký tự, 51 ký tự, có dấu `uyên`, có dấu cách, rỗng; họ tên toàn khoảng trắng, 101 ký tự; mật khẩu 5 ký tự, toàn khoảng trắng, 73 byte, 25 ký tự có dấu (75 byte); vai trò `SuperAdmin`, `null`; email `khongphaimail`, `a b@c.com`, email 101 ký tự | Cả 16 lượt `400` với thông báo tiếng Việt tương ứng ("Email không đúng định dạng.", "Email tối đa 100 ký tự."...) | 16/16 trả `400`, đúng thông báo | **PASS** |
| **TC-USR-07** | **[Biên]** Giá trị tối đa vẫn hợp lệ | username 50 ký tự, họ tên 100 ký tự có dấu, mật khẩu 72 byte | `201`; đăng nhập bằng mật khẩu 72 byte thành công | `201`, đăng nhập `200` | **PASS** |
| **TC-USR-08** | Khóa → không đăng nhập được, token cũ bị từ chối ngay; mở khóa → dùng lại được | Khóa `{"isActive": false}` một tài khoản đang đăng nhập; mở khóa `{"isActive": true}` | Khóa `200`; token cũ gọi `/api/auth/me` → `401` ngay; đăng nhập → `401` "…khóa…"; mở khóa xong đăng nhập `200` | Đúng toàn bộ kỳ vọng | **PASS** |
| **TC-USR-09** | Admin không tự khóa / tự đổi vai trò / tự đặt lại mật khẩu | `id` = Admin đang đăng nhập | Cả 3 trả `400` ("Bạn không thể tự khóa…", "Bạn không thể tự đổi vai trò…"); Admin vẫn đăng nhập được | 3/3 trả `400`, admin đăng nhập `200` | **PASS** |
| **TC-USR-10** | Gán vai trò có hiệu lực ngay | Sales → `Warehouse`; thử vai trò `Boss` | `200`; token cũ → `401`; đăng nhập lại có vai trò Warehouse → gọi `/api/customers` bị `403`; `Boss` → `400` | Đúng toàn bộ kỳ vọng | **PASS** |
| **TC-USR-11** | Đặt lại mật khẩu | `newPassword` = `"123"`, `"        "` (toàn khoảng trắng), `null`, 73 byte, 25 ký tự có dấu (75 byte); sau đó `"DatLai@456"` | 5 giá trị sai đều `400` với đúng thông báo và mật khẩu cũ vẫn đăng nhập được; giá trị hợp lệ `200`; sau đó mật khẩu cũ `401`, mật khẩu mới `200` | Đúng toàn bộ kỳ vọng | **PASS** |
| **TC-USR-12** | Body thiếu, id không tồn tại, bộ lọc | `PUT .../status` body `{}`; GUID ngẫu nhiên cho 4 endpoint; `role=Boss`; `role=sales&isActive=true` | `{}` → `400` "Thiếu trường isActive" và tài khoản **không** bị khóa; 4 endpoint `404`; `role=Boss` → `400`; lọc trả toàn Sales đang hoạt động | Đúng toàn bộ kỳ vọng | **PASS** |
| **TC-USR-13** | Tìm theo từ khóa (username / họ tên / email, không phân biệt hoa thường) | `keyword` = username viết hoa; `KHO` (chỉ có trong họ tên "Nhân viên kho"); `@catstume.local`; `staff` + `role=Sales`; `%`; từ khóa không tồn tại | Username: đúng 1 tài khoản; `KHO`: có `warehouse`; email: ≥ 5 tài khoản demo, đều đuôi `@catstume.local`; kết hợp vai trò: có `staff`, toàn Sales; `%` và từ khóa không tồn tại → rỗng | Đúng toàn bộ kỳ vọng | **PASS** |

---

## 4. Test case Database (SQL trực tiếp, bỏ qua API)

Chứng minh lớp bảo vệ thứ hai: kể cả khi ai đó ghi thẳng vào DB, ràng buộc vẫn chặn dữ liệu sai. Mỗi lệnh chạy trong transaction và luôn `ROLLBACK`.

| Test case | Mục tiêu | Input | Expected result | Actual result | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **TC-DB-01** | **[SĐT trùng]** UNIQUE SĐT khách | `INSERT INTO customers (full_name, phone) VALUES ('Trùng SĐT','0900000001')` | Lỗi `23505` (unique_violation), constraint `customers_phone_key` | `23505`, `customers_phone_key` | **PASS** |
| **TC-DB-02** | CHECK SĐT chỉ gồm 9–11 chữ số | `phone` = `abc123`, `12345678`, `091234567890` (3 lượt) | Lỗi `23514` (check_violation), `customers_phone_check` | 3/3 `23514`, đúng constraint | **PASS** |
| **TC-DB-03** | CHECK họ tên không toàn khoảng trắng | `full_name = '   '` | `23514`, `customers_full_name_check` | `23514`, đúng constraint | **PASS** |
| **TC-DB-04** | **[Dữ liệu dài]** Giới hạn VARCHAR | `full_name` 101 ký tự; `address` 301 ký tự; `full_name` 100 ký tự có dấu | 101/301 ký tự: lỗi `22001` (string_data_right_truncation); 100 ký tự có dấu: chèn được | Đúng toàn bộ kỳ vọng | **PASS** |
| **TC-DB-05** | FK: không xóa cứng khách đã có đơn | `DELETE FROM customers WHERE customer_id = <khách có đơn>` | `23503` (foreign_key_violation), `orders_customer_id_fkey` | `23503`, đúng constraint | **PASS** |
| **TC-DB-06** | UNIQUE username không phân biệt hoa thường | `INSERT INTO users (username, ...) VALUES ('ADMIN', ...)` | `23505`, `ux_users_username_lower` | `23505`, đúng index | **PASS** |
| **TC-DB-07** | UNIQUE email không phân biệt hoa thường | `email = 'STAFF@catstume.local'` | `23505`, `ux_users_email_lower` | `23505`, đúng index | **PASS** |
| **TC-DB-08** | CHECK vai trò, hash BCrypt, username, họ tên, email | 7 lượt: `role = 'Boss'`; `password_hash = 'Admin@123'` (mật khẩu thô); `username = 'ab'`; `username = 'nhân viên'`; `full_name = '   '`; `email = 'khongphaimail'`; `email = 'a b@c.com'` | `23514` lần lượt `ck_users_role`, `ck_users_password_hash_bcrypt`, `ck_users_username_format` (×2), `ck_users_full_name_not_blank`, `ck_users_email_format` (×2) | 7/7 `23514`, đúng constraint | **PASS** |
| **TC-DB-09** | FK `ON DELETE RESTRICT` vào `users` | **(a)** `DELETE FROM users WHERE username = 'staff'` (đã lập đơn); **(b)** trong transaction: tạo tài khoản chưa lập đơn + 1 dòng `ai_audit_logs`, rồi xóa tài khoản đó | (a) `23503`, `fk_orders_created_by`; (b) `23503`, `fk_ai_audit_logs_user` (nhật ký AI luôn giữ được người đã gọi tool) | (a) `23503` `fk_orders_created_by`; (b) `23503` `fk_ai_audit_logs_user` | **PASS** |
| **TC-DB-10** | Seed đủ yêu cầu cuối kỳ (U15) | Đếm bảng `categories`, `products`, `customers`, `orders`, `users` | ≥ 5 danh mục, ≥ 20 sản phẩm, ≥ 10 khách, ≥ 20 đơn, ≥ 4 trạng thái đơn, ≥ 3 người lập đơn, đủ 4 tài khoản demo đang hoạt động đúng vai trò | Đạt toàn bộ ngưỡng | **PASS** |

---

## 5. Postman collection

File: [docs/postman/catstume-u17-customers-users.postman_collection.json](../postman/catstume-u17-customers-users.postman_collection.json) – 91 request. Request nào cũng kiểm mã HTTP; **mọi request trả lỗi** (400/401/403/404/409) kiểm thêm Content-Type `application/problem+json` và nội dung `detail` (401/403 kiểm thông báo mặc định của API trong `Program.cs`); request thành công kiểm nội dung trả về (vai trò, số đơn, `totalSpent`...).

| Thư mục | Nội dung |
| :--- | :--- |
| `0. Đăng nhập (chạy trước)` | Đăng nhập 4 vai trò, lưu `adminToken`, `managerToken`, `salesToken`, `warehouseToken`, `adminId` vào biến collection |
| `1.1 Luồng chính (CRUD)` | Thêm (SĐT ngẫu nhiên `098xxxxxxx`) → xem → sửa → tìm theo SĐT/tên/mã, lọc, `limit` lớn → TC-CUS-13: lấy id khách `0900000003`, `0900000002` theo SĐT (không ghi cứng id), so sánh lịch sử mua và chi tiêu giữa Admin và Sales → xóa hẳn → `404` |
| `1.2 Ca biên & dữ liệu sai` | Họ tên rỗng/101 ký tự, địa chỉ 301 ký tự, email sai, SĐT sai, SĐT trùng khi thêm/sửa (`409`; sửa khách theo id lấy ở 1.1 rồi kiểm SĐT không đổi), `404`, `limit=0` |
| `1.3 Phân quyền 401/403` | Không token, token sai, Warehouse `403`, Manager `200` |
| `2.1 Luồng chính` | Danh sách, lọc vai trò, thêm tài khoản → đăng nhập → khóa → token cũ `401` → đăng nhập `401` → mở khóa → đăng nhập lại (Sales, xem khách `200`) → đổi vai trò sang Warehouse → token cũ `401` "Vai trò của bạn vừa được thay đổi" → đăng nhập lại → token mới xem khách `403` → vai trò sai `400` → mật khẩu mới sai `400` → đặt lại mật khẩu → khóa lại (dọn dẹp) |
| `2.2 Ca biên & dữ liệu sai` | Trùng username/email (`409`), username/họ tên/mật khẩu/email/vai trò sai (`400`), Admin tự khóa/đổi vai trò/đặt lại mật khẩu (`400`), body thiếu, `404`, tìm theo từ khóa (TC-USR-13) |
| `2.3 Phân quyền 401/403` | Không token, token sai, Manager/Sales/Warehouse `403` |

**Cách chạy**

1. Chạy API: `dotnet run --project catstume/catstume.Api` (cổng `http://localhost:5000`; đổi biến `baseUrl` của collection nếu chạy cổng khác).
2. Postman → **Import** file collection → chuột phải collection → **Run collection** (giữ thứ tự mặc định).
3. Kết quả lần chạy 26/11/2026 (sau review PR #60): **91/91 request pass**.

**Dữ liệu sinh ra:** khách test bị xóa hẳn ở cuối thư mục 1.1. API không có chức năng xóa tài khoản nên tài khoản test `u17pm_xxxxxx` được **khóa** ở cuối 2.1; lần chạy `dotnet test` kế tiếp sẽ tự xóa hẳn các tài khoản này. Muốn xóa ngay thì chạy trong Supabase SQL Editor:

```sql
DELETE FROM users
WHERE username LIKE 'u17pm\_%'
  AND NOT EXISTS (SELECT 1 FROM orders o WHERE o.created_by = users.id)
  AND NOT EXISTS (SELECT 1 FROM ai_audit_logs l WHERE l.user_id = users.id);
```

---

## 6. Chạy lại test tự động

```bash
cd catstume
dotnet test catstume.Api.Tests --filter "FullyQualifiedName~CustomerApiTests|FullyQualifiedName~UserManagementApiTests|FullyQualifiedName~DbConstraintTests"
```

- Test dùng DB trong file `.env` (giống các test T18, U16). Dữ liệu test được dọn sau khi chạy: khách test (SĐT `098xxxxxxx` ngẫu nhiên) bị xóa hẳn, tài khoản test `u17test_xxxxxx` bị xóa bằng SQL khi lớp test kết thúc, `TC-CUS-12` khôi phục khách seed về `isActive = true`, các test `TC-DB-xx` luôn `ROLLBACK`.
- Đã kiểm tra sau khi chạy: không còn tài khoản `u17test_`/`u17pm_` nào, không còn khách test, khách `0900000001` vẫn đang hoạt động.

---

## 7. Kết luận

1. **Khách hàng:** CRUD, tìm kiếm, xóa mềm, lịch sử mua đều đúng; mọi dữ liệu sai bị chặn ở API với thông báo tiếng Việt (`400`/`409`), không có lỗi `500`. Sales chỉ thấy đơn mình lập (kiểm trên khách có đơn của nhiều người lập, đã kiểm chứng ngược: bỏ lọc thì test FAIL); Warehouse bị `403` ở cả 7 endpoint.
2. **Người dùng:** chỉ Admin dùng được (18/18 lượt của vai trò khác bị `403`). Khóa và đổi vai trò có hiệu lực **ngay** với token đang dùng; Admin không thể tự khóa hay tự hạ quyền.
3. **Database:** UNIQUE (không phân biệt hoa thường), CHECK, FK và giới hạn độ dài đều chặn được khi ghi thẳng vào DB, khớp với kiểm tra ở API. Seed đạt đủ ngưỡng cuối kỳ.
4. **Không phát hiện lỗi** trong phạm vi U17: 102/102 lượt xUnit và 91/91 request Postman đều pass.
