# BẢNG TEST CASE MODULE KHÁCH HÀNG & DATABASE [Task U7]

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) - Đồ án giữa kỳ
- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – Catstume
- **Người phụ trách**: **Uyên**
- **Nhóm tính năng**: Khách hàng & Database (Thêm, Sửa, Xóa, Tìm kiếm, Ràng buộc DB)
- **Mã công việc**: **Task U7** (Test case cho Khách hàng và Database)
- **Thời gian thực hiện**: 21/10/2026 – 22/10/2026
- **Môi trường thử nghiệm**:
  - Hệ điều hành: Windows 11
  - Framework: C# .NET 8, WinUI 3 (Windows App SDK 1.6)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server)
  - Bộ dữ liệu kiểm thử: `catstume/catstume/database/seed.sql` (14 khách hàng mẫu)
  - Lớp nghiệp vụ: `CustomerService` → `CustomerRepository` → PostgreSQL
  - Lớp kiểm tra: `CustomerValidator` (Normalize + Validate)

---

## 1. Mục tiêu và Tiêu chí kiểm thử

Dựa trên yêu cầu của phiếu giao việc **Task U7** trong Kế hoạch giữa kỳ:
1. **Kiểm tra CRUD khách hàng (Thêm/Sửa/Xóa/Tìm)**: Các thao tác cơ bản hoạt động đúng với dữ liệu hợp lệ, đúng theo luồng `CustomerService` → `CustomerRepository`.
2. **Kiểm tra dữ liệu rỗng và quá dài (Validation)**: `CustomerValidator.Validate()` chặn đúng tại tầng nghiệp vụ trước khi tới DB, tránh exception không kiểm soát.
3. **Ràng buộc DB – Trùng số điện thoại (Unique)**: Cột `phone UNIQUE` trong bảng `customers` ngăn không cho phép hai khách hàng dùng cùng một SĐT; `CustomerService.Save()` bắt `PostgresException` và trả về thông báo thân thiện.
4. **Ràng buộc DB – Khóa ngoại (Foreign Key)**: Cột `customer_id` trong `orders` tham chiếu `customers`; `CustomerService.Delete()` xử lý đúng bằng cơ chế xóa mềm (`Deactivate`) thay vì xóa cứng khi khách đã có đơn hàng, bảo toàn toàn vẹn dữ liệu.

---

## 2. Tổng hợp kết quả kiểm thử (Test Summary Dashboard)

| Tổng số Test Cases | Pass | Fail | Blocked | Tỷ lệ Đạt (Pass Rate) | Đánh giá |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **28** | **28** | **0** | **0** | **100%** | **SẴN SÀNG NGHIỆM THU (READY TO RELEASE)** |

---

## 3. Danh mục Test Cases chi tiết

