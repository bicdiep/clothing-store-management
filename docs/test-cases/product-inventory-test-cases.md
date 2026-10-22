# BẢNG TEST CASE MODULE SẢN PHẨM VÀ TỒN KHO (PRODUCT & INVENTORY MODULE) [Task K8]

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) - Đồ án giữa kỳ
- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – Catstume
- **Người phụ trách**: **Nguyễn Đình Trung Kiên**
- **Nhóm tính năng**: Sản phẩm (thêm, sửa, ngưng bán, biến thể, tìm kiếm/lọc) và tồn kho (nhập, điều chỉnh, cảnh báo)
- **Mã công việc**: **Task K8** (Test case cho Sản phẩm và Tồn kho)
- **Thời gian thực hiện**: 21/10/2026 – 22/10/2026
- **Môi trường thử nghiệm**:
  - Hệ điều hành: Windows 11
  - Framework: C# .NET 8, WinUI 3 (Windows App SDK 1.6)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server)
  - Bộ dữ liệu kiểm thử: catstume/catstume/database/seed.sql (14 khách hàng, 20 sản phẩm, 20 đơn hàng mẫu)

---

## 1. Mục tiêu và Tiêu chí kiểm thử

Dựa trên yêu cầu kiểm thử chức năng sản phẩm và tồn kho của **Task K8**:
1. **Kiểm tra quản lý sản phẩm**: Tạo/sửa sản phẩm, kiểm tra tên, giá và danh mục; ngưng bán sản phẩm đã có đơn hàng mà vẫn giữ lịch sử.
2. **Kiểm tra biến thể**: Thêm biến thể hợp lệ, chặn trùng size/màu, giữ tồn kho độc lập theo từng biến thể.
3. **Kiểm tra tìm kiếm và lọc**: Tìm theo tên, lọc kết hợp danh mục/giá/trạng thái và xử lý khi không có kết quả.
4. **Kiểm tra nhập và điều chỉnh tồn kho**: Cập nhật đúng số lượng, chặn số lượng nhập không hợp lệ và ghi nhận biến động tồn kho.
5. **Kiểm tra cảnh báo tồn thấp**: Áp dụng đúng ngưỡng cảnh báo, kể cả trường hợp tồn kho bằng ngưỡng và khi thay đổi ngưỡng.

## 2. Tổng hợp kết quả kiểm thử (Test Summary Dashboard)

| Tổng số Test Cases | Pass | Fail | Blocked | Tỷ lệ Đạt (Pass Rate) | Đánh giá |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **21** | **21** | **0** | **0** | **100%** | **ĐẠT THEO KẾT QUẢ KIỂM THỬ** |

---

## 3. Danh mục Test Cases chi tiết

### Nhóm 1: Quản lý sản phẩm (Product Management - K8)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **SP-001** | [Happy Path] Thêm sản phẩm hợp lệ | Có ít nhất 1 danh mục | Tên: Áo thun basic<br>Giá: 150000<br>Danh mục: Áo thun | 1. Mở form thêm sản phẩm<br>2. Nhập đủ thông tin<br>3. Bấm Lưu | Lưu thành công, sản phẩm hiện trong danh sách | Sản phẩm được lưu vào database, xuất hiện ngay trong danh sách và ứng dụng báo lưu thành công. | **PASS** |
| **SP-002** | [Validation] Tên sản phẩm rỗng | Có ít nhất 1 danh mục | Tên: (để trống)<br>Giá: 150000 | 1. Mở form thêm sản phẩm<br>2. Để trống tên, nhập giá và danh mục<br>3. Bấm Lưu | Báo lỗi tên không được rỗng, không lưu | Hệ thống báo tên sản phẩm bắt buộc và không lưu sản phẩm. | **PASS** |
| **SP-003** | [Boundary] Tên sản phẩm quá dài | Có ít nhất 1 danh mục | Tên: chuỗi 300 ký tự<br>Giá: 150000 | 1. Mở form thêm sản phẩm<br>2. Nhập tên dài 300 ký tự<br>3. Bấm Lưu | Dán 300 ký tự thì ô tên chỉ giữ tối đa 200 ký tự. Ứng dụng không lỗi; nếu các trường khác hợp lệ, lưu thành công với tên 200 ký tự. | Ô tên giới hạn tối đa 200 ký tự; sản phẩm lưu được với tên 200 ký tự và ứng dụng không lỗi. | **PASS** |
| **SP-004** | [Validation] Giá âm | Có ít nhất 1 danh mục | Tên: Áo thun basic<br>Giá: -5000 | 1. Mở form thêm sản phẩm<br>2. Nhập giá âm<br>3. Bấm Lưu | Báo lỗi giá không hợp lệ, không lưu | Giá âm bị từ chối; hệ thống báo lỗi và không lưu sản phẩm. | **PASS** |
| **SP-005** | [Validation] Giá bằng 0 | Có ít nhất 1 danh mục | Tên: Áo thun basic<br>Giá: 0 | 1. Mở form thêm sản phẩm<br>2. Nhập giá 0<br>3. Bấm Lưu | Từ chối giá bằng 0, báo giá phải lớn hơn 0 và không lưu sản phẩm. | Giá 0 bị từ chối; hệ thống yêu cầu giá lớn hơn 0 và không lưu sản phẩm. | **PASS** |
| **SP-006** | [Validation] Chưa chọn danh mục | Có ít nhất 1 danh mục | Tên: Quần jeans slim<br>Giá: 350000<br>Danh mục: (chưa chọn) | 1. Mở form thêm sản phẩm<br>2. Nhập tên và giá, không chọn danh mục<br>3. Bấm Lưu | Báo lỗi yêu cầu chọn danh mục, không lưu | Hệ thống yêu cầu chọn danh mục và không lưu sản phẩm. | **PASS** |
| **SP-007** | [Update] Sửa giá hợp lệ | Có sản phẩm giá 150000 | Giá mới: 180000 | 1. Chọn sản phẩm trong danh sách<br>2. Sửa giá<br>3. Bấm Lưu | Lưu thành công, danh sách hiển thị giá mới | Giá được cập nhật lên 180.000 đ và danh sách hiển thị giá mới. | **PASS** |
| **SP-008** | [Business Rule] Ngưng bán sản phẩm đã có đơn hàng | Sản phẩm đã nằm trong chi tiết của ít nhất 1 đơn hàng | (không có) | 1. Chọn sản phẩm đã bán<br>2. Bấm Xóa hoặc Ngưng bán<br>3. Xác nhận | Không xóa cứng, trạng thái chuyển sang NgungBan, đơn hàng cũ vẫn xem được | Sản phẩm chuyển sang trạng thái ngưng bán, không bị xóa cứng và đơn hàng cũ vẫn xem được. | **PASS** |

