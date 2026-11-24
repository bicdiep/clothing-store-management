# T19 – Unit test & test case: Tính tiền, Đăng nhập, Phân quyền, Đơn hàng

- **Người làm:** Lê Huỳnh Anh Thư (Trưởng nhóm) – MSSV 24120226
- **Phạm vi:** unit test tính tiền; test case Đăng nhập, Phân quyền, Đơn hàng (gồm ca biên); Postman collection Auth và Orders
- **Ngày chạy:** 24/11/2026 · **Môi trường:** Windows 11, .NET 8, PostgreSQL (Supabase) đã seed bằng `seed.sql`, 4 tài khoản demo
- **Cách chạy lại:** `dotnet test catstume/catstume.Api.Tests` (cần file `.env` ở thư mục gốc để API nối DB). Mỗi test ghi chú mã `TC-...` ở comment `// TC-xxx` trong code.

## 1. Tổng hợp kết quả

Lần chạy cuối: **156 / 156 test pass, 0 fail** (`dotnet test`, ~1 phút 45 giây).

| Nhóm | File test | Số test | Pass | Fail |
| :--- | :--- | :---: | :---: | :---: |
| Tính tiền (TC-PRC) – unit test, không cần DB | `OrderPricingTests.cs` | 18 | 18 | 0 |
| Trạng thái đơn (TC-STA) – unit test, không cần DB | `OrderStatusRulesTests.cs` | 21 | 21 | 0 |
| Đăng nhập (TC-AUTH) | `AuthTests.cs` | 22 | 22 | 0 |
| Phân quyền (TC-RBAC) | `RbacMatrixTests.cs`, `RoleAccessTests.cs` (T18) | 33 + 12 | 45 | 0 |
| Đơn hàng (TC-ORD) | `OrderValidationTests.cs`, `OrderFlowTests.cs` (T18) | 27 + 2 | 29 | 0 |
| AI (K14–U16, ngoài phạm vi T19) | `AiAuditAndOrderToolTests.cs`, `AiOrderToolScopeTests.cs` | 21 | 21 | 0 |
| **Tổng** | | **156** | **156** | **0** |

Ghi chú về cột **Actual**: lấy từ kết quả lần chạy `dotnet test` nói trên (Pass = hành vi thực tế đúng như Expected). Ca nào test không chạm DB thì ghi rõ.

## 2. Thay đổi code phục vụ test (không đổi hành vi)

Tổng tiền trước đây tính ngay trong `OrderRepository.CreateAsync` (cần DB mới chạy được). T19 tách phần thuần ra `catstume.Api/Services/OrderPricing.cs`:
`MergeLines` (gộp dòng trùng biến thể), `CalculateTotal`, `LineTotal`, `NormalizePaymentMethod`. `OrderRepository` gọi lại các hàm này, logic giữ nguyên.

Các test API dùng chung một DB nên chạy tuần tự (`AssemblyInfo.cs`: tắt chạy song song). Lần chạy đầu có 1 test fail vì hai test cùng đổi tồn kho một biến thể; đây là lỗi cách viết test, không phải lỗi API, đã sửa.

## 3. Bảng test case

### 3.1. Tính tiền (unit test, `OrderPricingTests`)

| Test case | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| TC-PRC-01 | Tổng một dòng | 2 × 199.000 | 398.000 | 398.000 | Pass |
| TC-PRC-02 | Tổng nhiều dòng | 1 × 349.000, 2 × 129.000 | 607.000 | 607.000 | Pass |
| TC-PRC-03 | Biên: không có dòng | danh sách rỗng | 0 | 0 | Pass |
| TC-PRC-04 | Biên: giá 0 | 5 × 0 | 0 | 0 | Pass |
| TC-PRC-05 | Số thập phân không sai số | 3 × 0,10 | 0,30 | 0,30 | Pass |
| TC-PRC-06 | Biên: giá trị lớn | 999 × 10.000.000 | 9.990.000.000 | 9.990.000.000 | Pass |
| TC-PRC-07 | Thành tiền một dòng | 2 × 129.000 | 258.000 | 258.000 | Pass |
| TC-PRC-08 | Gộp dòng trùng biến thể | variant 7: 2 + 3 | 1 dòng, SL 5 | 1 dòng, SL 5 | Pass |
| TC-PRC-09 | Sắp theo mã biến thể (tránh deadlock) | variant 9, 2, 5 | 2, 5, 9 | 2, 5, 9 | Pass |
| TC-PRC-10 | Biên: cộng dồn tràn số nguyên | `int.MaxValue` + 1 cùng biến thể | `OverflowException` | `OverflowException` | Pass |
| TC-PRC-11 | Chuẩn hóa thanh toán hợp lệ (6 ca) | null, "", "   ", "cash", "TRANSFER", "  Card  " | Cash, Cash, Cash, Cash, Transfer, Card | đúng như Expected | Pass |
| TC-PRC-12 | Thanh toán không hợp lệ (2 ca) | "bitcoin", "momo" | `InvalidOperationException` | `InvalidOperationException` | Pass |