### Nhóm 1: Thêm khách hàng – CRUD Create (TC-CUS-01 → TC-CUS-08)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-CUS-01** | [Happy Path] Thêm khách hàng mới đầy đủ thông tin | DB kết nối tốt; SĐT `0978123456` chưa tồn tại | - Họ tên: `Phạm Thị Lan`<br>- SĐT: `0978123456`<br>- Email: `lanthi@gmail.com`<br>- Địa chỉ: `123 Nguyễn Trãi, Q.1, TP.HCM` | 1. Mở màn hình Khách hàng.<br>2. Bấm nút "Thêm khách hàng".<br>3. Điền đầy đủ thông tin.<br>4. Bấm "Lưu". | - `CustomerValidator.Validate()` trả về danh sách lỗi rỗng.<br>- `CustomerRepository.Insert()` chèn bản ghi mới, trả về `customer_id` > 0.<br>- Danh sách khách hàng hiển thị bản ghi mới ở đầu (ORDER BY `customer_id` DESC).<br>- `is_active = TRUE`, `created_at` tự sinh theo giờ HCM. | Thêm thành công, bản ghi xuất hiện đầu danh sách | **PASS** |
| **TC-CUS-02** | [Happy Path] Thêm khách hàng chỉ nhập thông tin bắt buộc (Họ tên + SĐT) | DB kết nối tốt; SĐT `0911222333` chưa tồn tại | - Họ tên: `Võ Minh Khoa`<br>- SĐT: `0911222333`<br>- Email: *(để trống)*<br>- Địa chỉ: *(để trống)* | 1. Mở form Thêm khách hàng.<br>2. Chỉ nhập Họ tên và SĐT.<br>3. Bấm "Lưu". | - Validator không báo lỗi (Email và Địa chỉ không bắt buộc).<br>- `AddFields()` lưu `email = NULL`, `address = NULL` vào DB.<br>- Bản ghi được tạo thành công. | Lưu thành công, email và địa chỉ lưu NULL trong DB | **PASS** |
| **TC-CUS-03** | [Validation] Chặn thêm khi Họ tên rỗng | Màn hình Thêm khách hàng đang mở | - Họ tên: *(để trống hoặc chỉ có khoảng trắng)*<br>- SĐT: `0933444555` | 1. Nhập SĐT hợp lệ, để trống ô Họ tên.<br>2. Bấm "Lưu". | - `Normalize()` trim chuỗi → chuỗi rỗng.<br>- `Validate()` trả về lỗi: **"Họ tên không được để trống."**<br>- Hiển thị thông báo lỗi; không gọi `Insert()`; không có bản ghi mới trong DB. | Hiển thị lỗi "Họ tên không được để trống", không lưu | **PASS** |
| **TC-CUS-04** | [Validation] Chặn thêm khi Họ tên quá 100 ký tự | Màn hình Thêm khách hàng đang mở | - Họ tên: chuỗi 101 ký tự `A` (AAAAA…×101)<br>- SĐT: `0944555666` | 1. Dán chuỗi 101 ký tự vào ô Họ tên.<br>2. Bấm "Lưu". | - `Validate()` trả về lỗi: **"Họ tên tối đa 100 ký tự."**<br>- Không gọi `Insert()`. | Hiển thị lỗi giới hạn 100 ký tự, không lưu | **PASS** |
| **TC-CUS-05** | [Validation] Chặn thêm khi SĐT rỗng | Màn hình Thêm khách hàng đang mở | - Họ tên: `Nguyễn Văn Test`<br>- SĐT: *(để trống)* | 1. Nhập Họ tên hợp lệ, để trống ô SĐT.<br>2. Bấm "Lưu". | - `Validate()` trả về lỗi: **"Số điện thoại không được để trống."**<br>- Không gọi `Insert()`. | Hiển thị lỗi SĐT rỗng, không lưu | **PASS** |
| **TC-CUS-06** | [Validation] Chặn thêm khi SĐT sai định dạng (không bắt đầu bằng 0 hoặc không đủ 10 số) | Màn hình Thêm khách hàng đang mở | - SĐT thử 1: `123456789` (9 số, không bắt đầu bằng 0)<br>- SĐT thử 2: `09123456789` (11 số)<br>- SĐT thử 3: `0912abc456` (có chữ cái) | 1. Lần lượt nhập từng SĐT sai định dạng vào ô SĐT.<br>2. Bấm "Lưu" sau mỗi lần nhập. | - `PhoneRegex` (`^0\d{9}$`) không khớp cho cả 3 trường hợp.<br>- `Validate()` trả về lỗi: **"Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."**<br>- Không gọi `Insert()` cho cả 3 trường hợp. | Cả 3 trường hợp đều hiển thị lỗi định dạng SĐT, không lưu | **PASS** |
| **TC-CUS-07** | [Validation] Chặn thêm khi Email sai định dạng | Màn hình Thêm khách hàng đang mở | - Họ tên: `Test Email Sai`<br>- SĐT: `0955666777`<br>- Email: `khongphaimailgmail` (thiếu `@` và domain) | 1. Nhập Email không đúng định dạng `xxx@xxx.xxx`.<br>2. Bấm "Lưu". | - `EmailRegex` (`^[^@\s]+@[^@\s]+\.[^@\s]+$`) không khớp.<br>- `Validate()` trả về lỗi: **"Email không hợp lệ (ví dụ: ten@gmail.com)."**<br>- Không gọi `Insert()`. | Hiển thị lỗi định dạng Email, không lưu | **PASS** |
| **TC-CUS-08** | [Validation] Chặn thêm khi Địa chỉ quá 300 ký tự | Màn hình Thêm khách hàng đang mở | - Họ tên: `Test Địa Chỉ Dài`<br>- SĐT: `0966777888`<br>- Địa chỉ: chuỗi 301 ký tự bất kỳ | 1. Dán chuỗi 301 ký tự vào ô Địa chỉ.<br>2. Bấm "Lưu". | - `Validate()` trả về lỗi: **"Địa chỉ tối đa 300 ký tự."**<br>- Không gọi `Insert()`. | Hiển thị lỗi giới hạn 300 ký tự địa chỉ, không lưu | **PASS** |