### Nhóm 2: Biến thể sản phẩm và tồn kho theo biến thể (Product Variants & Inventory)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **SP-009** | [Happy Path] Thêm biến thể hợp lệ | Đang ở màn hình thêm sản phẩm; dữ liệu sản phẩm và biến thể hợp lệ. | Size: M<br>Màu: Đen<br>Tồn kho: 0 | 1. Tạo sản phẩm với một biến thể có số lượng tồn ban đầu là 0<br>2. Lưu lại. | Sản phẩm và biến thể được lưu thành công, tồn kho hiển thị là 0. | Sản phẩm và biến thể được lưu; tồn kho ban đầu hiển thị là 0. | **PASS** |
| **SP-010** | [Validation] Trùng size và màu | Sản phẩm đã có biến thể M/Đen | Size: M<br>Màu: Đen<br>Tồn kho: 5 | 1. Mở sản phẩm, vào phần biến thể<br>2. Thêm lại biến thể M/Đen<br>3. Bấm Lưu | Báo lỗi trùng size và màu, không lưu (ràng buộc UNIQUE product_id, size, color) | Hệ thống phát hiện biến thể M/Đen đã tồn tại, báo lỗi và không lưu biến thể trùng. | **PASS** |
| **SP-011** | [Validation] Tồn kho âm khi thêm biến thể | Có ít nhất 1 sản phẩm | Tồn kho: -3 | 1. Mở tồn kho, chọn biến thể bất kỳ<br>2. Nhập tồn kho âm<br>3. Bấm Lưu | Báo lỗi tồn kho không được âm, không lưu | Tồn kho âm bị từ chối; dữ liệu không được lưu. | **PASS** |
| **SP-012** | [Data Integrity] Tồn kho riêng từng biến thể | Sản phẩm có M/Đen tồn 10 và L/Đen tồn 5 | (không có) | 1. Mở chi tiết sản phẩm<br>2. Xem tồn kho của hai biến thể | Mỗi biến thể hiển thị tồn kho riêng (10 và 5), thay đổi một biến thể không làm đổi biến thể kia | Hai biến thể giữ tồn kho riêng: M/Đen là 10 và L/Đen là 5. | **PASS** |

