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

Cả controller gắn `[Authorize(Policy = AuthPolicies.OrderStaff)]`.

| Vai trò | Kết quả |
| :--- | :--- |
| Admin, Manager, Sales | Dùng được mọi endpoint |
| Warehouse | `403 Forbidden` |
| Không có token / token sai / hết hạn | `401 Unauthorized` |

> Lưu ý: `docs/role-matrix-and-api-contract.md` ghi `DELETE` chỉ Admin/Manager, nhưng ma trận quyền và task U12 cho Sales dùng đủ chức năng Khách hàng. Hiện đang theo U12 (Sales được xóa). Nếu nhóm chốt theo contract, đổi `DELETE` sang `AdminOrManager`.

## 3. Endpoint

| Method | URL | Mô tả | Mã trả về |
| :--- | :--- | :--- | :--- |
| GET | `/api/customers?keyword=&isActive=&limit=` | Danh sách, mới nhất trước. `keyword` tìm theo tên (không phân biệt hoa thường), SĐT hoặc mã (nếu gõ số). `isActive` true/false, bỏ trống = tất cả. `limit` > 0 | 200, 400 (limit ≤ 0) |
| GET | `/api/customers/{id}` | Chi tiết một khách (cả khách đã ngưng) | 200, 404 |
| POST | `/api/customers` | Thêm khách | 201, 400, 409 |
| PUT | `/api/customers/{id}` | Sửa khách (kể cả bật/tắt `isActive`) | 200, 400, 404, 409 |
| DELETE | `/api/customers/{id}` | Xóa mềm theo quy tắc ở mục 4 | 200, 404 |
| GET | `/api/customers/{id}/orders` | Lịch sử mua, mới nhất trước, gồm cả đơn hủy | 200, 404 |
| GET | `/api/customers/{id}/spending` | Tổng chi tiêu | 200, 404 |

Lỗi trả theo ProblemDetails (`application/problem+json`), ví dụ trùng SĐT:

```json
{ "title": "Trùng số điện thoại", "status": 409,
  "detail": "Số điện thoại này đã thuộc về một khách hàng khác." }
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

- **Chuẩn hóa trước khi kiểm:** cắt khoảng trắng đầu/cuối; SĐT bỏ dấu cách, dấu chấm, dấu gạch ngang.
- **Họ tên:** bắt buộc, tối đa 100 ký tự.
- **SĐT:** bắt buộc, đúng 10 chữ số, bắt đầu bằng 0, không trùng (DB có ràng buộc UNIQUE → `409`).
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
- `OrderCustomerService` (cho màn tạo đơn) giữ giao diện đồng bộ `ICustomerService` nên chờ API bằng `GetAwaiter().GetResult()`. Chỗ gọi luôn nằm trong `Task.Run` nên không chặn UI; nếu thêm chỗ gọi mới, cũng phải bọc `Task.Run`.

## 6. Cách kiểm thử nhanh

1. Chạy API: `dotnet run --project catstume.Api`, mở Swagger `/swagger`.
2. Đăng nhập bằng `POST /api/auth/login`, bấm **Authorize** và dán token.
3. Dùng tài khoản demo để kiểm tra:

| Ca kiểm tra | Kết quả mong đợi |
| :--- | :--- |
| Không gửi token | 401 |
| Đăng nhập `warehouse`, gọi `GET /api/customers` | 403 |
| `admin` / `manager` / `staff` gọi `GET /api/customers` | 200 |
| `POST` SĐT `12345` | 400 |
| `POST` hai lần cùng SĐT | lần 2 trả 409 |
| `POST` họ tên rỗng, họ tên 101 ký tự, địa chỉ 301 ký tự | 400 |
| `GET /api/customers/999999` | 404 |
| `GET /api/customers?limit=0` | 400 |
| `DELETE` khách chưa có đơn | 200, `deleted = true` |
| `DELETE` khách đã có đơn | 200, `deleted = false`; khách còn trong danh sách với `isActive = false` |
| `GET .../spending` của khách có 1 đơn Cancelled | `totalSpent` không tính đơn hủy, `cancelledOrderCount` = 1 |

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