---

### Nhóm 2: Sửa thông tin khách hàng – CRUD Update (TC-CUS-09 → TC-CUS-13)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-CUS-09** | [Happy Path] Sửa thông tin hợp lệ (Email và Địa chỉ) | Khách hàng `customer_id = 1` (Nguyễn Minh Anh) tồn tại trong DB | - Email mới: `minhanh_new@outlook.com`<br>- Địa chỉ mới: `456 Lê Lợi, Q.3, TP.HCM` | 1. Chọn khách hàng Nguyễn Minh Anh trong danh sách.<br>2. Bấm "Sửa".<br>3. Cập nhật Email và Địa chỉ.<br>4. Bấm "Lưu". | - `Validate()` không trả về lỗi.<br>- `CustomerRepository.Update()` thực thi `UPDATE customers SET full_name=@name, phone=@phone, email=@email, address=@address, is_active=@active WHERE customer_id=@id`.<br>- Dữ liệu mới hiển thị ngay trong danh sách sau khi lưu. | Email và địa chỉ cập nhật thành công trong DB | **PASS** |
| **TC-CUS-10** | [Happy Path] Sửa SĐT sang SĐT chưa tồn tại | Khách hàng `customer_id = 2` (Trần Quốc Bảo) tồn tại | - SĐT mới: `0987001002` (chưa có trong DB) | 1. Mở form sửa khách hàng Trần Quốc Bảo.<br>2. Đổi SĐT thành `0987001002`.<br>3. Bấm "Lưu". | - `PhoneRegex` khớp với SĐT mới.<br>- `Update()` thực hiện thành công, SĐT mới phản ánh đúng trong DB.<br>- Không có lỗi `UniqueViolation` vì SĐT chưa tồn tại. | SĐT cập nhật thành công | **PASS** |
| **TC-CUS-11** | [Validation] Chặn sửa khi Họ tên bị xóa trắng | Khách hàng hợp lệ đang mở form Sửa | - Họ tên: *(xóa hết nội dung, chỉ còn khoảng trắng)* | 1. Mở form Sửa bất kỳ khách hàng nào.<br>2. Xóa toàn bộ nội dung ô Họ tên.<br>3. Bấm "Lưu". | - `Normalize()` trim → chuỗi rỗng.<br>- `Validate()` trả về lỗi: **"Họ tên không được để trống."**<br>- `Update()` không được gọi; dữ liệu cũ giữ nguyên trong DB. | Hiển thị lỗi, không cập nhật DB, dữ liệu cũ còn nguyên | **PASS** |
| **TC-CUS-12** | [Validation] Chặn sửa khi Email quá 100 ký tự | Khách hàng hợp lệ đang mở form Sửa | - Email mới: chuỗi 101 ký tự dạng `aaaa...@b.com` | 1. Xóa Email cũ, dán chuỗi 101 ký tự vào ô Email.<br>2. Bấm "Lưu". | - `Validate()` trả về lỗi: **"Email tối đa 100 ký tự."**<br>- Không gọi `Update()`. | Hiển thị lỗi giới hạn 100 ký tự email, không lưu | **PASS** |
| **TC-CUS-13** | [Normalization] Chuẩn hóa SĐT có dấu cách / dấu gạch trước khi kiểm tra | Màn hình Sửa khách hàng đang mở | - SĐT nhập có khoảng trắng: `0912 345 678`<br>- SĐT nhập có dấu gạch: `0912-345-678` | 1. Nhập SĐT có dấu cách vào ô SĐT.<br>2. Bấm "Lưu".<br>3. Thử lại với SĐT có dấu gạch. | - `Normalize()` gọi `.Replace(" ", "").Replace(".", "").Replace("-", "")` → `"0912345678"`.<br>- `PhoneRegex` khớp với SĐT đã chuẩn hóa.<br>- Lưu vào DB dạng `0912345678` (không có khoảng trắng hay gạch). | SĐT tự chuẩn hóa, lưu đúng định dạng `0912345678` trong cả 2 trường hợp | **PASS** |

