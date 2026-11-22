# U14 – Hóa đơn qua API, thêm dòng nhân viên lập đơn

> **Người phụ trách:** Uyên · **Phụ thuộc:** T16 (API đơn hàng) · **Hạn:** 19/11/2026
> **Xong khi:** Hóa đơn khớp đơn.

## 1. Tóm tắt

| Phần | File | Thay đổi |
| :--- | :--- | :--- |
| DTO dùng chung | `catstume.Core/DTOs/Orders/OrderDtos.cs` | `OrderSummaryDto` thêm `CreatedByName`, `CreatedByUsername` (cả danh sách và chi tiết) |
| Truy vấn | `catstume.Api/Repositories/OrderRepository.cs` | `SearchAsync`, `GetByIdAsync`: `LEFT JOIN users u ON u.id = o.created_by` |
| Model client | `catstume/Orders/Models/OrderDetail.cs` (mới), `OrderSummary.cs` | `OrderDetail` = đơn + các dòng từ **một** response; `FindMismatch()` kiểm tra khớp |
| Service client | `IOrderService`, `ApiOrderService`, `StubOrderService` | `GetOrderDetails(id)` (chỉ trả dòng) → `GetOrderDetail(id)` (đơn + dòng) |
| Hóa đơn | `catstume/Orders/InvoiceExporter.cs` | Nhận `OrderDetail`; dòng **Nhân viên lập đơn**; dải "ĐÃ HỦY"; giờ in |
| Màn hình | `catstume/Orders/OrdersPage.xaml.cs` | Xuất hóa đơn và Chi tiết lấy lại đơn từ API; Chi tiết hiện người lập đơn |

Không có endpoint mới, không cần migration: cột `orders.created_by` đã có từ U11 và T16 đã ghi người tạo lấy từ JWT.

## 2. API

`GET /api/orders` và `GET /api/orders/{id}` trả thêm hai trường:

```json
{
  "orderId": 22,
  "createdBy": "6f1c…",
  "createdByName": "Nhân viên bán hàng",
  "createdByUsername": "staff",
  "...": "các trường cũ giữ nguyên"
}
```

- Dùng `LEFT JOIN` nên đơn cũ có `created_by = NULL` vẫn được trả về, hai trường mới là `null`.
- Tài khoản bị khóa vẫn hiện tên (khóa không xóa dòng `users`; FK `ON DELETE RESTRICT`).
- Quyền không đổi so với T16/T17: không token → 401; Sales xem đơn của người khác → 404; Admin, Manager, Warehouse xem mọi đơn.

## 3. Vì sao "hóa đơn khớp đơn"

Trước U14, hóa đơn ghép **phần đầu** từ dòng trong danh sách đã tải (có thể cũ vài phút) với **các dòng** lấy từ một lần gọi khác. Nếu trong lúc đó đơn bị hủy hoặc đổi trạng thái, hóa đơn in ra trạng thái sai.

Từ U14:

1. Bấm **Xuất hóa đơn** → client gọi lại `GET /api/orders/{id}`; phần đầu, người lập đơn và các dòng cùng lấy từ response đó.
2. Client kiểm tra trùng mã đơn trả về và `FindMismatch()`:
   - đơn phải có ít nhất 1 dòng;
   - mỗi dòng có SL > 0 và đơn giá ≥ 0 (dòng sai có thể bù trừ nhau mà tổng vẫn khớp);
   - `Σ(đơn giá × SL)` của các dòng = `total_amount` do server lưu;
   - `Σ SL` = `itemCount`.
   Sai bất kỳ điều nào → **không** mở hộp thoại lưu file, báo *"Không xuất hóa đơn vì dữ liệu không khớp đơn hàng…"*. Server vốn tự tính tổng từ chính các dòng lúc tạo đơn (T16), nên lệch chỉ xảy ra khi dữ liệu bị sửa tay trong DB; khi đó không in hóa đơn sai cho khách.
3. Đơn **Đã hủy** vẫn xuất được (để lưu hồ sơ) nhưng có dải đỏ *"ĐƠN HÀNG ĐÃ HỦY – HÓA ĐƠN KHÔNG CÓ GIÁ TRỊ THANH TOÁN"*.
4. Hóa đơn chỉ in **họ tên** nhân viên; tên đăng nhập chỉ hiện trong hộp thoại Chi tiết nội bộ, không đưa cho khách. Đơn cũ không có người lập in *"Không rõ (đơn cũ)"*.
5. Nút **Xuất hóa đơn** và **Chi tiết** bị tắt trong lúc đang tải. Bấm nhiều lần sẽ mở nhiều hộp thoại cùng lúc; với Chi tiết, WinUI chỉ cho mở một `ContentDialog` tại một thời điểm, cái thứ hai ném ngoại lệ.

## 4. Kết quả kiểm thử API (21/11/2026, Supabase dùng chung, chỉ đọc)

| # | Ca kiểm thử | Mong đợi | Thực tế |
| :-: | :--- | :-: | :-: |
| 1 | `GET /orders/22` không token | 401 | 401 ✅ |
| 2 | Admin `GET /orders/22` (đơn do staff lập) | 200, `createdByName` = "Nhân viên bán hàng", `createdByUsername` = "staff" | đúng ✅ |
| 3 | Manager `GET /orders/19` | 200, người lập "Quản trị viên" | đúng ✅ |
| 4 | Warehouse `GET /orders/19` | 200 (chỉ xem) | 200 ✅ |
| 5 | Sales (staff) `GET /orders/22` – đơn của mình | 200 | 200 ✅ |
| 6 | Sales (staff) `GET /orders/19` – đơn của admin | 404 | 404 ✅ |
| 7 | Admin `GET /orders/999999` | 404 | 404 ✅ |
| 8 | Sales `GET /orders` | chỉ đơn có `createdByUsername` = staff | 1 đơn, đúng ✅ |
| 9 | Quy tắc khớp chạy trên **toàn bộ 21 đơn** hiện có | 0 đơn lệch (không chặn nhầm) | 0 ✅ |

Chưa kiểm thử tự động phía giao diện (dự án chưa có project test cho WinUI, T18 phụ trách). Kiểm tra tay trên app:

| # | Bước | Mong đợi |
| :-: | :--- | :--- |
| UI-1 | Đăng nhập admin → Đơn hàng → Xuất hóa đơn đơn #19 | File HTML có dòng "Nhân viên lập đơn: Quản trị viên", tổng = tổng trên thẻ đơn |
| UI-2 | Xuất hóa đơn đơn #22 (đã hủy) | Có dải đỏ "ĐƠN HÀNG ĐÃ HỦY…", người lập "Nhân viên bán hàng" |
| UI-3 | Mở danh sách, dùng máy khác hủy một đơn, rồi bấm Xuất hóa đơn đơn đó (không tải lại) | Hóa đơn ghi trạng thái **Đã hủy** (lấy từ API lúc xuất) |
| UI-4 | Chi tiết đơn #22 | Hiện "Nhân viên lập đơn: Nhân viên bán hàng (@staff)" |
| UI-5 | Đăng nhập staff → chỉ thấy đơn của mình, xuất hóa đơn được | Như UI-1 |
