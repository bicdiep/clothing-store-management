# DANH SÁCH ENDPOINT – CATSTUME WEB API

> **Nguồn:** đối chiếu trực tiếp từ các `Controller` trong `catstume/catstume.Api/Controllers/` (Task T20).
> **Base URL:** `http://localhost:5000/api` · **Swagger UI:** `http://localhost:5000/swagger`
> **Xác thực:** header `Authorization: Bearer <jwt>`. Lỗi trả về dạng `application/problem+json` (RFC 7807).
> Mô tả chi tiết quy ước và ma trận quyền: [role-matrix-and-api-contract.md](role-matrix-and-api-contract.md). Kiến trúc: [architecture-3-tier.md](architecture-3-tier.md).

## Chú giải quyền

| Ký hiệu | Policy | Vai trò được phép |
|---|---|---|
| Công khai | `[AllowAnonymous]` | Không cần đăng nhập |
| Đã đăng nhập | `[Authorize]` | Mọi tài khoản hợp lệ |
| Tất cả | `AllRoles` | Admin, Manager, Sales, Warehouse |
| A | `AdminOnly` | Admin |
| A+M | `AdminOrManager` | Admin, Manager |
| A+M+S | `OrderStaff` | Admin, Manager, Sales |
| A+M+W | `InventoryStaff` | Admin, Manager, Warehouse |

Mã lỗi chung: `401` thiếu/sai/hết hạn token hoặc phiên bị thu hồi; `403` đúng token nhưng sai vai trò; `400` dữ liệu không hợp lệ; `404` không tìm thấy.

---

## 1. Hệ thống

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| GET | `/api/health` | Công khai | Kiểm tra server còn sống |
| GET | `/api/access-check/any-role` | Tất cả | Endpoint mẫu kiểm tra phân quyền (T15) |
| GET | `/api/access-check/admin-only` | A | Như trên |
| GET | `/api/access-check/admin-manager` | A+M | Như trên |
| GET | `/api/access-check/order-staff` | A+M+S | Như trên |
| GET | `/api/access-check/inventory-staff` | A+M+W | Như trên |
| GET | `/api/access-check/no-attribute` | Đã đăng nhập (qua `FallbackPolicy`) | Chứng minh endpoint quên gắn `[Authorize]` vẫn bị chặn |

## 2. Xác thực (`/api/auth`)

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| POST | `/api/auth/login` | Công khai | Đăng nhập, trả JWT, thời hạn và thông tin người dùng |
| GET | `/api/auth/me` | Đã đăng nhập | Thông tin tài khoản hiện tại |
| POST | `/api/auth/change-password` | Đã đăng nhập | Đổi mật khẩu (cần mật khẩu hiện tại) |

## 3. Đơn hàng (`/api/orders`)

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| GET | `/api/orders` | Tất cả | Danh sách, có lọc. **Sales chỉ thấy đơn do mình lập** |
| GET | `/api/orders/{id}` | Tất cả | Chi tiết đơn (Sales chỉ đơn của mình) |
| POST | `/api/orders` | A+M+S | Tạo đơn trong một transaction; server tự tính lại tiền, trừ tồn |
| PUT | `/api/orders/{id}/status` | A+M+S | Chuyển trạng thái theo `Pending → Confirmed → Shipping → Completed` |
| POST | `/api/orders/{id}/cancel` | A+M | Hủy đơn, hoàn tồn kho, ghi lý do |