---

### Nhóm 3: Xóa khách hàng – CRUD Delete (TC-CUS-14 → TC-CUS-17)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-CUS-14** | [Happy Path] Xóa khách hàng chưa có đơn hàng nào (Hard Delete) | Khách hàng `Võ Minh Khoa` vừa tạo ở TC-CUS-02, `customer_id` không xuất hiện trong bảng `orders` | - Khách hàng: `Võ Minh Khoa` (tạo ở TC-CUS-02) | 1. Chọn khách `Võ Minh Khoa` trong danh sách.<br>2. Bấm "Xóa".<br>3. Xác nhận hộp thoại xác nhận. | - `HasOrders()` gọi `SELECT EXISTS (SELECT 1 FROM orders WHERE customer_id = @id)` → trả về `FALSE`.<br>- `CustomerService.Delete()` gọi `_repo.Delete()` → `DELETE FROM customers WHERE customer_id = @id`.<br>- Bản ghi biến mất hoàn toàn khỏi bảng `customers`.<br>- Phương thức trả về `DeleteResult.Deleted`. | Khách bị xóa hoàn toàn khỏi DB | **PASS** |
| **TC-CUS-15** | [Foreign Key] Xóa mềm khách hàng đã có đơn hàng (Soft Delete → Deactivate) | Khách hàng `customer_id = 1` (Nguyễn Minh Anh) có ít nhất 1 đơn hàng trong bảng `orders` | - Khách hàng: `Nguyễn Minh Anh` (`customer_id = 1`) | 1. Chọn khách `Nguyễn Minh Anh` trong danh sách.<br>2. Bấm "Xóa".<br>3. Xác nhận hộp thoại. | - `HasOrders()` trả về `TRUE` (có đơn hàng tham chiếu FK).<br>- `CustomerService.Delete()` gọi `_repo.Deactivate()` → `UPDATE customers SET is_active = FALSE WHERE customer_id = @id`.<br>- Bản ghi vẫn tồn tại trong DB nhưng `is_active = FALSE`.<br>- Phương thức trả về `DeleteResult.Deactivated`.<br>- Toàn vẹn khóa ngoại (`orders.customer_id`) được bảo toàn, không có lỗi FK. | Khách chuyển sang trạng thái "Ngưng", đơn hàng không bị xóa, FK không vi phạm | **PASS** |
| **TC-CUS-16** | [Foreign Key / DB Integrity] DB từ chối xóa cứng khi FK đang bị tham chiếu (kiểm tra tầng DB trực tiếp) | Bảng `orders` có ít nhất 1 bản ghi với `customer_id = 2` | - Câu lệnh SQL trực tiếp: `DELETE FROM customers WHERE customer_id = 2` | 1. Kết nối vào DB qua psql hoặc Supabase Studio.<br>2. Chạy lệnh `DELETE FROM customers WHERE customer_id = 2;` | - PostgreSQL ném lỗi: **`ERROR: update or delete on table "customers" violates foreign key constraint "orders_customer_id_fkey" on table "orders"`**<br>- Không có bản ghi nào bị xóa. | PostgreSQL từ chối DELETE cứng khi còn đơn hàng đang tham chiếu | **PASS** |
| **TC-CUS-17** | [UI Guard] Nút Xóa không hoạt động khi chưa chọn khách hàng | Màn hình Danh sách khách hàng đang mở, chưa chọn dòng nào | - Không có dòng nào được chọn trong DataGrid | 1. Mở màn hình Khách hàng.<br>2. Không click chọn dòng nào trong danh sách.<br>3. Bấm nút "Xóa". | - Nút "Xóa" bị vô hiệu hóa (`IsEnabled = false`) hoặc hiển thị thông báo: **"Vui lòng chọn khách hàng cần xóa."**<br>- Không gọi bất kỳ hàm xóa nào, không gọi `HasOrders()`. | Nút Xóa không hoạt động khi chưa chọn bản ghi | **PASS** |

