# U12 – Khách hàng qua API (hướng dẫn cho cả nhóm)

> Người làm: Uyên. Phạm vi: `CustomersController` (server), module Khách hàng và màn tạo đơn (client).
> Xong khi: màn hình Khách hàng chạy qua API; Warehouse gọi vào nhận `403`; không có token nhận `401`.

## 1. Kiến trúc

```
WinUI (CustomerPage, CustomerHistoryPage, CreateOrderPage)
   └─ CustomerService / CustomerHistoryService / OrderCustomerService   (client, catstume/Customers)
        └─ ApiClient  ── HTTP + JWT ──►  CustomersController            (catstume.Api/Controllers)
                                            ├─ CustomerValidator        (kiểm tra lại dữ liệu ở server)
                                            └─ ICustomerRepository ─► PostgreSQL (bảng customers, orders, order_items)
```

- Client **không còn** truy cập DB cho khách hàng; `CustomerRepository` phía client đã bị xóa.
- DTO dùng chung nằm ở `catstume.Core/DTOs/Customers/CustomerDtos.cs`.

## 2. Phân quyền

Cả controller gắn `[Authorize(Policy = AuthPolicies.OrderStaff)]`, đúng ma trận phân quyền ở `docs/role-matrix-and-api-contract.md` (Sales được thêm, sửa, xóa, tìm kiếm khách hàng).

| Vai trò | Kết quả |
| :--- | :--- |
| Admin, Manager | Dùng được mọi endpoint, xem mọi đơn của khách |
| Sales | Dùng được mọi endpoint (kể cả `DELETE`); `/orders`, `/spending` chỉ tính đơn có `created_by` = chính mình |
| Warehouse | `403 Forbidden` |
| Không có token / token sai / hết hạn | `401 Unauthorized` |

## 3. Endpoint

| Method | URL | Mô tả | Mã trả về |
| :--- | :--- | :--- | :--- |
| GET | `/api/customers?keyword=&isActive=&limit=` | Danh sách, mới nhất trước. `keyword` tìm theo tên (không phân biệt hoa thường), SĐT hoặc mã (nếu gõ số). `isActive` true/false, bỏ trống = tất cả. `limit` > 0; bỏ trống hoặc > 500 thì lấy tối đa 500 dòng | 200, 400 (limit ≤ 0) |
| GET | `/api/customers/{id}` | Chi tiết một khách (cả khách đã ngưng) | 200, 404 |
| POST | `/api/customers` | Thêm khách | 201, 400, 409 |
| PUT | `/api/customers/{id}` | Sửa khách (kể cả bật/tắt `isActive`) | 200, 400, 404, 409 |
| DELETE | `/api/customers/{id}` | Xóa mềm theo quy tắc ở mục 4 | 200, 404 |
| GET | `/api/customers/{id}/orders` | Lịch sử mua, mới nhất trước, gồm cả đơn hủy (Sales: chỉ đơn mình lập) | 200, 404 |
| GET | `/api/customers/{id}/spending` | Tổng chi tiêu (Sales: chỉ đơn mình lập) | 200, 404 |

Lỗi trả theo ProblemDetails (`application/problem+json`), ví dụ trùng SĐT:

```json
{ "title": "Trùng số điện thoại", "status": 409,
  "detail": "Số điện thoại này đã thuộc về một khách hàng khác.",
  "instance": "/api/customers" }
```

### Body mẫu

`POST` / `PUT`:

```json
{ "fullName": "Nguyễn Văn A", "phone": "0912345678",
  "email": "a@gmail.com", "address": "TP.HCM", "isActive": true }
```

`DELETE` trả về `{ "deleted": true }` (xóa hẳn) hoặc `{ "deleted": false }` (chỉ chuyển sang ngưng).

`GET .../spending` trả về:

```json
{ "totalSpent": 1500000, "validOrderCount": 3, "cancelledOrderCount": 1,
  "lastOrderDate": "2026-11-10T14:30:00" }
```

## 4. Quy tắc nghiệp vụ (kiểm ở server)

- **Chuẩn hóa trước khi kiểm:** cắt khoảng trắng đầu/cuối; SĐT bỏ mọi khoảng trắng (cả tab, xuống dòng), dấu chấm, dấu gạch ngang.
- **Họ tên:** bắt buộc, tối đa 100 ký tự. `fullName`/`phone` gửi `null` cũng trả `400` tiếng Việt có `detail` (không bị ModelState chặn).
- **SĐT:** bắt buộc, đúng 10 chữ số ASCII `0-9` (regex `^0[0-9]{9}$`, không nhận chữ số Unicode như `０１２`), bắt đầu bằng 0, không trùng (DB có ràng buộc UNIQUE → `409`).
- **Email:** không bắt buộc; nếu nhập phải đúng dạng `ten@mien.com`, tối đa 100 ký tự.
- **Địa chỉ:** tối đa 300 ký tự.
- **Xóa khách (soft delete):** trong một transaction, khóa dòng khách bằng `FOR UPDATE`, rồi:
  - chưa có đơn nào → `DELETE` thật (`deleted = true`);
  - đã có đơn → `is_active = false` (`deleted = false`), đơn cũ vẫn giữ nguyên.
- **Tổng chi tiêu:** cộng `total_amount` của các đơn có trạng thái khác `Cancelled`; đơn hủy chỉ được đếm riêng.
- Khách đã ngưng không xuất hiện trong gợi ý khi tạo đơn (client gọi `isActive=true&limit=20`), nhưng vẫn xem được lịch sử.

## 5. Cách dùng ở client

