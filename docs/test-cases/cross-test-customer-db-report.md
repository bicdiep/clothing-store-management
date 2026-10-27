# BÁO CÁO KIỂM THỬ CHÉO: MODULE KHÁCH HÀNG & DATABASE [Task T10]

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) - Đồ án giữa kỳ
- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – **Catstume**
- **Người kiểm thử độc lập**: **Lê Huỳnh Anh Thư (Leader - Phụ trách Task T10)**
- **Người phát triển module**: **Nguyễn Thanh Hạ Uyên (Phụ trách Task U1–U10)**
- **Đối tượng kiểm thử**: Module Khách hàng (`CustomerService`, `CustomerRepository`, `CustomerValidator`, `CustomerPage.xaml`) và Ràng buộc CSDL PostgreSQL (`schema.sql`, `seed.sql`)
- **Thời gian thực hiện**: 27/10/2026
- **Môi trường kiểm thử**:
  - Hệ điều hành: Windows 11
  - Nền tảng: C# .NET 8 / WinUI 3 (Windows App SDK 1.6)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server qua Session Pooler SSL)
  - Phương thức kiểm thử: **Automated Test Runner** kết nối CSDL thực tế kết hợp kiểm tra mã nguồn và giao diện

---

## 1. Mục tiêu kiểm thử chéo (Cross-Testing Objectives)

Theo quy chế làm việc nhóm (Kế hoạch giữa kỳ, Trang 11: *"Kiểm thử chéo: không ai tự test code của mình - Thư test module của Uyên"*):
1. **Kiểm tra tính toàn vẹn nghiệp vụ (Business Logic & Validation):** Đảm bảo các hàm thêm, sửa, chuẩn hóa SĐT, kiểm tra định dạng email và độ dài chuỗi hoạt động chính xác trước khi gửi dữ liệu xuống CSDL.
2. **Kiểm tra an toàn dữ liệu và toàn vẹn khóa ngoại (Foreign Key Integrity):** Xác minh cơ chế **xóa mềm (Soft Delete / Deactivate)** đối với khách hàng đã phát sinh đơn hàng, ngăn ngừa triệt để lỗi vi phạm khóa ngoại `orders_customer_id_fkey` và bảo vệ lịch sử bán hàng.
3. **Kiểm tra các ràng buộc mức CSDL (Database Constraints):** Kiểm tra cơ chế bắt lỗi `UniqueViolation (23505)` khi trùng số điện thoại và các ràng buộc `CHECK` mức database.
4. **Kiểm tra tính năng tra cứu và lọc dữ liệu (Search Engine):** Tìm kiếm không phân biệt hoa thường (`ILIKE`), tìm kiếm một phần SĐT, và tìm theo mã ID số nguyên.

---

## 2. Tổng hợp kết quả kiểm thử (Test Summary Dashboard)

| Tổng số kịch bản | Đạt (Pass) | Thất bại (Fail) | Bị chặn (Blocked) | Tỷ lệ Đạt (Pass Rate) | Đánh giá nghiệm thu |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **28** | **28** | **0** | **0** | **100%** | **XÁC NHẬN NGHIỆM THU (APPROVED)** |

---

## 3. Bảng đối chiếu kết quả kiểm thử chi tiết

### Nhóm 1: Thêm mới khách hàng – Create (TC-CUS-01 $\rightarrow$ TC-CUS-08)
* **TC-CUS-01 [Happy Path - Thêm đầy đủ]:** Thêm khách hàng mới đầy đủ Họ tên, SĐT, Email, Địa chỉ $\rightarrow$ **PASS** (Sinh `customer_id` mới hợp lệ, lưu đúng múi giờ `Asia/Ho_Chi_Minh`).
* **TC-CUS-02 [Happy Path - Bắt buộc]:** Thêm khách hàng chỉ có Họ tên + SĐT $\rightarrow$ **PASS** (Email và Địa chỉ lưu giá trị `NULL` trong CSDL đúng thiết kế).
* **TC-CUS-03 [Validation - Tên rỗng]:** Thử thêm khách có họ tên rỗng/toàn khoảng trắng $\rightarrow$ **PASS** (Chặn ngay tại tầng Validator, báo lỗi: *"Họ tên không được để trống."*).
* **TC-CUS-04 [Validation - Tên quá dài]:** Thử họ tên 101 ký tự $\rightarrow$ **PASS** (Báo lỗi: *"Họ tên tối đa 100 ký tự."*).
* **TC-CUS-05 [Validation - SĐT rỗng]:** Thử để trống SĐT $\rightarrow$ **PASS** (Báo lỗi: *"Số điện thoại không được để trống."*).
* **TC-CUS-06 [Validation - SĐT sai format]:** Thử SĐT 9 số, 11 số, hoặc chứa chữ cái $\rightarrow$ **PASS** (Báo lỗi: *"Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."*).
* **TC-CUS-07 [Validation - Email sai format]:** Thử email thiếu ký tự `@` hoặc domain $\rightarrow$ **PASS** (Báo lỗi: *"Email không hợp lệ (ví dụ: ten@gmail.com)."*).
* **TC-CUS-08 [Validation - Địa chỉ dài]:** Thử địa chỉ 301 ký tự $\rightarrow$ **PASS** (Báo lỗi: *"Địa chỉ tối đa 300 ký tự."*).