### 3.2. Trạng thái đơn (unit test, `OrderStatusRulesTests`)

| Test case | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| TC-STA-01 | Chuyển tiến hợp lệ | Pending→Confirmed, Confirmed→Shipping, Shipping→Completed | Cho phép | Cho phép | Pass |
| TC-STA-02 | Chặn nhảy cóc, đi lùi, giữ nguyên (6 ca) | Pending→Shipping/Completed, Confirmed→Completed/Pending, Shipping→Confirmed, Pending→Pending | Từ chối | Từ chối | Pass |
| TC-STA-03 | Biên: trạng thái kết thúc | Completed, Cancelled → mọi trạng thái | Từ chối, không hủy được | Từ chối, không hủy được | Pass |
| TC-STA-04 | Hủy được khi chưa kết thúc | Pending, Confirmed, Shipping | `CanCancel` = true | true | Pass |
| TC-STA-05 | Phân tích chuỗi trạng thái (7 ca) | "Confirmed", "  shipping ", "COMPLETED", "", null, "Done", "99" | 3 ca đầu hợp lệ; 4 ca sau không | đúng như Expected | Pass |

### 3.3. Đăng nhập (`AuthTests`)

| Test case | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| TC-AUTH-01 | Đăng nhập 4 tài khoản demo | admin, manager, staff, warehouse + mật khẩu demo | 200, có token, `tokenType` = Bearer, `expiresIn` > 0, đúng vai trò | 200; token hợp lệ; đúng vai trò | Pass |
| TC-AUTH-02 | Tên đăng nhập không phân biệt hoa thường | `ADMIN` / `Admin@123` | 200 | 200 | Pass |
| TC-AUTH-03 | Sai mật khẩu | `admin` / `SaiMatKhau!1` | 401 | 401 | Pass |
| TC-AUTH-04 | Tài khoản không tồn tại, không lộ thông tin | `khong_ton_tai_xyz` | 401, thông báo giống ca sai mật khẩu | 401; thông báo giống nhau | Pass |
| TC-AUTH-05 | Biên: bỏ trống (4 ca) | username rỗng; password rỗng; toàn khoảng trắng; null | 400 | 400 | Pass |
| TC-AUTH-06 | Chống SQL injection (2 ca) | `admin' OR '1'='1`; `admin'; DROP TABLE users;--` | 401 (không phải 500) | 401 | Pass |
| TC-AUTH-07 | Lấy thông tin tài khoản | `GET /api/auth/me` + token staff | 200, username `staff`, vai trò Sales | đúng | Pass |
| TC-AUTH-08 | Không token | `GET /api/auth/me` | 401 | 401 | Pass |
| TC-AUTH-09 | Token bị sửa chữ ký | token admin đổi 3 ký tự cuối | 401 | 401 | Pass |
| TC-AUTH-10 | Đổi mật khẩu khi chưa đăng nhập | `POST /api/auth/change-password` không token | 401 | 401 | Pass |
| TC-AUTH-11 | Đổi mật khẩu sai quy tắc (5 ca, không ghi DB) | mới 5 ký tự (biên: dưới 6); xác nhận không khớp; trùng mật khẩu cũ; mật khẩu hiện tại sai; thiếu mật khẩu hiện tại | 400 | 400 | Pass |

### 3.4. Phân quyền (`RbacMatrixTests`, `RoleAccessTests`)

