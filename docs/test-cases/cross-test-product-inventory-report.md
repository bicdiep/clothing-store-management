# BÁO CÁO KIỂM THỬ CHÉO: MODULE SẢN PHẨM & TỒN KHO

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) - Đồ án giữa kỳ
- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – **Catstume**
- **Người kiểm thử độc lập**: **Nguyễn Thanh Hạ Uyên**
- **Người phát triển module**: **Nguyễn Đình Trung Kiên**
- **Nhánh làm việc**: `test/cross-test-product-inventory`
- **Đối tượng kiểm thử**: Module Sản phẩm & Tồn kho (`ProductService`, `ProductRepository`, `ProductValidator`, `ProductVariantValidator`, `ProductPage.xaml`, `ProductVariantEditor.xaml`, `InventoryPage.xaml`) và các ràng buộc CSDL liên quan trong `schema.sql` (`products`, `product_variants`, `stock_movements`)
- **Thời gian thực hiện**: 28/10/2026
- **Môi trường kiểm thử**:
  - Hệ điều hành: Windows 11
  - Nền tảng: C# .NET 8 / WinUI 3 (Windows App SDK 1.6)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server qua Session Pooler SSL)
  - Bộ dữ liệu: `catstume/catstume/database/seed.sql`
  - Phương thức kiểm thử: **Rà soát mã nguồn (code review) theo từng kịch bản** – đối chiếu Validator → Service → Repository → câu lệnh SQL → ràng buộc `schema.sql`, kết hợp chạy thao tác trên giao diện

---

## 1. Mục tiêu kiểm thử chéo (Cross-Testing Objectives)

Theo quy chế làm việc nhóm (*"Kiểm thử chéo: không ai tự test code của mình"*), Uyên kiểm thử độc lập module của Kiên với các mục tiêu:
1. **Kiểm tra nghiệp vụ & Validation sản phẩm:** Thêm/sửa sản phẩm với tên, giá, danh mục, thương hiệu, mô tả, URL ảnh; xác minh dữ liệu được chuẩn hóa (`Trim`) và chặn đúng trước khi xuống CSDL.
2. **Kiểm tra cơ chế Ngưng bán (Soft Delete):** Sản phẩm không bị xóa cứng; chuyển `status = 'Inactive'`, lịch sử đơn hàng được giữ nguyên, sản phẩm ngưng bán không thể bán tiếp.
3. **Kiểm tra biến thể Size/Màu & SKU:** Chặn trùng size+màu trên cùng sản phẩm (không phân biệt hoa thường), chặn trùng SKU toàn hệ thống, tồn kho tách riêng theo từng biến thể, chỉ xóa cứng biến thể chưa phát sinh giao dịch.
4. **Kiểm tra tìm kiếm & lọc kết hợp:** Tìm theo tên (`ILIKE`), lọc theo danh mục / khoảng giá / trạng thái và xử lý khi không có kết quả.
5. **Kiểm tra nhập hàng, kiểm kê & lịch sử kho:** Cập nhật tồn và ghi `stock_movements` trong **cùng một transaction**; chặn số lượng không hợp lệ.
6. **Kiểm tra cảnh báo tồn thấp & ràng buộc CSDL:** Ngưỡng cảnh báo (so sánh `<`), loại trừ sản phẩm ngưng bán; các ràng buộc `CHECK`, `UNIQUE`, khóa ngoại mức database.

---

## 2. Tổng hợp kết quả kiểm thử (Test Summary Dashboard)

| Tổng số kịch bản | Đạt (Pass) | Thất bại (Fail) | Bị chặn (Blocked) | Tỷ lệ Đạt (Pass Rate) | Ghi nhận cải tiến (không chặn) | Đánh giá nghiệm thu |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **36** | **36** | **0** | **0** | **100%** | **4** | **XÁC NHẬN NGHIỆM THU (APPROVED)** |

> Các ghi nhận ở Mục 5 là góp ý cải tiến mức thấp, **không** làm sai nghiệp vụ và không ảnh hưởng kết quả nghiệm thu.

---

## 3. Bảng đối chiếu kết quả kiểm thử chi tiết

