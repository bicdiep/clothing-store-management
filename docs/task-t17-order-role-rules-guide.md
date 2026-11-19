# T17 – Quy tắc đơn hàng theo vai trò

> Người làm: Thư. Phần server đã có từ T16 (`OrdersController`); T17 bổ sung giao diện theo vai trò và kiểm chứng.

## 1. Quy tắc

| Việc | Admin | Manager | Sales | Warehouse |
| :--- | :---: | :---: | :---: | :---: |
| Xem danh sách / chi tiết đơn | Tất cả | Tất cả | **Chỉ đơn mình lập** | Tất cả (chỉ xem) |
| Tạo đơn | Có | Có | Có | Không |
| Đổi trạng thái (xác nhận, giao, hoàn tất) | Có | Có | Có (chỉ đơn của mình) | Không |
| Hủy đơn, hoàn tồn kho | Có | Có | Không | Không |

- Mỗi đơn ghi `created_by` = id người lập, lấy từ JWT (không nhận từ client).
- Sales xem hoặc sửa đơn của người khác nhận **404** (không lộ việc đơn đó có tồn tại).

## 2. Ở đâu kiểm quyền

- **Server (bảo mật thật):** `OrdersController` dùng policy `AllRoles`, `OrderStaff`, `AdminOrManager`; Sales được lọc theo `created_by` ở truy vấn SQL (danh sách, chi tiết, đổi trạng thái).
- **Giao diện (chỉ để trải nghiệm):** `OrderPermissions` (client) ẩn nút "Hủy đơn" với Sales/Warehouse, ẩn nút chuyển trạng thái với Warehouse, khóa nút "Lưu đơn" với Warehouse. Dù nút bị ẩn hay bị bỏ qua, server vẫn từ chối.

## 3. Kết quả kiểm chứng (chạy thật, 4 tài khoản demo)

Dữ liệu: 21 đơn; đơn #22 do `staff` lập (đã hủy khi test T16), các đơn còn lại là dữ liệu cũ gán cho admin.

| Trường hợp | Kết quả |
| :--- | :---: |
| Admin / Manager / Warehouse xem danh sách | 21 đơn |
| Staff xem danh sách | 1 đơn (#22, đúng đơn mình lập) |
| Staff GET `/orders/22` (đơn mình) | 200 |
| Staff GET `/orders/19` (đơn người khác) | 404 |
| Manager, Warehouse GET `/orders/22`, `/orders/19` | 200 |
| `createdBy` của đơn #22 = id của staff | Khớp |
| Staff lọc `status=Cancelled` / `Pending` | 1 / 0 (chỉ trong đơn của mình) |
| Staff tìm `keyword=Khoa` (khách của đơn người khác) | 0 |
| Admin tìm `keyword=Khoa` | 2 |
| Staff PUT status đơn người khác | 404 |
| Staff hủy đơn (kể cả đơn của mình) | 403 |
| Warehouse tạo đơn / đổi trạng thái / hủy đơn | 403 |
