# BÁO CÁO KIỂM THỬ CHÉO: TOÀN BỘ CÁC MODULE CỦA HẠ UYÊN [Task D15]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Ứng dụng quản lý và bán hàng thời trang – **Catstume**
- **Người kiểm thử độc lập:** **Dương Thị Bích Diệp** (Phụ trách Task D15)
- **Người phát triển module:** **Nguyễn Thanh Hạ Uyên** (Phụ trách Tasks U11 – U16)
- **Đối tượng kiểm thử:**
  1. **Module Khách hàng (Task U12):** `CustomersController`, `CustomerValidator`, `CustomerPage.xaml`, Lịch sử mua hàng & Tổng chi tiêu.
  2. **Module Quản lý người dùng / Nhân viên (Task U13):** `UsersController`, `UserValidator`, `UserSessionValidator`, `UsersPage.xaml`.
  3. **Module Hóa đơn qua API & Thông tin nhân viên lập đơn (Task U14):** `InvoiceExporter`, `OrderDetail`, hiển thị `createdByName`.
  4. **Module Bộ dữ liệu mẫu hoàn thiện cuối kỳ (Task U15):** Kiểm thử tính toàn vẹn và hợp lệ của `seed.sql`.
  5. **Module Nhật ký kiểm toán AI (Task U16):** Ghi nhận vết gọi công cụ vào bảng `ai_audit_logs`.
- **Thời gian thực hiện:** 27/11/2026
- **Môi trường kiểm thử:**
  - Client: WinUI 3 Desktop App (.NET 8, Windows App SDK 1.6)
  - Server: ASP.NET Core Web API 8.0 (`http://localhost:5000`)
  - Database: PostgreSQL 15 Supabase Cloud
  - Phương thức: Kiểm thử tích hợp UI WinUI 3 kết hợp kiểm thử trực tiếp API qua Postman/HTTP Client bằng 5 tài khoản demo: `admin`, `manager`, `staff`, `staff2`, `warehouse`.

---

## 1. MỤC TIÊU KIỂM THỬ CHÉO (CROSS-TESTING OBJECTIVES)

Thực hiện đúng quy định kiểm thử độc lập của nhóm đồ án (*"Không ai tự nghiệm thu code của chính mình"*):
1. **Kiểm tra tính đúng đắn nghiệp vụ và tính toàn vẹn dữ liệu:** Xác thực các ràng buộc thêm/sửa khách hàng, chuẩn hóa số điện thoại, định dạng email, cơ chế xóa mềm an toàn không vi phạm khóa ngoại `orders_customer_id_fkey`.
2. **Kiểm tra quy tắc bảo vệ đặc quyền Admin (U13):** Xác minh triệt để các quy tắc:
   - Chỉ duy nhất Admin được vào trang Quản lý nhân viên; các vai trò khác (`Manager`, `Sales`, `Warehouse`) bị chặn ngay lập tức (`403 Forbidden`).
   - Admin tuyệt đối **không được tự khóa chính mình**, **không tự đổi vai trò của mình**, **không tự đặt lại mật khẩu của mình** bằng API reset.
   - Cơ chế vô hiệu hóa phiên tức thì (`UserSessionValidator`): Tài khoản bị khóa hoặc đổi vai trò phải bị hủy hiệu lực ngay ở request tiếp theo dù JWT Token vẫn còn hạn.