```csharp
var service = new CustomerService();               // dùng ApiClient.Instance
var list   = await service.SearchAsync("an", isActive: true);
var errors = await service.SaveAsync(customer);    // rỗng = thành công
var result = await service.DeleteAsync(id);        // DeleteResult.Deleted / Deactivated
```

- `SaveAsync` kiểm tra sớm ở client; lỗi `400/409/404` từ server được trả về trong danh sách lỗi.
- Các lỗi khác (`401`, `403`, mất mạng, `500`) ném `ApiException`; giao diện hiển thị `ex.Detail`.
- `OrderCustomerService` (cho màn tạo đơn) giữ giao diện đồng bộ `ICustomerService` nên chờ API bằng `Task.Run(...).GetAwaiter().GetResult()`. `Task.Run` nằm sẵn bên trong nên lỡ gọi từ UI thread cũng không deadlock; tuy vậy giao diện vẫn nên gọi trong `Task.Run` để không đơ trong lúc chờ mạng.
- Lỗi `401` không hiện hộp thoại riêng ở `CustomerPage` / `CustomerHistoryPage` vì `MainWindow` đã báo hết phiên và đưa về trang đăng nhập.
- Nút **Lưu** / **Xóa** bị khóa trong lúc chờ API để tránh bấm đúp gửi 2 request.

## 6. Cách kiểm thử nhanh

1. Chạy API (từ thư mục gốc repo): `dotnet run --project catstume/catstume.Api`, mở Swagger `/swagger`.
2. Đăng nhập bằng `POST /api/auth/login`, bấm **Authorize** và dán token.
3. Dùng tài khoản demo để kiểm tra.

Kết quả chạy thực tế ngày 17/11/2026 (API local + DB Supabase chung, tài khoản demo `admin`, `manager`, `staff`, `warehouse`):

| # | Ca kiểm tra | Kết quả mong đợi | Actual | Status |
| :-: | :--- | :--- | :--- | :-: |
| 1 | Không gửi token, `GET /api/customers` | 401 | 401 | PASS |
| 2 | `warehouse` gọi `GET /api/customers`, `/1/orders`, `/1/spending` | 403 | 403 cả 3 | PASS |
| 3 | `admin` / `manager` / `staff` gọi `GET /api/customers` | 200 | 200 cả 3 | PASS |
| 4 | `POST` body `{"fullName":null,"phone":null}` | 400 tiếng Việt có `detail` | 400, `detail`: "Họ tên không được để trống. Số điện thoại không được để trống." | PASS |
| 5 | `POST` SĐT `"\t09xxxxxxxx\t"` | 201, SĐT đã bỏ tab | 201, lưu `09xxxxxxxx` | PASS |
| 6 | `POST` SĐT chữ số fullwidth `０９８…` / chữ số Ả Rập | 400 (không phải 500) | 400 cả 2 | PASS |
| 7 | `POST` hai lần cùng SĐT | lần 2 trả 409 | 409 "Trùng số điện thoại", có `instance` | PASS |
| 8 | `staff` `PUT` sửa khách | 200, trả dữ liệu mới | 200 | PASS |
| 9 | `GET /api/customers/999999` | 404 | 404, có `instance` | PASS |
| 10 | `GET /api/customers?limit=0` | 400 | 400 | PASS |
| 11 | `GET /api/customers?limit=1000000000` | 200, tối đa 500 dòng | 200 | PASS |
| 12 | `staff` `DELETE` khách chưa có đơn | 200, `deleted = true` | 200, `deleted = true` | PASS |
| 13 | `manager` `DELETE` khách chưa có đơn | 200, `deleted = true` | 200, `deleted = true` | PASS |
| 14 | `admin`/`manager` `GET /{id}/orders`, `/spending` (khách 1–12) | thấy mọi đơn | khớp nhau, đủ đơn | PASS |
| 15 | `staff` `GET /{id}/orders`, `/spending` (đơn demo đều do admin lập) | chỉ đơn `created_by = staff` → 0 đơn, tổng 0 | 0 đơn, 0 đ | PASS |
| 16 | `GET .../spending` khách #8 (1 đơn Cancelled) | `totalSpent` = 0 | 0 | PASS |
| 17 | `staff` `GET /api/customers/999999/orders` | 404 | 404 | PASS |
| 18 | `manager` `DELETE` khách đã có đơn (#7) | 200, `deleted = false`; khách còn với `isActive = false`, đơn cũ giữ nguyên | 200, `deleted = false`, `isActive = false`, số đơn không đổi; đã `PUT` khôi phục khách về như ban đầu | PASS |

Bảng test case đầy đủ (Test case, Mục tiêu, Input, Expected, Actual, Status) và Postman collection thuộc task U17.

## 7. Danh sách file

| File | Vai trò |
| :--- | :--- |
| `catstume.Core/DTOs/Customers/CustomerDtos.cs` | DTO dùng chung API và client |
| `catstume.Api/Controllers/CustomersController.cs` | Endpoint, phân quyền, mã lỗi |
| `catstume.Api/Repositories/ICustomerRepository.cs`, `CustomerRepository.cs` | Truy vấn DB |
| `catstume.Api/Services/CustomerValidator.cs` | Chuẩn hóa và kiểm tra dữ liệu ở server |
| `catstume/Customers/CustomerService.cs` | Client: CRUD, tìm kiếm, xóa mềm qua API |
| `catstume/Customers/CustomerHistory.cs` | Client: lịch sử mua, tổng chi tiêu qua API |
| `catstume/Customers/OrderCustomerService.cs` | Gợi ý khách cho màn tạo đơn, qua API |
