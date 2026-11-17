# T15 – Phân quyền RBAC phía server (hướng dẫn cho cả nhóm)

> Người làm: Thư. Áp dụng cho mọi controller trong `catstume.Api`.

## 1. Cách gắn quyền cho endpoint

Dùng policy trong `Authorization/AuthPolicies.cs`:

```csharp
[Authorize(Policy = AuthPolicies.OrderStaff)]   // Admin, Manager, Sales
[HttpPost]
public IActionResult CreateOrder(...) { ... }
```

| Policy | Vai trò được vào | Ví dụ endpoint |
| :--- | :--- | :--- |
| `AdminOnly` | Admin | `/api/users/*` |
| `AdminOrManager` | Admin, Manager | Thêm/sửa/xóa sản phẩm, danh mục; hủy đơn; báo cáo toàn hệ thống |
| `OrderStaff` | Admin, Manager, Sales | Khách hàng; tạo đơn; đổi trạng thái đơn; `/reports/my-sales` |
| `InventoryStaff` | Admin, Manager, Warehouse | `/inventory/adjust`, `/products/low-stock` |
| `AllRoles` | Cả 4 vai trò | Xem sản phẩm, danh mục, danh sách đơn, `/ai/chat` |

- Endpoint nào **quên** gắn thuộc tính vẫn bắt buộc đăng nhập (FallbackPolicy) → thiếu token trả `401`.
- Endpoint công khai phải ghi rõ `[AllowAnonymous]` (hiện có: `POST /api/auth/login`, `GET /api/health`).

## 2. Lấy người đang gọi API

```csharp
using catstume.Api.Authorization;

Guid? userId = User.GetUserId();     // id người dùng trong token
string? role = User.GetRoleName();   // "Admin" | "Manager" | "Sales" | "Warehouse"
bool all    = User.CanViewAllData(); // true với Admin/Manager
```

Ví dụ lọc đơn của Sales: `if (!User.CanViewAllData() && role == Sales) query.Where(o => o.CreatedBy == userId)`.

## 3. Mã lỗi

| Tình huống | Mã | Body |
| :--- | :---: | :--- |
| Không có token / token sai / hết hạn | 401 | ProblemDetails (`application/problem+json`) |
| Đã đăng nhập nhưng sai vai trò | 403 | ProblemDetails (`application/problem+json`) |

## 4. Kiểm tra nhanh bằng Postman/Swagger

Controller chẩn đoán `AccessCheckController` (`/api/access-check/...`) không có nghiệp vụ, chỉ để kiểm quyền:

| Endpoint | Admin | Manager | Sales | Warehouse | Không token |
| :--- | :---: | :---: | :---: | :---: | :---: |
| `/any-role` | 200 | 200 | 200 | 200 | 401 |
| `/admin-only` | 200 | 403 | 403 | 403 | 401 |
| `/admin-manager` | 200 | 200 | 403 | 403 | 401 |
| `/order-staff` | 200 | 200 | 200 | 403 | 401 |
| `/inventory-staff` | 200 | 200 | 403 | 200 | 401 |
| `/no-attribute` | 200 | 200 | 200 | 200 | 401 |

Các kết quả trên đã chạy thử thật với token của từng vai trò. Token sai hoặc hết hạn cũng trả 401.
