# T16 – Đơn hàng qua API (hướng dẫn cho cả nhóm)

> Người làm: Thư. Server: `OrdersController` + `OrderRepository`. Client: `ApiOrderService` (thay `SqlOrderService`).

## 1. Endpoint

| Method | Đường dẫn | Vai trò | Ghi chú |
| :--- | :--- | :--- | :--- |
| GET | `/api/orders?keyword=&status=&fromDate=&toDate=` | Cả 4 vai trò | Tối đa 300 dòng. **Sales chỉ thấy đơn do mình lập**, Admin/Manager/Warehouse thấy tất cả |
| GET | `/api/orders/{id}` | Cả 4 vai trò | Kèm các dòng sản phẩm. Sales xem đơn người khác → 404 |
| POST | `/api/orders` | Admin, Manager, Sales | Lập đơn trong 1 transaction, đơn bắt đầu ở `Pending`. Trả 201 |
| PUT | `/api/orders/{id}/status` | Admin, Manager, Sales | Body `{"status":"Confirmed"}`. Trả 204. Sales chỉ đổi được đơn của mình |
| POST | `/api/orders/{id}/cancel` | Admin, Manager | Body `{"reason":"..."}` (không bắt buộc). Hoàn tồn kho. Trả 204 |

## 2. Server tự quyết định, không tin client

Body tạo đơn chỉ gồm khách (không bắt buộc), phương thức thanh toán, ghi chú và danh sách `{variantId, quantity}`:

```json
{ "customerId": 3, "paymentMethod": "Cash", "note": "", "lines": [ { "variantId": 1, "quantity": 2 } ] }
```

- **Giá** lấy từ `products.price` trong DB, **tổng tiền** server tự tính. Client có gửi giá hay tổng cũng không được nhận.
- **Người tạo** (`created_by`) lấy từ JWT, không nhận từ body.
- Dòng trùng biến thể được gộp. Khách phải tồn tại và đang hoạt động. Sản phẩm ngưng bán không lập đơn được.
- Trừ tồn bằng `UPDATE ... WHERE stock_qty >= quantity`, nên không bán quá tồn kể cả khi 2 người đặt cùng lúc.
- Bất kỳ lỗi nào (hết hàng, sản phẩm sai, mất mạng...) → **rollback toàn bộ**, không để lại đơn dở.

## 3. Luật trạng thái

`Pending → Confirmed → Shipping → Completed`. Hủy được khi đang `Pending`, `Confirmed` hoặc `Shipping`. `Completed` và `Cancelled` là trạng thái kết thúc.

- `PUT .../status` với `Cancelled` bị từ chối (400): hủy phải dùng `POST .../cancel` để Sales không hủy được đơn.
- Hủy đơn khóa dòng `FOR UPDATE`, nên hai người cùng hủy một đơn không hoàn kho hai lần.

## 4. Mã lỗi

| Tình huống | Mã |
| :--- | :---: |
| Thiếu hoặc sai token | 401 |
| Sai vai trò (vd: Warehouse tạo đơn, Sales hủy đơn) | 403 |
| Đơn không tồn tại, hoặc Sales xem/sửa đơn người khác | 404 |
| Dữ liệu sai: đơn rỗng, số lượng ≤ 0, hết hàng, sai luật chuyển trạng thái, khách không hợp lệ... | 400 |

## 5. Dùng ở client

`OrderServices.Orders` đã trỏ tới `ApiOrderService`. Các màn hình Đơn hàng không đổi cách gọi. Lỗi 400/404/409 từ server được đổi thành `InvalidOperationException` với đúng câu thông báo của server; lỗi 401/403/mất mạng giữ là `ApiException`.

## 6. Kết quả kiểm tra (chạy thật với 4 tài khoản demo)

| Trường hợp | Kết quả |
| :--- | :---: |
| Không token GET `/orders` | 401 |
| Admin / Warehouse xem danh sách (20 đơn) | 200 |
| Sales xem danh sách (chỉ đơn của mình) | 200, rỗng |
| Sales xem `/orders/19` của người khác | 404 |
| Warehouse POST `/orders`, PUT status | 403 |
| Sales POST `/orders/{id}/cancel` | 403 |
| Sales PUT status = `Cancelled` | 400 |
| Đơn rỗng / số lượng 0 / biến thể không có / thanh toán sai / khách không có | 400 |
| Lọc trạng thái sai / `fromDate` > `toDate` | 400 |
| Đặt vượt tồn kho (1.000.000 cái) | 400, **số đơn và tồn kho không đổi** (rollback) |
