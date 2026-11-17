# BẢN ĐÓNG GÓP CỦA LÊ HUỲNH ANH THƯ (LEADER)
> **Mục đích:** Gửi bạn Diệp tổng hợp và ghép vào file `info.txt` nộp bài giữa kỳ môn UDQL2 & Lập trình Desktop.  
> **Thời gian:** 27/10/2026

---

## 1. Thông tin thành viên
* **Họ và tên:** Lê Huỳnh Anh Thư
* **MSSV:** 24120226
* **Vai trò:** Trưởng nhóm (Leader)
* **Phân hệ phụ trách chính:** Nền tảng hệ thống, Kiến trúc, Module Đơn hàng & Bán hàng (Task T1 – T11, TR).

---

## 2. Các tính năng / công việc đã hoàn thành (100%)

### a. Nền tảng & Cấu hình hệ thống (Task T1, T2, T3):
* Khởi tạo khung dự án WinUI 3 (Windows App SDK), thiết lập cấu trúc thư mục phân tầng rõ ràng cho cả 4 thành viên (`Core`, `Shared`, `Orders`, `Customers`, `Products`, `Categories`, `Reports`, `database`, `docs`).
* Soạn thảo quy ước làm việc nhóm, quy trình Git Flow (tạo feature branch riêng, quy ước commit message bằng động từ, quy trình Pull Request review) trong `CONTRIBUTING.md`.
* Xây dựng lớp kết nối CSDL PostgreSQL an toàn qua thư viện Npgsql (`Database.cs`), hỗ trợ cấu hình Session Pooler SSL của Supabase; cơ chế tự động nạp chuỗi kết nối qua file `.env` được bảo vệ an toàn bằng `.gitignore`.

### b. Phân hệ Đơn hàng & Bán hàng tại quầy (Task T4, T5, T6, T7):
* **Màn hình lập đơn hàng tại quầy (`CreateOrderPage.xaml`):** Chọn khách hàng, tìm kiếm biến thể theo từ khóa, điều chỉnh số lượng, kiểm tra tồn kho khả dụng tức thời, tự động tính thành tiền từng dòng và tổng tiền đơn.
* **Xử lý giao dịch bán hàng an toàn (`SqlOrderService.cs`):** Lưu đơn, lưu chi tiết món và trừ tồn kho trong cùng một **Database Transaction** an toàn; rollback sạch sẽ khi có sự cố mạng hoặc lỗi dữ liệu.
* **Quản lý vòng đời trạng thái đơn hàng 4 bước (`OrderStatusHelper.cs`):** `Pending` $\rightarrow$ `Confirmed` $\rightarrow$ `Shipping` $\rightarrow$ `Completed`.
* **Hủy đơn hàng an toàn:** Chỉ cho phép hủy khi đơn chưa hoàn tất, tự động hoàn trả tồn kho vào bảng `product_variants` và lưu vết lý do vào bảng lịch sử kho (`stock_movements`).
* **Màn hình tra cứu & Lọc đơn hàng (`OrdersPage.xaml`):** Lọc theo 6 tab trạng thái, lọc theo khoảng ngày linh hoạt (có các nút chọn nhanh: "Hôm nay", "7 ngày qua", "Tháng này"), tìm kiếm theo tên hoặc SĐT khách hàng, xem chi tiết đơn hàng dạng modal dialog.

### c. Tài liệu, Kiểm thử & Đóng gói (Task T8, T9, T10, T11, TR):
* Xây dựng bảng **26 kịch bản kiểm thử (Test Cases)** chi tiết cho Đơn hàng, đạt tỷ lệ 100% Pass (`docs/test-cases/orders-test-cases.md`).
* Soạn thảo tài liệu **Phân tích nghiệp vụ & Thiết kế hệ thống** toàn diện (`docs/system-analysis-and-design.md`) với 4 sơ đồ Mermaid (Use Case, Máy trạng thái, ERD, Kiến trúc hệ thống).
* Hoàn thiện tệp `README.md` chính của dự án đủ 9 đề mục chuẩn theo yêu cầu của Giảng viên, loại bỏ hoàn toàn các placeholder.
* Thực hiện kiểm thử chéo độc lập module Khách hàng & Database của Uyên với **28/28 Test Cases Pass** (`docs/test-cases/cross-test-customer-db-report.md`).
* Duyệt và quản lý tích hợp Pull Request của cả nhóm hằng ngày (TR), điều phối tiến độ không để tồn đọng PR quá 2 ngày.