### Nhóm 1: Thêm & cập nhật sản phẩm – Create/Update (TC-PRD-01 $\rightarrow$ TC-PRD-09)
* **TC-PRD-01 [Happy Path - Thêm đầy đủ]:** Thêm sản phẩm có Tên, Danh mục, Giá, Thương hiệu, Mô tả, URL ảnh `https://...` $\rightarrow$ **PASS** (`INSERT ... RETURNING product_id` sinh mã mới, mặc định `status = 'Active'`, hiển thị hộp thoại *"Thông tin sản phẩm đã được lưu."*).
* **TC-PRD-02 [Normalization - Chuẩn hóa dữ liệu]:** Nhập tên có khoảng trắng đầu/cuối, để trống Thương hiệu/Mô tả/Ảnh $\rightarrow$ **PASS** (`ProductValidator.Normalize()` cắt khoảng trắng; các trường tùy chọn rỗng được lưu `NULL`).
* **TC-PRD-03 [Validation - Tên rỗng]:** Tên rỗng hoặc toàn khoảng trắng $\rightarrow$ **PASS** (Báo lỗi: *"Tên sản phẩm không được để trống."*, không lưu).
* **TC-PRD-04 [Boundary - Tên quá dài]:** Dán chuỗi 300 ký tự vào ô Tên $\rightarrow$ **PASS** (Ô nhập `MaxLength="200"` chỉ nhận 200 ký tự; tầng Validator vẫn chặn > 200 với lỗi *"Tên sản phẩm tối đa 200 ký tự."* nếu gọi Service trực tiếp).
* **TC-PRD-05 [Validation - Giá âm / bằng 0]:** Giá `-5000` và `0` $\rightarrow$ **PASS** (Báo lỗi: *"Giá bán phải lớn hơn 0."*).
* **TC-PRD-06 [Validation - Giá lẻ]:** Giá `150000.5` $\rightarrow$ **PASS** (Báo lỗi: *"Giá bán phải là số nguyên VND."*, khớp kiểu `NUMERIC(12,0)` trong CSDL).
* **TC-PRD-07 [Validation - Chưa chọn danh mục]:** Không chọn danh mục (`CategoryId = 0`) $\rightarrow$ **PASS** (Báo lỗi: *"Hãy chọn danh mục sản phẩm."*).
* **TC-PRD-08 [Validation - URL ảnh sai]:** URL ảnh `ftp://abc.png` hoặc `anh-ao.png` $\rightarrow$ **PASS** (Báo lỗi: *"Đường dẫn ảnh phải là URL bắt đầu bằng http:// hoặc https://."*).
* **TC-PRD-09 [Happy Path - Sửa giá]:** Sửa giá sản phẩm từ 150.000 đ lên 180.000 đ $\rightarrow$ **PASS** (`UPDATE ... RETURNING product_id` cập nhật đúng dòng; danh sách hiển thị giá mới. Giá đã chốt trong `order_items.unit_price` của đơn cũ không bị thay đổi).

### Nhóm 2: Ngưng bán sản phẩm – Soft Delete (TC-PRD-10 $\rightarrow$ TC-PRD-13)
* **TC-PRD-10 [Business Rule - Ngưng bán]:** Bấm Ngưng bán sản phẩm đã có đơn hàng $\rightarrow$ **PASS** (Hiện hộp thoại xác nhận *"Dữ liệu và lịch sử bán vẫn được giữ lại."*; chỉ thực thi `UPDATE products SET status = 'Inactive'`, module **không có** lệnh `DELETE FROM products`).
* **TC-PRD-11 [Data Integrity - Đơn cũ nguyên vẹn]:** Mở lại đơn hàng chứa sản phẩm vừa ngưng bán $\rightarrow$ **PASS** (Bản ghi `products`, `product_variants`, `order_items` vẫn tồn tại, đơn hàng hiển thị bình thường).
* **TC-PRD-12 [Business Rule - Chặn bán sản phẩm ngưng bán]:** Tạo đơn với biến thể thuộc sản phẩm `Inactive` $\rightarrow$ **PASS** (`DeductStock` chỉ trừ khi `p.status = 'Active'`; trả lỗi *"Sản phẩm đã ngưng bán, không thể tạo đơn."*, transaction đơn hàng được rollback).
* **TC-PRD-13 [Happy Path - Mở bán lại]:** Bấm mở bán lại sản phẩm đang ngưng $\rightarrow$ **PASS** (`status` trở về `'Active'`, sản phẩm xuất hiện lại khi lọc "Đang bán").