| Test case | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| TC-RBAC-01 | Quản lý người dùng chỉ Admin | `GET /api/users` bằng 4 vai trò | Admin 200; Manager, Sales, Warehouse 403 | đúng | Pass |
| TC-RBAC-02 | Khách hàng: Admin, Manager, Sales | `GET /api/customers` | 200, 200, 200; Warehouse 403 | đúng | Pass |
| TC-RBAC-03 | Báo cáo toàn hệ thống: Admin, Manager | `GET /api/reports/kpi` | Admin, Manager 200; Sales, Warehouse 403 | đúng | Pass |
| TC-RBAC-04 | Báo cáo cá nhân: có Sales, không Warehouse | `GET /api/reports/my-sales` | Sales 200; Warehouse 403 | đúng | Pass |
| TC-RBAC-05 | Xem tồn kho, sản phẩm: mọi vai trò | `GET /api/inventory`, `GET /api/products` bằng Sales, Warehouse | 200 | 200 | Pass |
| TC-RBAC-20 | Ghi khi không đủ quyền (9 ca, chặn trước khi chạm DB) | POST products (Sales, Warehouse); POST inventory receive/adjust (Sales); POST users (Manager, Sales); DELETE products (Sales, Warehouse); DELETE customers (Warehouse) | 403 | 403 | Pass |
| TC-RBAC-30 | Chưa đăng nhập (5 ca) | GET users, customers, products, inventory, reports/kpi không token | 401 | 401 | Pass |
| TC-RBAC-40 | Endpoint công khai | `GET /api/health` không token | 200 | 200 | Pass |
| TC-RBAC-50 | Đơn hàng: không token (T18) | GET list, POST tạo, POST hủy | 401 | 401 | Pass |
| TC-RBAC-51 | Đơn hàng: token sai (T18) | `Bearer token.khong.hop.le` | 401 | 401 | Pass |
| TC-RBAC-52 | Warehouse chỉ xem đơn (T18) | tạo, đổi trạng thái, hủy | 403; xem danh sách 200 | đúng | Pass |
| TC-RBAC-53 | Sales không hủy đơn (T18) | `POST /api/orders/1/cancel` bằng Sales | 403 | 403 | Pass |
| TC-RBAC-54 | Admin, Manager xem tất cả đơn (T18) | `GET /api/orders` | 200 | 200 | Pass |
| TC-RBAC-55 | Sales chỉ thấy đơn của mình (T18) | `GET /api/orders` bằng Sales | Chỉ một người lập; số đơn ≤ của Admin | đúng | Pass |
| TC-RBAC-56 | Sales xem hoặc sửa đơn người khác | Admin tạo đơn; Sales `GET` và `PUT status` đơn đó | 404 (không lộ đơn tồn tại) | 404 | Pass |

### 3.5. Đơn hàng, gồm ca biên (`OrderValidationTests`, `OrderFlowTests`)

