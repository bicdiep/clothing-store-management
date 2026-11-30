# BÁO CÁO KIỂM THỬ CHÉO VÒNG 2: MODULE SẢN PHẨM, KHO VÀ AI (KIÊN)

- **Người kiểm thử:** Lê Huỳnh Anh Thư (24120226) · **Người phát triển:** Nguyễn Đình Trung Kiên (24120195)
- **Ngày thực hiện:** 30/11/2026 · **Nhánh:** `main` tại commit `0d184c4`
- **Phạm vi:** API Sản phẩm, Biến thể, Kho, Trạng thái bán, và phạm vi quyền của Trợ lý AI (K14, K15)
- **Phương pháp:** kiểm thử hộp đen qua HTTP vào Web API chạy local (`http://localhost:5000`, AI ở chế độ `mock`), bốn tài khoản demo `admin`, `manager`, `staff`, `warehouse`, database Supabase đã seed. Tập trung vào ca biên, dữ liệu sai và vượt quyền, là những ca bộ test của Kiên chưa phủ. Vòng 1 (giữa kỳ, do Uyên làm) xem [cross-test-product-inventory-report.md](cross-test-product-inventory-report.md).
- **Chưa phủ:** giao diện WinUI (chỉ kiểm API), công cụ AI khi gọi Gemini thật.

## 1. Tổng hợp

| Tổng ca | Pass | Fail | Tỷ lệ |
|:---:|:---:|:---:|:---:|
| **66** | **60** | **6** | 91% |

Lần chạy đầu có 9 ca fail. Tôi đối chiếu từng ca với mã nguồn: **6 ca là lỗi thật của API** (BUG-K-01 đến BUG-K-06), 3 ca là do tôi đặt kỳ vọng sai (mục 3) nên đã tính lại thành pass.

**Kết luận:** không có lỗi bảo mật hay phân quyền. Cả 6 lỗi đều là thiếu kiểm tra đầu vào ở API, khiến server trả `500` hoặc nhận dữ liệu không hợp lệ thay vì trả `400`/`404`. Không lỗi nào làm hỏng dữ liệu.

## 2. Lỗi tìm thấy (cần Kiên sửa) và một góp ý chung

| Mã | Mức | Ca kiểm thử | Mong đợi | Thực tế | Gợi ý |
|---|:---:|---|---|---|---|
| BUG-K-01 | Trung bình | `POST /api/products` với giá `1e15` (vượt `NUMERIC(12,0)`) | `400` | `500` | Chặn giá tối đa trong validator |
| BUG-K-02 | Trung bình | `POST /api/products` với `categoryId = 999999` (không tồn tại) | `400` hoặc `404` | `500` (vi phạm khóa ngoại) | Kiểm danh mục tồn tại, trả `400` |
| BUG-K-03 | Thấp | `POST /api/products` với `imageUrl = "ftp://a/b.png"` | `400` | `201`, đã lưu | Áp luật "URL phải bắt đầu `http://` hoặc `https://`" ở API (hiện chỉ có ở giao diện WinUI) |
| BUG-K-04 | Trung bình | `POST /api/products/999999/variants` (sản phẩm không tồn tại) | `404` | `500` | Kiểm sản phẩm tồn tại trước khi thêm biến thể |
| BUG-K-05 | Trung bình | `POST /api/inventory/receive` với `quantity = 2147483647` khi tồn đang > 0 | `400` | `500`, `detail: "22003: integer out of range"` | Chặn số lượng nhập tối đa và tồn sau nhập vượt `int` |
| BUG-K-06 | Thấp | `POST /api/inventory/receive` với `note` dài 5000 ký tự | `400` | `500` | Giới hạn độ dài ghi chú (khớp cột `stock_movements.note`) |
| GÓP Ý-07 | Thấp | Ở ca BUG-K-05, `500` lộ nguyên văn lỗi Postgres trong `detail` | Thông báo tiếng Việt chung | `"22003: integer out of range"` | `ExceptionHandlingMiddleware` không nên trả `exception.Message` thô cho lỗi chưa lường trước |

Ghi chú về góp ý 07: đây là hành vi chung của middleware (`Detail = exception.Message`), không riêng module của Kiên. Nên cân nhắc với cả nhóm.

## 3. Ca ban đầu tôi đặt kỳ vọng sai (không phải lỗi)