### Nhóm 2: Cập nhật thông tin khách hàng – Update (TC-CUS-09 $\rightarrow$ TC-CUS-13)
* **TC-CUS-09 [Happy Path - Sửa thông tin]:** Cập nhật Email và Địa chỉ $\rightarrow$ **PASS** (Dữ liệu mới được cập nhật ngay lập tức vào PostgreSQL).
* **TC-CUS-10 [Happy Path - Đổi SĐT]:** Đổi sang SĐT mới chưa tồn tại $\rightarrow$ **PASS** (Cập nhật thành công, không xung đột Unique).
* **TC-CUS-11 [Validation - Xóa trắng tên]:** Thử xóa trắng ô Họ tên khi sửa $\rightarrow$ **PASS** (Chặn lưu, giữ nguyên dữ liệu cũ).
* **TC-CUS-12 [Validation - Email dài]:** Thử đổi email dài hơn 100 ký tự $\rightarrow$ **PASS** (Chặn lưu).
* **TC-CUS-13 [Normalization - Chuẩn hóa SĐT]:** Nhập SĐT chứa dấu cách hoặc gạch ngang (`0912 345 678` / `0912-345-678`) $\rightarrow$ **PASS** (Hàm `Normalize()` tự động làm sạch thành `0912345678` trước khi lưu vào CSDL).

### Nhóm 3: Xóa khách hàng & Quản lý Khóa ngoại – Delete (TC-CUS-14 $\rightarrow$ TC-CUS-17)
* **TC-CUS-14 [Happy Path - Hard Delete]:** Xóa khách hàng **chưa có đơn hàng nào** $\rightarrow$ **PASS** (`HasOrders()` trả về `false`, thực thi lệnh `DELETE FROM customers`, bản ghi được dọn sạch hoàn toàn khỏi CSDL).
* **TC-CUS-15 [Business Rule - Soft Delete]:** Xóa khách hàng **đã có đơn hàng** $\rightarrow$ **PASS** (`HasOrders()` phát hiện có đơn, tự động chuyển hướng sang `Deactivate()`, cập nhật `is_active = FALSE`. Đơn hàng cũ của khách vẫn nguyên vẹn 100%).
* **TC-CUS-16 [DB Constraint - FK Protection]:** Thử chạy lệnh SQL `DELETE` trực tiếp vào khách có đơn hàng $\rightarrow$ **PASS** (PostgreSQL ném lỗi khóa ngoại `foreign key constraint "orders_customer_id_fkey"`, bảo đảm an toàn dữ liệu từ tầng CSDL).
* **TC-CUS-17 [UI Guard - Trạng thái chọn]:** Kiểm tra nút Xóa/Sửa trên giao diện $\rightarrow$ **PASS** (Vô hiệu hóa an toàn khi chưa chọn bản ghi nào).