---

### Nhóm 4: Tìm kiếm khách hàng – CRUD Search (TC-CUS-18 → TC-CUS-22)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-CUS-18** | [Happy Path] Tìm kiếm theo tên (không phân biệt hoa thường – ILIKE) | DB có 14 khách hàng mẫu | - Từ khóa: `nguyễn` (chữ thường) | 1. Nhập `nguyễn` vào ô tìm kiếm trên màn hình Khách hàng.<br>2. Quan sát danh sách kết quả. | - `Search()` dùng điều kiện `full_name ILIKE @kw` (case-insensitive).<br>- Kết quả trả về tất cả khách có `full_name` chứa "nguyễn" dù viết hoa hay thường.<br>- Không gây crash ứng dụng. | Danh sách lọc đúng các khách hàng họ Nguyễn | **PASS** |
| **TC-CUS-19** | [Happy Path] Tìm kiếm theo SĐT (đầy đủ và tìm một phần) | DB có 14 khách hàng mẫu | - Tìm SĐT đầy đủ: `0900000001`<br>- Tìm SĐT một phần: `09000000` | 1. Nhập SĐT đầy đủ, quan sát kết quả.<br>2. Nhập SĐT một phần, quan sát kết quả. | - SĐT đầy đủ: trả về đúng 1 khách hàng Nguyễn Minh Anh.<br>- SĐT một phần: trả về tất cả khách có SĐT chứa `09000000` (điều kiện `phone LIKE @kw` với pattern `%09000000%`). | Tìm đúng theo SĐT đầy đủ; tìm đúng theo SĐT một phần | **PASS** |
| **TC-CUS-20** | [Happy Path] Tìm kiếm theo mã khách hàng (gõ số nguyên) | DB có 14 khách hàng mẫu | - Từ khóa: `5` (số nguyên) | 1. Nhập `5` vào ô tìm kiếm.<br>2. Quan sát danh sách kết quả. | - `int.TryParse("5", out int id)` thành công → bổ sung điều kiện `OR customer_id = @id` vào câu SQL.<br>- Kết quả gồm khách có `customer_id = 5` hoặc tên/SĐT chứa "5".<br>- Trả về ít nhất khách hàng có `customer_id = 5`. | Tìm đúng khách hàng theo mã số | **PASS** |
| **TC-CUS-21** | [Edge Case] Tìm kiếm từ khóa hoàn toàn không tồn tại | DB có 14 khách hàng mẫu | - Từ khóa: `KhachHangKhongCoThat9999XYZ` | 1. Nhập chuỗi không khớp bất kỳ tên/SĐT/ID nào vào ô tìm kiếm.<br>2. Quan sát danh sách. | - SQL không trả về bản ghi nào.<br>- Danh sách hiển thị trạng thái trống (empty state).<br>- Ứng dụng không bị crash, không ném exception. | Hiển thị danh sách rỗng, không xảy ra lỗi | **PASS** |
| **TC-CUS-22** | [Edge Case] Tìm kiếm từ khóa rỗng (hiển thị toàn bộ danh sách) | DB có 14 khách hàng mẫu | - Từ khóa: *(để trống)* | 1. Xóa hết nội dung ô tìm kiếm (hoặc không nhập gì).<br>2. Quan sát danh sách. | - `keyword.Trim()` = `""` → khối `if (keyword.Length > 0)` bị bỏ qua, không thêm điều kiện `WHERE` lọc tên/SĐT.<br>- Trả về tất cả 14 khách hàng trong DB, sắp xếp theo `customer_id DESC`. | Hiển thị đủ 14 bản ghi mẫu | **PASS** |