| Ca | Điều tôi tưởng | Thực tế đúng |
|---|---|---|
| X-VAR-02 | API chuẩn hóa SKU/size thành in hoa như giao diện giữa kỳ | API lưu nguyên giá trị gửi lên (`ct2-001-m-den`). Việc chống trùng vẫn không phân biệt hoa thường (xác nhận: SKU `CT2-001-M-DEN` bị từ chối `400` khi đã có `ct2-001-m-den`). Không phải lỗi |
| X-PRD-22 | `DELETE /api/products/{id}` bị chặn khi sản phẩm có lịch sử kho | Đây là **xóa mềm** (chuyển `Inactive`), trả `204` theo đúng thiết kế. Lịch sử không mất |
| X-VAR-03 | Trường tồn kho tên `stockQty` | API dùng `stockQuantity`, giá trị ban đầu đúng `0`. Do script của tôi đọc sai tên trường |

## 4. Các ca đạt (tóm tắt theo nhóm)

| Nhóm | Ca đạt |
|---|---|
| Tạo/sửa sản phẩm | Manager tạo `201`; Sales, Warehouse nhận `403`; không token `401`; tên rỗng `400`; tên 201 ký tự `400`; tên 200 ký tự (biên) `201`; giá `0`, `-1`, `150000.5` đều `400`; body sai kiểu `400`; sửa giá thành công và đọc lại đúng `180000`; sửa sản phẩm không tồn tại `404` |
| Đọc và lọc | ID không tồn tại, `-1`, không phải số: `404`; keyword chứa SQL injection trả `200` và bảng `products` còn nguyên (29 dòng); keyword `%` `200`; `isActive=maybe` `400`; `minPrice > maxPrice` hiện trả `200` (danh sách rỗng) |
| Biến thể | Thêm `201`, tồn ban đầu `0`; trùng size+màu không phân biệt hoa thường `400`; trùng SKU `400`; SKU rỗng `400`; SKU 200 ký tự `400`; Warehouse thêm `403`; biến thể không tồn tại `404`; xóa biến thể đã có lịch sử kho bị chặn `400` |
| Kho | Warehouse nhập `200`; Sales nhập/điều chỉnh `403`; số lượng `0`, `-5` `400`; biến thể không tồn tại `404`; nhập `1.000.000` `200`; điều chỉnh về `6` `200`; điều chỉnh âm `400`; lịch sử kho ghi đúng dòng; low-stock: Warehouse `200`, Sales `403` |
| Trạng thái bán | Warehouse ngưng bán `200`; Sales đổi trạng thái `403`; **tạo đơn với biến thể của sản phẩm `Inactive` bị chặn `400`** |
| AI | Sales không có `get_low_stock`; Warehouse không có `create_order`; chat rỗng `400`; chat 5000 ký tự `400`; không token `401`; history giả `role=system` không nâng quyền; **số đơn không đổi sau khi nhờ AI tạo đơn (300 → 300)**; Sales hỏi doanh thu toàn hệ thống bị từ chối kèm lời giải thích |

Ghi nhận thêm (không phải lỗi): `minPrice > maxPrice` ở API trả `200` thay vì `400`. Giao diện WinUI đã chặn ca này (TC-SRC-24 vòng 1) nên chỉ là chênh lệch nhỏ giữa API và giao diện.

## 5. Dữ liệu thử còn lại trong database

API không cho xóa cứng sản phẩm, và biến thể đã có lịch sử kho không xóa được, nên các bản ghi thử tôi tạo vẫn còn. Cả hai sản phẩm đều ở trạng thái `Inactive`, không hiện trong danh sách đang bán:

| Bản ghi | Mô tả |
|---|---|
| Sản phẩm #177 `CT2 Ao test` | Kèm biến thể #297 (SKU `ct2-001-m-den`, tồn 1.000.027 do ca nhập thử, có lịch sử kho) |
| Sản phẩm #178 | Tên gồm 200 ký tự `b`, không có biến thể |

Số sản phẩm đang có là 29 thay vì 25 như seed (gồm cả các sản phẩm thử từ bộ test tự động của nhóm). Nên chạy lại `seed.sql` trước khi quay video demo và nộp bài.

## 6. Việc tiếp theo

1. Kiên sửa BUG-K-01 đến BUG-K-06 và thêm test tự động tương ứng vào `ProductInventoryApiTests`.
2. Nhóm quyết định có sửa góp ý 07 ở middleware chung không.
3. Sau khi sửa, chạy lại bộ ca X-PRD/X-VAR/X-INV trong báo cáo này để xác nhận.