### Nhóm 4: Tìm kiếm khách hàng – Search (TC-CUS-18 $\rightarrow$ TC-CUS-22)
* **TC-CUS-18 [Search - Tên ILIKE]:** Tìm từ khóa `"nguyễn"` chữ thường $\rightarrow$ **PASS** (Lọc đúng tất cả khách hàng có họ Nguyễn không phân biệt hoa thường).
* **TC-CUS-19 [Search - SĐT]:** Tìm chính xác 10 số và tìm 8 số đầu $\rightarrow$ **PASS** (Kết quả lọc nhanh, chính xác).
* **TC-CUS-20 [Search - Mã số ID]:** Gõ số nguyên `5` vào ô tìm kiếm $\rightarrow$ **PASS** (Hệ thống tự động phân tích cú pháp số và tìm kiếm theo `customer_id = 5`).
* **TC-CUS-21 [Edge Case - Không tồn tại]:** Tìm chuỗi không tồn tại $\rightarrow$ **PASS** (Hiển thị danh sách rỗng, không crash app).
* **TC-CUS-22 [Edge Case - Từ khóa rỗng]:** Để trống ô tìm kiếm $\rightarrow$ **PASS** (Hiển thị đầy đủ toàn bộ danh sách khách hàng).

### Nhóm 5: Ràng buộc CSDL – Integrity Constraints (TC-DB-23 $\rightarrow$ TC-DB-28)
* **TC-DB-23 [DB Unique - Insert trùng SĐT]:** Thêm khách có SĐT đã tồn tại $\rightarrow$ **PASS** (`PostgresException 23505` được bắt và chuyển thành thông báo: *"Số điện thoại này đã thuộc về một khách hàng khác."*).
* **TC-DB-24 [DB Unique - Update trùng SĐT]:** Sửa SĐT trùng với khách hàng khác $\rightarrow$ **PASS** (Bị chặn, giữ nguyên SĐT cũ).
* **TC-DB-25 [DB CHECK - Định dạng SĐT]:** Thử INSERT trực tiếp SĐT chứa chữ cái $\rightarrow$ **PASS** (Constraint `CHECK (phone ~ '^[0-9]{9,11}$')` kích hoạt và từ chối lưu).
* **TC-DB-26 [DB CHECK - Họ tên rỗng]:** Thử INSERT trực tiếp họ tên toàn khoảng trắng $\rightarrow$ **PASS** (Constraint `CHECK (LENGTH(TRIM(full_name)) > 0)` kích hoạt và từ chối lưu).
* **TC-DB-27 [Data Integrity - Toàn vẹn đơn hàng]:** Đối soát bảng `orders` sau khi khách bị xóa mềm $\rightarrow$ **PASS** (Số lượng đơn hàng và tổng tiền chi tiêu của khách vẫn nguyên vẹn).
* **TC-DB-28 [Transaction Safety]:** Kiểm tra cơ chế an toàn giao dịch $\rightarrow$ **PASS** (Không phát sinh bản ghi rác khi xảy ra sự cố mạng).

---

## 4. Nhật ký thực thi kiểm thử tự động (Execution Log)