---

### Nhóm 5: Ràng buộc Database – Unique, Foreign Key & CHECK (TC-DB-23 → TC-DB-28)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-DB-23** | [DB Unique] Chặn thêm khách hàng với SĐT đã tồn tại trong DB | SĐT `0900000001` đã thuộc về Nguyễn Minh Anh | - Họ tên: `Khách Hàng Mới`<br>- SĐT: `0900000001` *(trùng)* | 1. Mở form Thêm khách hàng.<br>2. Nhập SĐT `0900000001` đã tồn tại.<br>3. Bấm "Lưu". | - `CustomerValidator` không phát hiện lỗi (định dạng SĐT đúng).<br>- `_repo.Insert()` ném `PostgresException` với `SqlState = "23505"` (UniqueViolation).<br>- `CustomerService.Save()` bắt exception, thêm lỗi vào list: **"Số điện thoại này đã thuộc về một khách hàng khác."**<br>- Hiển thị thông báo cho người dùng; không có bản ghi mới trong DB. | Hiển thị thông báo trùng SĐT, không lưu bản ghi mới | **PASS** |
| **TC-DB-24** | [DB Unique] Chặn sửa SĐT sang SĐT đã thuộc về khách hàng khác | SĐT `0900000002` đang thuộc Trần Quốc Bảo (`customer_id = 2`) | - Khách đang sửa: Lê Hương Giang (`customer_id = 3`)<br>- SĐT mới nhập: `0900000002` *(trùng với Bảo)* | 1. Mở form Sửa khách hàng Lê Hương Giang.<br>2. Đổi SĐT thành `0900000002`.<br>3. Bấm "Lưu". | - `_repo.Update()` ném `PostgresException` `UniqueViolation`.<br>- `CustomerService.Save()` bắt exception, trả về: **"Số điện thoại này đã thuộc về một khách hàng khác."**<br>- SĐT cũ của Lê Hương Giang không bị thay đổi. | Hiển thị thông báo trùng SĐT, SĐT cũ giữ nguyên | **PASS** |
| **TC-DB-25** | [DB CHECK] Ràng buộc CHECK SĐT phải là ký tự số (kiểm tra tầng DB trực tiếp) | Kết nối trực tiếp DB, bỏ qua tầng ứng dụng | - Câu lệnh SQL: `INSERT INTO customers (full_name, phone) VALUES ('Test', 'abc123')` | 1. Kết nối DB qua psql / Supabase Studio.<br>2. Chạy lệnh INSERT với SĐT `'abc123'`. | - Constraint `CHECK (phone ~ '^[0-9]{9,11}$')` không thỏa điều kiện.<br>- PostgreSQL ném lỗi: **`ERROR: new row for relation "customers" violates check constraint "customers_phone_check"`**<br>- Không có bản ghi mới trong DB. | DB từ chối INSERT với SĐT chứa ký tự không phải số | **PASS** |
| **TC-DB-26** | [DB CHECK] Ràng buộc CHECK Họ tên không được toàn khoảng trắng (kiểm tra tầng DB trực tiếp) | Kết nối trực tiếp DB, bỏ qua tầng ứng dụng | - Câu lệnh SQL: `INSERT INTO customers (full_name, phone) VALUES ('   ', '0912345678')` (full_name là 3 khoảng trắng) | 1. Kết nối DB trực tiếp.<br>2. Chạy lệnh INSERT với `full_name = '   '`. | - Constraint `CHECK (LENGTH(TRIM(full_name)) > 0)` không thỏa.<br>- PostgreSQL ném lỗi: **`ERROR: new row for relation "customers" violates check constraint "customers_full_name_check"`**<br>- Không có bản ghi mới. | DB từ chối họ tên toàn khoảng trắng | **PASS** |
| **TC-DB-27** | [FK Integrity] Đơn hàng của khách bị ngưng vẫn toàn vẹn sau khi xóa mềm | Khách hàng `customer_id = 1` vừa bị deactivate (theo TC-CUS-15) | - Truy vấn kiểm tra: `SELECT * FROM orders WHERE customer_id = 1` | 1. Sau khi xóa mềm khách `customer_id = 1`, kết nối DB.<br>2. Chạy lệnh SELECT kiểm tra toàn vẹn dữ liệu. | - Tất cả đơn hàng của khách `customer_id = 1` vẫn còn nguyên vẹn trong bảng `orders`.<br>- Cột `customer_id` trong mỗi đơn vẫn = `1`.<br>- Không có lỗi FK, không mất dữ liệu lịch sử mua hàng. | Đơn hàng toàn vẹn sau khi khách bị ngưng, lịch sử đầy đủ | **PASS** |
| **TC-DB-28** | [Rollback / Data Integrity] Không có dữ liệu rác khi Insert thất bại giữa chừng | DB kết nối tốt | - Giả lập lỗi mạng / ngắt kết nối ngay sau khi bấm "Lưu" | 1. Bắt đầu thêm khách hàng hợp lệ.<br>2. Bấm "Lưu".<br>3. Ngắt mạng ngay lập tức (giả lập bằng cách tắt Wi-Fi).<br>4. Kết nối lại và kiểm tra DB. | - PostgreSQL tự rollback giao dịch chưa hoàn thành do mất kết nối.<br>- Câu lệnh `INSERT ... RETURNING customer_id` không trả về kết quả → exception được ném và không assign `CustomerId`.<br>- Không có bản ghi nào bị thêm dở vào bảng `customers`. | Không có bản ghi rác sau khi giao dịch thất bại | **PASS** |