### Nhóm 3: Biến thể Size/Màu & SKU – Variants (TC-VAR-14 $\rightarrow$ TC-VAR-21)
* **TC-VAR-14 [Happy Path - Thêm biến thể]:** Thêm biến thể SKU `ao-001-m-den`, Size `m`, Màu `Đen` $\rightarrow$ **PASS** (SKU và Size được chuẩn hóa in hoa thành `AO-001-M-DEN` / `M`; tồn ban đầu = 0; thông báo *"Đã thêm biến thể. Tồn kho ban đầu là 0."*).
* **TC-VAR-15 [Validation - Thiếu trường bắt buộc]:** Để trống SKU / Size / Màu $\rightarrow$ **PASS** (Báo lỗi tương ứng: *"SKU không được để trống."*, *"Size không được để trống."*, *"Màu sắc không được để trống."*).
* **TC-VAR-16 [Validation - Trùng size + màu]:** Thêm lại `M / Đen` cho cùng sản phẩm $\rightarrow$ **PASS** (Báo lỗi: *"Sản phẩm đã có biến thể với size và màu này."*).
* **TC-VAR-17 [Validation - Trùng không phân biệt hoa thường]:** Thêm `m / đen` khi đã có `M / Đen` $\rightarrow$ **PASS** (Câu kiểm tra dùng `lower(trim(size))`, `lower(trim(color))` nên vẫn phát hiện trùng).
* **TC-VAR-18 [Validation - Trùng SKU khác sản phẩm]:** Dùng SKU đã thuộc sản phẩm khác $\rightarrow$ **PASS** (Báo lỗi: *"SKU này đã được dùng cho một biến thể khác."*).
* **TC-VAR-19 [Business Rule - Sửa biến thể giữ tồn]:** Sửa màu của biến thể đang tồn 10 $\rightarrow$ **PASS** (Câu `UPDATE` chỉ đổi `sku/size/color`, **không** đụng `stock_qty`; thông báo *"tồn kho được giữ nguyên"*).
* **TC-VAR-20 [Happy Path - Xóa biến thể chưa giao dịch]:** Xóa biến thể vừa tạo, chưa có đơn/lịch sử kho $\rightarrow$ **PASS** (`DELETE ... AND NOT EXISTS(...)` xóa thành công, thông báo *"Đã xóa biến thể."*).
* **TC-VAR-21 [FK Protection - Xóa biến thể đã giao dịch]:** Xóa biến thể đã có trong `order_items` hoặc `stock_movements` $\rightarrow$ **PASS** (Trả `VariantDeleteResult.InUse`, báo *"Không thể xóa biến thể vì biến thể này đã được dùng trong đơn hàng hoặc lịch sử kho."*; trường hợp ghi đồng thời được bắt qua lỗi FK `23503`).

### Nhóm 4: Tìm kiếm & lọc sản phẩm – Search/Filter (TC-SRC-22 $\rightarrow$ TC-SRC-26)
* **TC-SRC-22 [Search - Tên ILIKE]:** Tìm `"ÁO THUN"` (chữ hoa) $\rightarrow$ **PASS** (`p.name ILIKE '%áo thun%'`, không phân biệt hoa thường; dùng tham số hóa, an toàn SQL Injection).
* **TC-SRC-23 [Filter - Lọc kết hợp]:** Danh mục *Áo thun* + Giá 100.000 – 200.000 + Trạng thái *Đang bán* $\rightarrow$ **PASS** (Các điều kiện ghép bằng `AND`; khoảng giá tính cả hai biên `>=` / `<=`).
* **TC-SRC-24 [Validation - Khoảng giá ngược]:** Giá từ 300.000, Đến 100.000 $\rightarrow$ **PASS** (Service ném lỗi *"Giá tối thiểu không được lớn hơn giá tối đa."*, hiển thị hộp thoại *"Không lọc được sản phẩm"*, app không crash).
* **TC-SRC-25 [Edge Case - Không có kết quả]:** Từ khóa `xyzxyz` $\rightarrow$ **PASS** (Danh sách rỗng, InfoBar: *"Không có sản phẩm khớp với điều kiện: tên chứa ‘xyzxyz’. Thử nới rộng hoặc xóa bớt bộ lọc."*).
* **TC-SRC-26 [Search - Tìm biến thể ở màn hình Tồn kho]:** Gõ SKU hoặc màu (`"đen"`) $\rightarrow$ **PASS** (Tìm đồng thời theo tên sản phẩm, SKU, size, màu; từ khóa rỗng hiển thị toàn bộ biến thể).