## 4. Khách hàng (`/api/customers`) – quyền A+M+S cho toàn bộ

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/customers` | Danh sách, tìm theo tên hoặc số điện thoại |
| GET | `/api/customers/{id}` | Chi tiết |
| POST | `/api/customers` | Thêm khách hàng (số điện thoại duy nhất) |
| PUT | `/api/customers/{id}` | Sửa |
| DELETE | `/api/customers/{id}` | Xóa mềm (ngưng hoạt động) |
| GET | `/api/customers/{id}/orders` | Lịch sử mua (Sales chỉ đơn mình lập) |
| GET | `/api/customers/{id}/spending` | Tổng chi tiêu |

## 5. Sản phẩm và biến thể

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| GET | `/api/products` | Tất cả | Tra cứu, lọc theo danh mục, giá, size, màu, trạng thái |
| GET | `/api/products/{id}` | Tất cả | Chi tiết sản phẩm kèm biến thể |
| GET | `/api/products/categories` | Tất cả | Danh mục dùng cho bộ lọc |
| GET | `/api/products/low-stock` | A+M+W | Sản phẩm sắp hết hàng |
| POST | `/api/products` | A+M | Thêm sản phẩm |
| PUT | `/api/products/{id}` | A+M | Sửa sản phẩm |
| DELETE | `/api/products/{id}` | A+M | Xóa sản phẩm |
| PUT | `/api/products/{id}/status` | A+M+W | Mở bán / ngưng bán |
| GET | `/api/products/{productId}/variants` | Tất cả | Danh sách biến thể |
| GET | `/api/variants/{variantId}` | Tất cả | Chi tiết một biến thể |
| POST | `/api/products/{productId}/variants` | A+M | Thêm biến thể |
| PUT | `/api/products/{productId}/variants/{variantId}` | A+M | Sửa biến thể |
| DELETE | `/api/products/{productId}/variants/{variantId}` | A+M | Xóa biến thể |

## 6. Kho (`/api/inventory`)

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| GET | `/api/inventory` | Tất cả | Tồn kho theo biến thể |
| GET | `/api/inventory/movements` | Tất cả | Lịch sử biến động kho |
| POST | `/api/inventory/receive` | A+M+W | Nhập hàng |
| POST | `/api/inventory/adjust` | A+M+W | Điều chỉnh sau kiểm kê |

## 7. Danh mục (`/api/categories`)

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| GET | `/api/categories` | Tất cả | Danh sách, tìm theo từ khóa |
| GET | `/api/categories/{id}` | Tất cả | Chi tiết |
| POST | `/api/categories` | A+M | Thêm |
| PUT | `/api/categories/{id}` | A+M | Sửa |
| DELETE | `/api/categories/{id}` | A+M | Xóa (chặn nếu còn sản phẩm) |
| PATCH | `/api/categories/{id}/status` | A+M | Đổi trạng thái |

## 8. Báo cáo (`/api/reports`)

| Method | Đường dẫn | Quyền | Mô tả |
|---|---|---|---|
| GET | `/api/reports/kpi` | A+M | KPI tổng quan cho Dashboard |
| GET | `/api/reports/revenue/daily` | A+M | Doanh thu theo ngày (loại đơn hủy) |
| GET | `/api/reports/revenue/monthly` | A+M | Doanh thu theo tháng |
| GET | `/api/reports/products/top` (bí danh `/best-selling`) | A+M | Sản phẩm bán chạy |
| GET | `/api/reports/orders/status` | A+M | Phân bổ đơn theo trạng thái |
| GET | `/api/reports/payment-methods` | A+M | Doanh thu theo phương thức thanh toán |
| GET | `/api/reports/staff-sales` | A+M | Doanh số từng nhân viên |
| GET | `/api/reports/my-sales` | A+M+S | Doanh số của chính người đang đăng nhập |

## 9. Quản lý người dùng (`/api/users`) – quyền A cho toàn bộ

| Method | Đường dẫn | Mô tả |
|---|---|---|
| GET | `/api/users` | Danh sách, lọc `keyword`, `role`, `isActive` |
| GET | `/api/users/{id}` | Chi tiết (id là GUID) |
| POST | `/api/users` | Tạo tài khoản |
| PUT | `/api/users/{id}/status` | Khóa / mở khóa (Admin không tự khóa mình) |
| PUT | `/api/users/{id}/role` | Gán vai trò (Admin không tự đổi vai trò của mình) |
| POST | `/api/users/{id}/reset-password` | Đặt lại mật khẩu |

## 10. Trợ lý AI (`/api/ai`) – quyền Tất cả

| Method | Đường dẫn | Mô tả |
|---|---|---|
| POST | `/api/ai/chat` | Gửi câu hỏi; công cụ bị chặn theo vai trò, mọi lần gọi ghi `ai_audit_logs`. `400` câu hỏi rỗng/quá dài, `503` lỗi dịch vụ LLM |
| GET | `/api/ai/tools` | Danh sách công cụ và `isAllowed` theo vai trò hiện tại |

Công cụ AI: `get_products`, `get_inventory`, `get_low_stock`, `search_orders`, `get_customer_orders`, `get_sales_report`, `create_order` (chỉ đề xuất, không ghi database khi chưa xác nhận).

---

## Thống kê

Tổng cộng **61 endpoint** (62 đường dẫn tính cả bí danh `/best-selling`) trên 12 controller. Test tự động bao phủ Auth, ma trận quyền, Đơn hàng, Khách hàng, Người dùng, Sản phẩm/Kho, Danh mục, Báo cáo và AI (xem [báo cáo chất lượng](quality-report-final.md)). Postman: `docs/postman/Catstume-Auth.postman_collection.json`, `docs/postman/Catstume-Orders.postman_collection.json`.