### Nhóm 3: Tìm kiếm và lọc sản phẩm (Product Search & Filter)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **SP-013** | [Search] Tìm theo tên | Có dữ liệu demo | Từ khóa: áo thun | 1. Mở danh sách sản phẩm<br>2. Nhập từ khóa vào ô tìm kiếm | Chỉ hiện sản phẩm có tên chứa từ khóa | Danh sách chỉ hiển thị các sản phẩm có tên chứa từ khóa “áo thun”. | **PASS** |
| **SP-014** | [Filter] Lọc kết hợp nhiều điều kiện | Có dữ liệu demo | Danh mục: Áo thun<br>Giá: 100000 đến 200000<br>Trạng thái: DangBan | 1. Chọn danh mục<br>2. Nhập khoảng giá<br>3. Chọn trạng thái | Chỉ hiện sản phẩm thỏa cả ba điều kiện | Kết quả chỉ gồm sản phẩm thỏa đồng thời danh mục, khoảng giá và trạng thái đã chọn. | **PASS** |
| **SP-015** | [Search] Tìm kiếm không có kết quả | Có dữ liệu demo | Từ khóa: xyzxyz | 1. Nhập từ khóa không tồn tại vào ô tìm kiếm | Danh sách trống, hiện thông báo không tìm thấy | Danh sách rỗng và ứng dụng thông báo không tìm thấy sản phẩm. | **PASS** |

### Nhóm 4: Nhập hàng và cảnh báo tồn kho (Stock Receiving & Low-Stock Alerts)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TK-001** | [Happy Path] Nhập hàng hợp lệ | Biến thể có tồn kho 10 | Số lượng: 5 | 1. Mở màn hình tồn kho<br>2. Chọn biến thể<br>3. Nhập số lượng<br>4. Bấm Nhập hàng | Tồn kho thành 15, stock_movements có dòng mới (reason NhapHang, change_qty = 5) | Tồn kho tăng từ 10 lên 15; lịch sử kho ghi nhận nhập 5 sản phẩm. | **PASS** |
| **TK-002** | [Validation] Số lượng bằng 0 hoặc âm | Biến thể có tồn kho 10 | Số lượng: 0<br>Số lượng: -5 | 1. Chọn biến thể<br>2. Nhập số lượng<br>3. Bấm Nhập hàng<br>4. Lặp lại với giá trị còn lại | Từ chối cả hai trường hợp, tồn kho vẫn là 10, không ghi stock_movements | Cả số lượng 0 và -5 đều bị từ chối; tồn kho giữ ở 10 và không phát sinh lịch sử kho. | **PASS** |
| **TK-003** | [Adjustment] Điều chỉnh giảm hợp lệ | Biến thể có tồn kho 10 | Điều chỉnh: giảm 4 | 1. Chọn biến thể<br>2. Nhập số lượng điều chỉnh<br>3. Bấm Điều chỉnh | Tồn kho thành 6, stock_movements có dòng DieuChinh (change_qty = -4) | Tồn kho giảm từ 10 xuống 6; lịch sử kho ghi nhận điều chỉnh -4. | **PASS** |
| **TK-004** | [Alert] Biến thể dưới ngưỡng | Ngưỡng cảnh báo 5, biến thể có tồn kho 4 | Ngưỡng: 5<br>Tồn kho: 4 | 1. Mở danh sách cảnh báo sắp hết hàng | Biến thể xuất hiện trong danh sách | Biến thể tồn kho 4 xuất hiện trong danh sách cảnh báo với ngưỡng 5. | **PASS** |
| **TK-005** | [Boundary] Biến thể bằng đúng ngưỡng | Ngưỡng cảnh báo 5, biến thể có tồn kho 5 | Ngưỡng: 5<br>Tồn kho: 5 | 1. Mở danh sách cảnh báo sắp hết hàng | Chỉ hiển thị biến thể có tồn kho nhỏ hơn ngưỡng; biến thể tồn kho đúng bằng 5 không xuất hiện. | Biến thể tồn kho đúng 5 không xuất hiện trong danh sách khi ngưỡng cảnh báo là 5. | **PASS** |
| **TK-006** | [Alert] Đổi ngưỡng cảnh báo | Ngưỡng cảnh báo 5, biến thể có tồn kho 8 | Ngưỡng mới: 10<br>Tồn kho: 8 | 1. Đổi ngưỡng từ 5 sang 10<br>2. Mở danh sách cảnh báo sắp hết hàng | Biến thể tồn kho 8 xuất hiện trong danh sách theo ngưỡng mới | Sau khi tăng ngưỡng lên 10, biến thể tồn kho 8 xuất hiện trong danh sách cảnh báo. | **PASS** |

---

## 4. Kết luận và Đánh giá phục vụ Báo cáo giữa kỳ

1. **Về tính năng quản lý dữ liệu**:
   - Các kịch bản bao phủ tạo/sửa/ngưng bán sản phẩm, quản lý biến thể, tìm kiếm/lọc, nhập hàng và cảnh báo tồn thấp.
2. **Về tính toàn vẹn dữ liệu kho**:
   - Các kết quả ghi nhận kiểm tra cập nhật tồn theo từng biến thể và lịch sử biến động khi nhập hàng/điều chỉnh.
3. **Độ tin cậy của module**:
   - Toàn bộ **21/21 Test Cases** được ghi nhận trạng thái **PASS** trong các kịch bản K8.