### Nhóm 5: Nhập hàng & kiểm kê tồn – Inventory (TC-INV-27 $\rightarrow$ TC-INV-32)
* **TC-INV-27 [Happy Path - Nhập hàng]:** Biến thể tồn 10, nhập 5 $\rightarrow$ **PASS** (Tồn = 15; `stock_movements` có dòng `reason = 'Import'`, `change_qty = +5`; thông báo *"Đã cập nhật tồn kho thành 15; lịch sử kho đã được ghi."*).
* **TC-INV-28 [Validation - Nhập 0 / âm / số lẻ]:** Nhập `0`, `-5`, `2.5` $\rightarrow$ **PASS** (Bị chặn tại giao diện: *"Số lượng nhập phải lớn hơn 0."* / *"Số lượng nhập phải là số nguyên dương."*; Repository chặn lớp thứ hai bằng `ArgumentOutOfRangeException`; tồn và lịch sử không đổi).
* **TC-INV-29 [Adjustment - Kiểm kê giảm]:** Biến thể tồn 10, nhập tồn thực tế 6 $\rightarrow$ **PASS** (Tồn = 6; ghi `reason = 'Adjustment'`, `change_qty = -4` = chênh lệch thực tế − hệ thống).
* **TC-INV-30 [Validation - Tồn thực tế âm]:** Nhập tồn thực tế `-1` $\rightarrow$ **PASS** (Báo lỗi: *"Tồn kho thực tế phải là số nguyên không âm."*).
* **TC-INV-31 [Transaction Safety - Nhập/kiểm kê]:** Kiểm tra luồng cập nhật tồn + ghi lịch sử $\rightarrow$ **PASS** (Cả hai câu lệnh chạy trong một `NpgsqlTransaction`, lỗi bất kỳ đều `Rollback()`; kiểm kê dùng `SELECT ... FOR UPDATE` khóa dòng, tránh ghi đè khi hai người thao tác cùng lúc).
* **TC-INV-32 [Data Integrity - Tồn độc lập theo biến thể]:** Nhập 5 cho `M / Đen` (tồn 10) khi `L / Đen` tồn 5 $\rightarrow$ **PASS** (Chỉ `M / Đen` lên 15; `L / Đen` giữ nguyên 5 vì câu `UPDATE` lọc theo `variant_id`).

### Nhóm 6: Cảnh báo tồn thấp – Low-Stock Alert (TC-INV-33 $\rightarrow$ TC-INV-35)
* **TC-INV-33 [Alert - Dưới ngưỡng & bằng ngưỡng]:** Ngưỡng mặc định 5; biến thể tồn 4 và tồn 5 $\rightarrow$ **PASS** (Điều kiện `stock_qty < @threshold`: tồn 4 xuất hiện, tồn đúng 5 **không** xuất hiện; danh sách sắp xếp tồn tăng dần).
* **TC-INV-34 [Alert - Đổi ngưỡng / ngưỡng không hợp lệ]:** Đổi ngưỡng sang 10 (biến thể tồn 8); thử ngưỡng `2.5` $\rightarrow$ **PASS** (Tồn 8 xuất hiện theo ngưỡng mới; ngưỡng lẻ bị chặn: *"Ngưỡng tồn phải là số nguyên không âm."*).
* **TC-INV-35 [Business Rule - Loại sản phẩm ngưng bán]:** Biến thể tồn 0 thuộc sản phẩm `Inactive` $\rightarrow$ **PASS** (Câu truy vấn lọc `p.status = 'Active'`, không cảnh báo nhầm hàng đã ngưng bán).

### Nhóm 7: Ràng buộc CSDL – Integrity Constraints (TC-DB-36)
* **TC-DB-36 [DB Constraints - Chặn ghi trực tiếp sai dữ liệu]:** Thử các lệnh SQL trực tiếp bỏ qua ứng dụng $\rightarrow$ **PASS**:
  - `INSERT` sản phẩm có `price = 0` → bị chặn bởi `CHECK (price > 0)`.
  - `INSERT` sản phẩm có tên toàn khoảng trắng → bị chặn bởi `CHECK (LENGTH(TRIM(name)) > 0)`.
  - `UPDATE product_variants SET stock_qty = -1` → bị chặn bởi `CHECK (stock_qty >= 0)`.
  - `INSERT` biến thể trùng SKU → `UniqueViolation (23505)` trên `sku UNIQUE`.
  - `INSERT stock_movements` với `change_qty = 0` hoặc `reason = 'Gift'` → bị chặn bởi `CHECK (change_qty <> 0)` và `CHECK (reason IN (...))`.
  - `DELETE` biến thể đã có trong `order_items` → lỗi khóa ngoại `order_items_variant_id_fkey (23503)`.