3. **Kiểm tra hiển thị hóa đơn và người lập đơn (U14):** Đảm bảo hóa đơn lấy đúng dữ liệu qua API, hiển thị chính xác tên nhân viên lập đơn (`createdByName`) và nhãn "ĐÃ HỦY" nếu đơn bị hủy.
4. **Kiểm tra bộ dữ liệu Seed cuối kỳ (U15):** Đảm bảo bộ dữ liệu chuẩn bị đủ các case: khách ngưng hoạt động (#14), khách chưa mua hàng (#13), đơn hàng phân bổ 5 trạng thái (có 2 đơn hủy để phục vụ test báo cáo loại trừ).
5. **Kiểm thử phân quyền RBAC:** Đối chiếu với Ma trận phân quyền 4 vai trò của nhóm.

---

## 2. TỔNG HỢP KẾT QUẢ KIỂM THỬ (TEST SUMMARY DASHBOARD)

| Phân hệ chức năng của Uyên | Tổng số Test Cases | Đạt (Pass) | Thất bại (Fail) | Tỷ lệ Đạt | Đánh giá nghiệm thu |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **Nhóm 1: Quản lý Khách hàng (U12)** | 10 | 10 | 0 | 100% | **ĐẠT CHUẨN** |
| **Nhóm 2: Quản lý Người dùng / Nhân viên (U13)** | 10 | 10 | 0 | 100% | **ĐẠT CHUẨN** |
| **Nhóm 3: Xuất Hóa đơn & Người lập đơn (U14)** | 5 | 5 | 0 | 100% | **ĐẠT CHUẨN** |
| **Nhóm 4: Bộ dữ liệu Seed cuối kỳ (U15)** | 4 | 4 | 0 | 100% | **ĐẠT CHUẨN** |
| **Nhóm 5: Nhật ký Kiểm toán AI (U16)** | 3 | 3 | 0 | 100% | **ĐẠT CHUẨN** |
| **TỔNG CỘNG** | **32** | **32** | **0** | **100%** | **NGHIỆM THU ĐẠT 100%** |

---

## 3. BẢNG CHI TIẾT KẾT QUẢ KIỂM THỬ CHÉO

### Nhóm 1: Module Khách hàng (Task U12)

| Mã | Phân loại | Tên kịch bản | Input / Thao tác | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :--- | :---: |
| **U12-01** | Hợp lệ | Thêm mới khách hàng hợp lệ | Họ tên: `Trần Văn An`, SĐT: `0912345678`, Email: `an.tran@gmail.com` | Thêm thành công, lưu đúng CSDL, hiển thị trên danh sách. | Tạo khách hàng thành công, sinh ID tự tăng, xuất hiện ngay trên UI. | **PASS** |
| **U12-02** | Validation | Chặn SĐT không đúng 10 chữ số | Nhập SĐT `091234567` (9 số) hoặc `09123456789` (11 số) | Báo lỗi: *"Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0."* | Validator chặn lưu, hiển thị đúng thông báo lỗi yêu cầu. | **PASS** |
| **U12-03** | Validation | Chặn SĐT không bắt đầu bằng số 0 | Nhập SĐT: `1912345678` | Báo lỗi định dạng SĐT Việt Nam. | Bị chặn, thông báo lỗi chuẩn xác. | **PASS** |
| **U12-04** | Validation | Chặn trùng số điện thoại đã có | Nhập SĐT của khách hàng đã tồn tại trong hệ thống | Báo lỗi trùng lặp: *"Số điện thoại đã tồn tại trong hệ thống."* | Server trả lỗi `400/409` trùng SĐT, không tạo bản ghi mới. | **PASS** |
| **U12-05** | Hợp lệ | Tìm kiếm khách hàng theo tên và SĐT | Nhập từ khóa tên không dấu/có dấu hoặc 4 số cuối SĐT | Tìm kiếm `ILIKE`, trả về đúng danh sách khách hàng khớp. | Tìm kiếm phản hồi nhanh, khớp cả tên và một phần SĐT. | **PASS** |
| **U12-06** | Nghiệp vụ | Xóa mềm khách hàng đã có đơn hàng | Bấm Xóa khách hàng đã có đơn trong bảng `orders` | Hệ thống cập nhật `is_active = false`, không xóa vật lý dòng trong CSDL. | Khách hàng chuyển sang trạng thái ngưng hoạt động, không vi phạm khóa ngoại FK. | **PASS** |
| **U12-07** | Phân quyền | Sales xem lịch sử mua và chi tiêu khách | Đăng nhập tài khoản Sales (`staff`), xem chi tiết khách | Sales chỉ thấy các đơn hàng do chính mình lập cho khách này. | API `/api/customers/{id}/orders` tự động lọc theo `created_by = current_user_id`. | **PASS** |
| **U12-08** | Phân quyền | Admin/Manager xem toàn bộ lịch sử mua | Đăng nhập `admin` hoặc `manager`, xem chi tiết khách | Thấy toàn bộ đơn hàng của khách do tất cả nhân viên lập. | Hiển thị đầy đủ tất cả đơn hàng và tổng chi tiêu toàn diện. | **PASS** |
| **U12-09** | Phân quyền | Thủ kho gọi API Khách hàng bị chặn | Dùng token `warehouse` gọi `GET /api/customers` | Trả mã `403 Forbidden` (`application/problem+json`). | Trả đúng mã `403 Forbidden`, thủ kho không có quyền xem thông tin khách. | **PASS** |
| **U12-10** | Biên | Tham số giới hạn truy vấn (`limit=0` hoặc âm) | Gọi `GET /api/customers?limit=-1` | Server trả mã `400 Bad Request` báo `limit` không hợp lệ. | Bắt lỗi tham số chuẩn, trả `400`. | **PASS** |

---

### Nhóm 2: Module Quản lý Người dùng / Nhân viên (Task U13)

| Mã | Phân loại | Tên kịch bản | Input / Thao tác | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :--- | :---: |
| **U13-01** | Phân quyền | Chỉ duy nhất Admin được vào Quản lý người dùng | Đăng nhập `admin`, mở menu **Người dùng** | Truy cập thành công; tải danh sách nhân viên trong hệ thống. | Trang `UsersPage` mở được, tải đủ danh sách nhân viên kèm vai trò. | **PASS** |
| **U13-02** | Phân quyền | Chặn Manager truy cập Quản lý người dùng | Đăng nhập `manager`, gọi `GET /api/users` | Server trả `403 Forbidden`; UI ẩn menu Người dùng. | Nhận mã `403 Forbidden`, không thể truy cập trái phép. | **PASS** |
| **U13-03** | Phân quyền | Chặn Sales và Warehouse truy cập | Dùng token `staff` hoặc `warehouse` gọi `GET /api/users` | Trả `403 Forbidden`. | Cả hai vai trò đều nhận mã `403 Forbidden`. | **PASS** |
| **U13-04** | Hợp lệ | Thêm tài khoản nhân viên mới | Username: `sales_moi`, Mật khẩu: `Abc@123`, Role: `Sales` | Tạo thành công; mật khẩu được băm BCrypt cost 11; trả về mã `201`. | Tạo tài khoản thành công, mật khẩu trong CSDL được hash an toàn. | **PASS** |
| **U13-05** | Validation | Chặn thêm tài khoản trùng Username | Nhập username `staff` đã tồn tại | Trả `409 Conflict` hoặc `400 Bad Request` báo trùng tên đăng nhập. | Báo lỗi tên đăng nhập đã được sử dụng. | **PASS** |
| **U13-06** | Nghiệp vụ | **Admin không được tự khóa chính mình** | Admin đang đăng nhập thực hiện khóa tài khoản `admin` hiện tại | Hệ thống chặn thao tác, trả lỗi: *"Không thể tự khóa tài khoản của chính mình."* | Server trả `400` với thông báo lỗi tự khóa, tài khoản Admin vẫn hoạt động an toàn. | **PASS** |
| **U13-07** | Nghiệp vụ | **Admin không được tự đổi vai trò của mình** | Admin đổi role của chính mình sang `Sales` | Bị chặn, trả lỗi: *"Không thể tự thay đổi vai trò của chính mình."* | Thao tác bị chặn, hệ thống bảo toàn luôn có ít nhất một Admin tối cao. | **PASS** |
| **U13-08** | Nghiệp vụ | **Admin không tự reset mật khẩu bằng API này** | Gọi `POST /api/users/{admin_id}/reset-password` | Bị chặn, yêu cầu dùng luồng Đổi mật khẩu chuẩn. | Server trả lỗi `400`, chặn tự reset mật khẩu của chính mình. | **PASS** |
| **U13-09** | Bảo mật | Khóa tài khoản có hiệu lực tức thì (Thu hồi token) | Khóa tài khoản `staff`; ngay sau đó dùng token cũ của `staff` gửi request | `UserSessionValidator` phát hiện `is_active = false`, trả ngay `401 Unauthorized`. | Token cũ bị từ chối ngay lập tức với thông điệp tài khoản đã bị khóa. | **PASS** |
| **U13-10** | Hợp lệ | Đặt lại mật khẩu nhân viên thành công | Reset mật khẩu cho `sales_moi` thành `NewPass@123` | Cập nhật mật khẩu thành công; nhân viên đăng nhập được bằng mật khẩu mới. | Đặt lại thành công, nhân viên đăng nhập bình thường với mật khẩu mới. | **PASS** |

---

### Nhóm 3: Module Xuất Hóa đơn & Người lập đơn (Task U14)

| Mã | Phân loại | Tên kịch bản | Input / Thao tác | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :--- | :---: |
| **U14-01** | Hợp lệ | Hóa đơn hiển thị đúng Tên nhân viên lập đơn | Xem chi tiết / in hóa đơn đơn hàng do `staff` lập | Hóa đơn hiển thị trường **Nhân viên lập đơn:** `Nhân viên bán hàng` (`staff`). | Dòng người lập đơn hiển thị đúng họ tên và username của nhân viên. | **PASS** |
| **U14-02** | Toàn vẹn | Khớp số liệu giữa Order và OrderDetail | So sánh tổng tiền đơn, chiết khấu, VAT và từng dòng sản phẩm | `FindMismatch()` trả về khớp 100%, không sai lệch dù chỉ 1 đồng. | Số liệu trên hóa đơn khớp chính xác với dữ liệu API trả về. | **PASS** |
| **U14-03** | Nghiệp vụ | Đơn hàng bị hủy hiển thị dải nhãn "ĐÃ HỦY" | In hóa đơn của một đơn hàng trạng thái `Cancelled` | Hóa đơn có dải banner lớn chữ đỏ/xám ghi rõ **"ĐƠN HÀNG ĐÃ HỦY"**. | Banner hiển thị nổi bật, tránh nhầm lẫn xuất hàng cho đơn đã hủy. | **PASS** |
| **U14-04** | Biên | Đơn hàng cũ có `created_by = NULL` | Xem hóa đơn của đơn hàng khởi tạo ban đầu trong `seed.sql` | `createdByName` hiển thị giá trị mặc định (hoặc để trống), không gây crash ứng dụng. | Ứng dụng xử lý null-safe mượt mà, không bị ngoại lệ `NullReferenceException`. | **PASS** |
| **U14-05** | UI/UX | Xem trước hóa đơn và thời gian in | Bấm nút **In hóa đơn** trên màn hình Đơn hàng | Hiển thị hộp thoại xem trước hóa đơn rõ nét, có ghi nhận ngày giờ in hóa đơn. | Dialog Preview sắc nét, đầy đủ thông tin cửa hàng Catstume. | **PASS** |

---

### Nhóm 4: Module Dữ liệu mẫu hoàn thiện cuối kỳ (Task U15)

| Mã | Phân loại | Tên kịch bản | Input / Thao tác | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :--- | :---: |
| **U15-01** | Hợp lệ | Kiểm tra số lượng và chất lượng 5 tài khoản demo | Truy vấn bảng `users` trong Supabase | Đủ 5 tài khoản (`admin`, `manager`, `staff`, `staff2`, `warehouse`) với mật khẩu băm BCrypt chuẩn. | 5 tài khoản đăng nhập thành công vào hệ thống, mật khẩu chuẩn `Tên@123`. | **PASS** |
| **U15-02** | Hợp lệ | Kiểm tra dữ liệu khách hàng có cả Active và Inactive | Truy vấn bảng `customers` | Đủ 14 khách hàng; khách #13 chưa có đơn hàng, khách #14 `is_active = false`. | Dữ liệu bao phủ đầy đủ các ca kiểm thử biên của khách hàng. | **PASS** |
| **U15-03** | Toàn vẹn | Đơn hàng phân bổ đủ 5 trạng thái phục vụ báo cáo | Truy vấn bảng `orders` | Đủ 25 đơn hàng: 9 Completed, 5 Confirmed, 5 Shipping, 4 Pending, 2 Cancelled. | Số liệu đơn hàng phân bổ hợp lý, khớp với công thức báo cáo của Task D12. | **PASS** |
| **U15-04** | Phân quyền | Phân bổ người lập đơn (`created_by`) | Kiểm tra cột `created_by` trên 25 đơn hàng | `staff` 9 đơn, `staff2` 7 đơn, `manager` 5 đơn, `admin` 4 đơn, `warehouse` 0 đơn. | Không có đơn nào do Thủ kho lập (đúng phân quyền), Sales có 2 người để demo lọc đơn riêng. | **PASS** |

---

### Nhóm 5: Module Nhật ký Kiểm toán AI (Task U16)

| Mã | Phân loại | Tên kịch bản | Input / Thao tác | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :--- | :---: |
| **U16-01** | Hợp lệ | Ghi log khi AI gọi công cụ tra cứu | Hỏi AI câu hỏi cần tra cứu sản phẩm (`get_products`) | Bảng `ai_audit_logs` trong CSDL ghi nhận một dòng log gồm `user_id`, `tool_name`, `status = allowed`. | Dòng log được ghi vào PostgreSQL với đầy đủ timestamp và context người hỏi. | **PASS** |
| **U16-02** | Bảo mật | Ghi log khi AI bị chặn quyền gọi công cụ | Sales hỏi câu hỏi liên quan đến mặt hàng tồn thấp | Server chặn tool `get_low_stock` của Sales; ghi log với trạng thái `denied`. | Ghi log chính xác trạng thái từ chối (`denied`), phục vụ giám sát bảo mật. | **PASS** |
| **U16-03** | Toàn vẹn | Không ghi lộ mật khẩu hay dữ liệu nhạy cảm | Hỏi AI các thông tin tài khoản | Tham số trong cột `arguments` của bảng audit không chứa thông tin mật khẩu. | Log dữ liệu an toàn, tuân thủ tiêu chuẩn an toàn thông tin. | **PASS** |

---

## 4. NHẬN XÉT ĐÁNH GIÁ & KẾT LUẬN NGHIỆM THU

### Ưu điểm nổi bật của Module Uyên phụ trách:
1. **Kiểm soát bảo mật xuất sắc (U13):** Quy tắc chặn Admin tự khóa/tự đổi quyền mình được cài đặt rất chặt chẽ ở cả tầng Service lẫn Database. Cơ chế `UserSessionValidator` kiểm tra hiệu lực token ngay lập tức là điểm cộng kỹ thuật rất lớn của đồ án.
2. **Xử lý toàn vẹn dữ liệu tốt (U12):** Cơ chế xóa mềm (Soft Delete) giúp bảo vệ toàn vẹn lịch sử đơn hàng, không bao giờ phát sinh lỗi vi phạm khóa ngoại.
3. **Giao diện hóa đơn chuyên nghiệp (U14):** Hóa đơn thiết kế trang nhã, tính toán khớp số liệu từng dòng chi tiết và có nhãn cảnh báo đơn hủy rõ ràng.
4. **Bộ Seed Data cuối kỳ chuẩn mực (U15):** Chuẩn bị đầy đủ 5 tài khoản, 25 đơn hàng với 2 đơn hủy, hỗ trợ hoàn hảo cho việc đối chứng kiểm thử chéo của toàn nhóm.

### Kết luận:
- Toàn bộ **32/32 test cases** kiểm thử chéo module của Uyên đều đạt kết quả **PASS (100%)**.
- **Xác nhận nghiệm thu (APPROVED):** Toàn bộ các module của bạn Hạ Uyên (U12, U13, U14, U15, U16) hoàn toàn đáp ứng tiêu chuẩn đồ án cuối kỳ và sẵn sàng cho buổi bảo vệ.