| Test case | Mục tiêu | Input | Expected | Actual | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| TC-ORD-01 | Đơn rỗng | `lines: []` | 400 | 400 | Pass |
| TC-ORD-02 | Biên: số lượng ≤ 0 (3 ca) | 0; -1; `int.MinValue` | 400 | 400 | Pass |
| TC-ORD-03 | Mã biến thể không hợp lệ (2 ca) | 0; -5 | 400 | 400 | Pass |
| TC-ORD-04 | Biến thể không tồn tại | variantId 999999 | 400 | 400 | Pass |
| TC-ORD-05 | Thanh toán không hợp lệ | `paymentMethod: "bitcoin"` | 400 | 400 | Pass |
| TC-ORD-06 | Biên: ghi chú quá dài | 301 ký tự (giới hạn 300) | 400 | 400 | Pass |
| TC-ORD-07 | Khách hàng không tồn tại | customerId 999999 | 400 | 400 | Pass |
| TC-ORD-08 | Biên: vượt tồn đúng 1 đơn vị | số lượng = tồn + 1 | 400; tồn kho không đổi | 400; tồn không đổi | Pass |
| TC-ORD-09 | Biên: đặt đúng bằng tồn | số lượng = tồn (tồn từ 1 đến 50) | 201; tồn về 0; hủy xong tồn về như cũ | đúng | Pass |
| TC-ORD-10 | Server tự tính tiền từ giá DB | 2 sản phẩm bất kỳ còn hàng | `totalAmount` = giá DB × 2; chi tiết đơn có tổng bằng tổng các dòng | đúng | Pass |
| TC-ORD-11 | Gộp dòng trùng biến thể | cùng variant: 1 + 2 | 201; 1 dòng, SL 3; tổng = giá × 3 | đúng | Pass |
| TC-ORD-12 | Chuyển trạng thái sai từ Pending (5 ca) | Shipping, Completed, Pending, Cancelled, "HoanThanh" | 400 | 400 | Pass |
| TC-ORD-13 | Chuyển trạng thái hợp lệ | Pending → Confirmed | 204; trạng thái thành Confirmed | 204; Confirmed | Pass |
| TC-ORD-14 | Hủy hai lần | `cancel` hai lần liên tiếp | Lần 1: 204; lần 2: 400; tồn hoàn lại một lần | đúng | Pass |
| TC-ORD-15 | Hủy đơn không tồn tại | `POST /api/orders/99999999/cancel` | 404 | 404 | Pass |
| TC-ORD-16 | Xem đơn không tồn tại | `GET /api/orders/99999999` | 404 | 404 | Pass |
| TC-ORD-17 | Lọc trạng thái sai | `?status=abc` | 400 | 400 | Pass |
| TC-ORD-18 | Biên: từ ngày sau đến ngày | `fromDate=2026-12-01&toDate=2026-11-01` | 400 | 400 | Pass |
| TC-ORD-19 | Biên: từ ngày = đến ngày | `fromDate=toDate=2026-11-01` | 200 | 200 | Pass |
| TC-ORD-20 | Luồng chính (T18) | Sales đăng nhập → kiểm tồn → tạo đơn 2 → tồn giảm 2 → Admin hủy → tồn hoàn lại | Đúng từng bước | đúng | Pass |
| TC-ORD-21 | Ghi `created_by` từ JWT (T18) | Sales tạo đơn rồi xem chi tiết | `createdBy` có giá trị | có giá trị | Pass |

## 4. Postman collection

Thư mục [`docs/postman/`](../postman/):

| File | Nội dung |
| :--- | :--- |
| `Catstume-Auth.postman_collection.json` | 18 request: đăng nhập 4 vai trò, sai thông tin, bỏ trống, SQL injection, `/auth/me`, token sai, các ca đổi mật khẩu bị từ chối. Mỗi request có script kiểm tra mã trạng thái |
| `Catstume-Orders.postman_collection.json` | 39 request: đăng nhập 4 vai trò → chọn biến thể → tạo đơn → kiểm tồn → đổi trạng thái → Manager hủy → tồn hoàn lại; các ca dữ liệu sai và ca biên; lọc danh sách; phân quyền đơn hàng |

Cách dùng: chạy API (`dotnet run --project catstume/catstume.Api`, mặc định `http://localhost:6117`), nhập hai file vào Postman, sửa biến collection `baseUrl` nếu API chạy cổng khác, rồi dùng **Collection Runner** chạy theo thứ tự. Mỗi mã `TC-...` ở tên request trùng mã trong bảng trên.

Kết quả chạy bằng Collection Runner trong Postman (API chạy local tại `http://localhost:6117`, Desktop Agent):

| Collection | Ngày chạy | Pass / Tổng (test) | Request | Người chạy |
| :--- | :--- | :---: | :---: | :--- |
| Auth | 24/11/2026 12:06 | **28 / 28** (0 fail, 0 error) | 18 | Lê Huỳnh Anh Thư |
| Orders | 24/11/2026 12:08 | **48 / 48** (0 fail, 0 error) | 39 | Lê Huỳnh Anh Thư |

Số "test" lớn hơn số "request" vì mỗi request có nhiều kiểm tra (mã trạng thái, nội dung trả về).

## 5. Lưu ý khi chạy lại

- Test tạo đơn thật trên DB đang cấu hình trong `.env` và đều tự hủy để hoàn kho; mỗi lần chạy vẫn để lại vài đơn trạng thái `Cancelled` và dòng `stock_movements`. **Không chạy trên DB chung khi cả nhóm đang demo**; chạy `seed.sql` lại nếu cần làm sạch (xem cảnh báo trong README).
- Các ca đổi mật khẩu chỉ kiểm tra nhánh bị từ chối nên không làm đổi mật khẩu 4 tài khoản demo.