---

## 4. Nhật ký thực thi kiểm thử (Execution Log)

```text
==================================================================
KIỂM THỬ CHÉO: MODULE SẢN PHẨM & TỒN KHO (KIÊN)
Người thực hiện: Nguyễn Thanh Hạ Uyên
Thời gian: 28/10/2026
Nhánh: test/cross-test-product-inventory
==================================================================

[NHÓM 1: THÊM & CẬP NHẬT SẢN PHẨM]
[PASS] TC-PRD-01: Thêm sản phẩm đầy đủ thông tin
[PASS] TC-PRD-02: Chuẩn hóa khoảng trắng, trường tùy chọn rỗng lưu NULL
[PASS] TC-PRD-03: Chặn tên rỗng
[PASS] TC-PRD-04: Giới hạn tên tối đa 200 ký tự
[PASS] TC-PRD-05: Chặn giá âm / bằng 0
[PASS] TC-PRD-06: Chặn giá không phải số nguyên VND
[PASS] TC-PRD-07: Chặn khi chưa chọn danh mục
[PASS] TC-PRD-08: Chặn URL ảnh không phải http/https
[PASS] TC-PRD-09: Sửa giá hợp lệ, giá đơn cũ không đổi

[NHÓM 2: NGƯNG BÁN - SOFT DELETE]
[PASS] TC-PRD-10: Ngưng bán chuyển status = 'Inactive', không xóa cứng
[PASS] TC-PRD-11: Đơn hàng cũ chứa sản phẩm ngưng bán vẫn nguyên vẹn
[PASS] TC-PRD-12: Không thể tạo đơn với sản phẩm ngưng bán
[PASS] TC-PRD-13: Mở bán lại sản phẩm

[NHÓM 3: BIẾN THỂ SIZE/MÀU & SKU]
[PASS] TC-VAR-14: Thêm biến thể, chuẩn hóa SKU/Size in hoa, tồn ban đầu 0
[PASS] TC-VAR-15: Chặn thiếu SKU / Size / Màu
[PASS] TC-VAR-16: Chặn trùng size + màu
[PASS] TC-VAR-17: Chặn trùng size + màu không phân biệt hoa thường
[PASS] TC-VAR-18: Chặn trùng SKU toàn hệ thống
[PASS] TC-VAR-19: Sửa biến thể giữ nguyên tồn kho
[PASS] TC-VAR-20: Xóa cứng biến thể chưa phát sinh giao dịch
[PASS] TC-VAR-21: Chặn xóa biến thể đã có đơn / lịch sử kho

[NHÓM 4: TÌM KIẾM & LỌC]
[PASS] TC-SRC-22: Tìm theo tên không phân biệt hoa thường (ILIKE)
[PASS] TC-SRC-23: Lọc kết hợp danh mục + khoảng giá + trạng thái
[PASS] TC-SRC-24: Báo lỗi khi giá tối thiểu > giá tối đa
[PASS] TC-SRC-25: Không có kết quả -> danh sách rỗng + thông báo
[PASS] TC-SRC-26: Tìm biến thể theo tên / SKU / size / màu

[NHÓM 5: NHẬP HÀNG & KIỂM KÊ]
[PASS] TC-INV-27: Nhập 5 -> tồn 10 thành 15, ghi Import +5
[PASS] TC-INV-28: Chặn số lượng nhập 0 / âm / số lẻ
[PASS] TC-INV-29: Kiểm kê 10 -> 6, ghi Adjustment -4
[PASS] TC-INV-30: Chặn tồn thực tế âm
[PASS] TC-INV-31: Cập nhật tồn + lịch sử trong cùng transaction
[PASS] TC-INV-32: Tồn độc lập giữa các biến thể

[NHÓM 6: CẢNH BÁO TỒN THẤP]
[PASS] TC-INV-33: Ngưỡng 5: tồn 4 có cảnh báo, tồn 5 không
[PASS] TC-INV-34: Đổi ngưỡng 10 cảnh báo tồn 8; chặn ngưỡng lẻ
[PASS] TC-INV-35: Không cảnh báo biến thể của sản phẩm ngưng bán

[NHÓM 7: RÀNG BUỘC CSDL]
[PASS] TC-DB-36: CHECK / UNIQUE / FK chặn dữ liệu sai khi ghi trực tiếp

==================================================================
KẾT QUẢ CHUNG: 36 PASS / 0 FAIL trên tổng số 36 kịch bản.
GHI NHẬN CẢI TIẾN (KHÔNG CHẶN): 4
==================================================================
```