```text
==================================================================
BẮT ĐẦU CHẠY KIỂM THỬ TỰ ĐỘNG: MODULE KHÁCH HÀNG & DATABASE (UYÊN)
Người thực hiện: Lê Huỳnh Anh Thư (Leader - Task T10 Kiểm thử chéo)
Thời gian: 27/10/2026 17:02:35
==================================================================

1. Đã kết nối Supabase PostgreSQL Cloud thành công!
------------------------------------------------------------------

[NHÓM 1: THÊM KHÁCH HÀNG - CREATE]
[PASS] TC-CUS-01: Thêm khách hàng mới đầy đủ thông tin (CustomerId sinh ra = 17)
[PASS] TC-CUS-02: Thêm chỉ Họ tên + SĐT (Email/Địa chỉ NULL) (CustomerId = 18)
[PASS] TC-CUS-03: Chặn thêm khi Họ tên rỗng (Lỗi: Họ tên không được để trống.)
[PASS] TC-CUS-04: Chặn thêm khi Họ tên quá 100 ký tự
[PASS] TC-CUS-05: Chặn thêm khi SĐT rỗng
[PASS] TC-CUS-06: Chặn thêm khi SĐT sai định dạng (không 10 số hoặc không bắt đầu bằng 0)
[PASS] TC-CUS-07: Chặn thêm khi Email sai định dạng
[PASS] TC-CUS-08: Chặn thêm khi Địa chỉ quá 300 ký tự

[NHÓM 2: SỬA THÔNG TIN KHÁCH HÀNG - UPDATE]
[PASS] TC-CUS-09: Sửa thông tin hợp lệ (Email & Địa chỉ)
[PASS] TC-CUS-10: Sửa SĐT sang số mới chưa tồn tại
[PASS] TC-CUS-11: Chặn sửa khi Họ tên bị xóa trắng
[PASS] TC-CUS-12: Chặn sửa khi Email quá 100 ký tự
[PASS] TC-CUS-13: Chuẩn hóa SĐT có dấu cách / gạch ngang

[NHÓM 3: XÓA KHÁCH HÀNG & RÀNG BUỘC FK - DELETE]
[PASS] TC-CUS-14: Xóa khách hàng chưa có đơn hàng nào (Hard Delete - Bản ghi id=18 đã bị xóa)
[PASS] TC-CUS-15: Xóa mềm khách hàng đã có đơn hàng (Deactivate - is_active = FALSE)
[PASS] TC-CUS-16: PostgreSQL từ chối lệnh DELETE cứng khi có đơn hàng tham chiếu FK (23503)
[PASS] TC-CUS-17: Kiểm tra guard khi chưa chọn khách hàng (Id <= 0)

[NHÓM 4: TÌM KIẾM KHÁCH HÀNG - SEARCH]
[PASS] TC-CUS-18: Tìm theo tên chữ thường 'nguyễn' (ILIKE) (Tìm được khách hàng họ Nguyễn)
[PASS] TC-CUS-19: Tìm theo SĐT đầy đủ và một phần (SĐT đầy đủ: 1 khách; SĐT một phần: 14 khách)
[PASS] TC-CUS-20: Tìm theo mã khách hàng bằng số nguyên '5'
[PASS] TC-CUS-21: Tìm từ khóa không tồn tại -> Danh sách rỗng
[PASS] TC-CUS-22: Tìm từ khóa rỗng -> Hiển thị toàn bộ danh sách (14 khách hàng mẫu)

[NHÓM 5: RÀNG BUỘC CSDL - CONSTRAINTS]
[PASS] TC-DB-23: Chặn thêm SĐT đã tồn tại trong DB (Bắt UniqueViolation 23505)
[PASS] TC-DB-24: Chặn sửa SĐT sang số của khách hàng khác
[PASS] TC-DB-25: PostgreSQL CHECK constraint chặn SĐT chứa chữ cái
[PASS] TC-DB-26: PostgreSQL CHECK constraint chặn Họ tên toàn khoảng trắng
[PASS] TC-DB-27: Đơn hàng của khách hàng vẫn toàn vẹn 100% sau xóa mềm (Số đơn của khách ID=1: 2 đơn)
[PASS] TC-DB-28: Đảm bảo tính toàn vẹn CSDL, không sinh rác khi lỗi

==================================================================
KẾT QUẢ CHUNG: 28 PASS / 0 FAIL trên tổng số 28 kịch bản.
ĐÁNH GIÁ NGHIỆM THU: MODULE KHÁCH HÀNG & DATABASE ĐẠT CHUẨN 100%!
==================================================================
```

---

## 5. Kết luận nghiệm thu (Leader Verification Sign-off)

1. **Chất lượng mã nguồn & Nghiệp vụ (1.0 điểm UDQL2):**
   - Phân hệ Khách hàng của bạn **Nguyễn Thanh Hạ Uyên** hoạt động hoàn toàn chính xác, tuân thủ mô hình phân tầng: Giao diện XAML $\rightarrow$ Service $\rightarrow$ Repository $\rightarrow$ Database Npgsql.
   - Cơ chế Soft Delete thông minh bảo vệ tuyệt đối toàn vẹn CSDL, ngăn ngừa lỗi cascade ngoài ý muốn.
2. **Chất lượng CSDL & Ràng buộc (0.75 điểm UDQL2):**
   - Bảng `customers` được thiết kế chặt chẽ với các chỉ mục và ràng buộc chuẩn PostgreSQL, bắt lỗi trùng khóa và định dạng số điện thoại chuẩn xác.
3. **Xác nhận hoàn thành Task T10:**
   - Người kiểm thử (**Lê Huỳnh Anh Thư**) chính thức **XÁC NHẬN NGHIỆM THU ĐẠT 100%** đối với module của Uyên.
   - Toàn bộ 3 mục tiêu của Task T10 (Ghép main, Hoàn thiện README 9 mục, Test chéo Khách hàng & Database) chính thức hoàn thành xuất sắc!