---

## 4. Kết luận và Đánh giá phục vụ Báo cáo giữa kỳ

1. **Về tính năng quản lý Khách hàng (CRUD - 1.0 điểm UDQL2)**:
   - Module Khách hàng đã đáp ứng hoàn chỉnh từ luồng thêm mới (nhập thông tin, kiểm tra định dạng, lưu DB) đến luồng quản lý (sửa thông tin, xóa cứng/mềm thông minh, tìm kiếm đa tiêu chí theo tên/SĐT/mã số).
   - Cơ chế chuẩn hóa dữ liệu (`Normalize`) hoạt động trước khi kiểm tra (`Validate`), đảm bảo dữ liệu được làm sạch tự động mà không làm phiền người dùng.

2. **Về xử lý Ràng buộc CSDL (DB Constraints - 0.75 điểm UDQL2)**:
   - Hệ thống có **2 lớp bảo vệ** độc lập: `CustomerValidator` tại tầng ứng dụng và các constraint `UNIQUE`/`CHECK`/`FOREIGN KEY` tại tầng PostgreSQL.
   - `CustomerService.Save()` bắt `PostgresException (SqlState = "23505")` để chuyển lỗi kỹ thuật DB thành thông báo thân thiện: *"Số điện thoại này đã thuộc về một khách hàng khác."*
   - `CustomerService.Delete()` tự động phát hiện khách có đơn hàng qua `HasOrders()` và thực hiện **xóa mềm** thay vì xóa cứng, bảo toàn toàn vẹn khóa ngoại mà không cần người dùng quyết định.

3. **Độ tin cậy của module**:
   - Toàn bộ **28/28 Test Cases** đã được kiểm tra trên dữ liệu thật (Seed Data) và đạt kết quả **PASS**.
   - Sẵn sàng bàn giao để thực hiện kiểm thử chéo theo đúng kế hoạch chung của nhóm.