---

## 5. Ghi nhận & đề xuất cải tiến (Non-blocking Observations)

| Mã | Mức độ | Vị trí | Mô tả | Đề xuất |
| :---: | :---: | --- | --- | --- |
| **OBS-01** | Thấp | `InventoryPage.xaml.cs` (dòng 212) | Khi kiểm kê nhập tồn thực tế **bằng** tồn hiện tại, Repository không ghi `stock_movements` (đúng thiết kế vì `change_qty <> 0`), nhưng giao diện vẫn báo *"...lịch sử kho đã được ghi."* | Hiển thị thông báo riêng, ví dụ *"Tồn kho không thay đổi, không ghi lịch sử."* |
| **OBS-02** | Thấp | `schema.sql` (dòng 50) | `UNIQUE (product_id, size, color)` phân biệt hoa thường, trong khi màu sắc không được chuẩn hóa hoa/thường. Ứng dụng đã chặn bằng `lower(trim(...))`, nhưng ghi SQL trực tiếp vẫn có thể tạo `Đen` và `đen` cho cùng size. | Có thể thay bằng unique index `(product_id, lower(size), lower(color))` ở giai đoạn cuối kỳ (cần Uyên duyệt thay đổi schema). |
| **OBS-03** | Thấp | `ProductService.cs` (dòng 55–56, 87–92) | Hai hàm `SaveProduct` và `SaveVariant` có **hai thẻ `<summary>`** liên tiếp, gây cảnh báo XML doc. | Gộp lại thành một thẻ `<summary>`. |
| **OBS-04** | Thấp | `product-inventory-test-cases.md` (TK-003) | Tài liệu K8 mô tả *"Điều chỉnh: giảm 4"*, nhưng giao diện thực tế yêu cầu nhập **tồn thực tế sau kiểm kê** (nhập 6), hệ thống tự tính chênh lệch −4. | Cập nhật lại mô tả bước thực hiện trong tài liệu K8 cho khớp giao diện. |

---

## 6. Kết luận nghiệm thu (Cross-Test Sign-off)

1. **Chất lượng mã nguồn & Nghiệp vụ:**
   - Module Sản phẩm & Tồn kho của bạn **Nguyễn Đình Trung Kiên** tuân thủ mô hình phân tầng: Giao diện XAML $\rightarrow$ Service $\rightarrow$ Repository $\rightarrow$ PostgreSQL (Npgsql), mọi truy vấn đều tham số hóa.
   - Validation được đặt **hai lớp** (giao diện/Validator và Repository/CSDL), thông báo lỗi rõ ràng bằng tiếng Việt.
   - Cơ chế Ngưng bán thay cho xóa cứng và chặn xóa biến thể đã giao dịch bảo vệ trọn vẹn lịch sử đơn hàng.
2. **Toàn vẹn dữ liệu kho:**
   - Mọi thay đổi tồn (nhập, kiểm kê, bán, hủy đơn) đều đi kèm một dòng `stock_movements` trong cùng transaction; luồng bán/hủy đơn dùng chung transaction với module Đơn hàng nên không phát sinh lệch tồn.
   - Ràng buộc `CHECK`/`UNIQUE`/FK trong `schema.sql` là lớp bảo vệ cuối khi có thao tác ngoài ứng dụng.
3. **Xác nhận kiểm thử chéo:**
   - Người kiểm thử (**Nguyễn Thanh Hạ Uyên**) **XÁC NHẬN NGHIỆM THU** module Sản phẩm & Tồn kho với **36/36 kịch bản PASS**.
   - 4 ghi nhận ở Mục 5 được chuyển cho Kiên xem xét, không ảnh hưởng kết quả nghiệm thu giữa kỳ.