### d. Kiến trúc 3 tầng & Xác thực Đăng nhập Cuối kỳ (Task T12, T13, T14):
* **Khung ASP.NET Core Web API & Quy ước (T12):** Thiết lập kiến trúc 3 tầng, thư viện `catstume.Core` chứa DTO/Enum dùng chung, tích hợp Swagger UI với JWT Bearer, middleware RFC 7807 ProblemDetails và thống nhất ma trận 4 vai trò.
* **ApiClient dùng chung (T13):** Xây dựng `ApiClient.Instance` kết nối RESTful API, tự động gắn Token, xử lý bóc tách lỗi RFC 7807 và sự kiện 401 Unauthorized / 403 Forbidden.
* **Xác thực & Quản lý phiên Đăng nhập Full-Stack (T14):**
  - Hiện thực API `/api/auth/login`, `/api/auth/change-password`, `/api/auth/me`.
  - Kiểm tra & băm mật khẩu BCrypt chuẩn (`$2a$11$`, workFactor = 11, tương thích tuyệt đối dữ liệu migration `002_final.sql`).
  - Tra cứu PostgreSQL `WHERE LOWER(username) = LOWER(@u)`, chặn tài khoản bị khóa (`is_active = false`), tự động cập nhật `last_login_at` theo giờ Việt Nam.
  - Cấp phát JWT token có hạn 8 tiếng kèm các Claims chuẩn (`NameIdentifier`, `Name`, `Role`, `Email`, `full_name`).
  - Xây dựng màn hình đăng nhập `LoginPage.xaml` phong cách Boutique Glass, có 4 nút điền nhanh tài khoản demo 1-click.
  - Cơ chế ghi nhớ đăng nhập an toàn bằng Windows DPAPI (`CredentialStorage.cs` sử dụng `ProtectedData.Protect` theo người dùng Windows hiện tại).
  - Hộp thoại đổi mật khẩu `ChangePasswordDialog.xaml` và tích hợp hiển thị Avatar Initials, Profile Flyout kèm chức năng Đổi mật khẩu & Đăng xuất tại thanh Header của `MainWindow`.

---

## 3. Các tính năng chưa làm được
* **Không có.** Toàn bộ các yêu cầu của giai đoạn Giữa kỳ theo Kế hoạch nhóm và Đề bài của Giảng viên đều đã được hoàn thành 100% và chạy thực tế ổn định.

---

## 4. Các tính năng / kỹ thuật đã bỏ nhiều công sức nhất (Điểm sáng kỹ thuật - Highlights)
1. **Đảm bảo tính toàn vẹn CSDL bằng Database Transaction:** Bọc toàn bộ thao tác INSERT vào `orders`, INSERT vào `order_items`, và UPDATE trừ tồn kho trong `product_variants` vào 1 transaction duy nhất. Đảm bảo tính nguyên tử (Atomicity), không bao giờ để xảy ra tình trạng "đã lưu đơn nhưng kho không trừ".
2. **Cơ chế chống Race-Condition khi Hủy đơn hàng:** Khi thực hiện hủy đơn, hệ thống sử dụng truy vấn khóa dòng `SELECT ... FOR UPDATE` trong transaction để ngăn chặn tuyệt đối tình trạng 2 nhân viên cùng lúc bấm hủy gây hoàn kho lặp đôi (Double refund).
3. **Nguyên tắc "Never trust client input" trong tính tiền:** Tổng tiền đơn hàng luôn được tự động tính toán lại độc lập tại tầng backend/service (`draft.Lines.Sum(l => l.UnitPrice * l.Quantity)`), tuyệt đối không nhận số tiền nhập tay từ giao diện gửi lên.
4. **Xử lý triệt để bug thời gian kinh điển trong bộ lọc ngày:** Trên giao diện người dùng chỉ chọn ngày dạng `dd/MM/yyyy`, hệ thống tự động cộng thêm 1 ngày (`toDate.AddDays(1)`) và dùng toán tử nửa mở `< @exclusiveToDate` trong câu lệnh SQL để bắt trọn vẹn từng mili-giây của ngày kết thúc (kể cả các đơn phát sinh lúc 23:59:59).

---

## 5. Các đề nghị cộng điểm
1. **Tính hoàn thiện và bao quát của bộ Test Cases:** Xây dựng riêng 26 test case cho module Đơn hàng và 28 test case kiểm thử chéo cho module Khách hàng, bao quát đầy đủ từ Happy Path, kiểm tra giá trị biên (Boundary), dữ liệu âm, vượt tồn kho đến xử lý lỗi CSDL.
2. **Tài liệu phân tích hệ thống chuyên nghiệp:** Soạn thảo tài liệu thiết kế hệ thống chi tiết (`system-analysis-and-design.md`) với 4 sơ đồ Mermaid chuẩn UML và từ điển dữ liệu (Data Dictionary) chi tiết 7 bảng, phân định rõ tầm nhìn kiến trúc từ 2 tầng giữa kỳ sang 3 tầng Web API cuối kỳ.
3. **Quy trình phát triển chuẩn công nghiệp:** Tuân thủ nghiêm ngặt Git Flow, 100% tính năng được phát triển trên nhánh riêng và nộp qua Pull Request có review chặt chẽ, commit message chuẩn convention, lịch sử phát triển liên tục và bảo mật tuyệt đối secret/token.

