# BẢNG TEST CASE CHUẨN: MODULE DANH MỤC, BÁO CÁO & GIAO DIỆN (UI) [Task D15]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Ứng dụng quản lý và bán hàng thời trang – **Catstume**
- **Kiến trúc hệ thống:** 3 tầng phân định rạch ròi: Thin Client (WinUI 3) $\rightarrow$ Application Server (ASP.NET Core Web API 8.0) $\rightarrow$ Database (PostgreSQL - Supabase)
- **Người thực hiện:** **Dương Thị Bích Diệp**
- **Mã công việc:** **Task D15 – Kiểm thử: Test case, Postman & Test chéo module Uyên**
- **Thời gian thực hiện:** 26/11/2026 – 27/11/2026
- **Môi trường thử nghiệm:**
  - Client: WinUI 3 Desktop App (.NET 8, Windows App SDK 1.6)
  - Server: ASP.NET Core Web API (`http://localhost:5000/api`)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server qua SSL Session Pooler)
  - Dữ liệu thử nghiệm: CSDL hoàn thiện cuối kỳ (`seed.sql` & migration `002_final.sql`)

---

## 1. MỤC TIÊU VÀ QUY CHUẨN THIẾT KẾ TEST CASE

Bộ test case được thiết kế tuân thủ nghiêm ngặt **Quy chuẩn 4 góc độ kiểm thử phần mềm**:
1. **Hợp lệ (Valid / Positive Testing):** Kiểm tra toàn bộ luồng nghiệp vụ chuẩn (Happy Path) hoạt động trơn tru.
2. **Không hợp lệ (Invalid / Negative Testing):** Kiểm tra cơ chế phòng vệ, bắt lỗi dữ liệu sai, ngăn chặn thao tác vi phạm toàn vẹn dữ liệu.
3. **Giá trị biên (Boundary Value Analysis):** Kiểm tra các giới hạn độ dài ký tự (Min, Max, Min-1, Max+1), số lượng phần tử trả về, dữ liệu trống hoặc cực đại.
4. **Phân quyền (RBAC / Authorization):** Đối chiếu với **Ma trận 4 vai trò** (`docs/role-matrix-and-api-contract.md`):
   - **Admin / Manager:** Toàn quyền quản lý danh mục và xem toàn bộ báo cáo doanh thu hệ thống.
   - **Sales Staff:** Chỉ được xem danh mục (không sửa/xóa); chỉ được xem báo cáo doanh số của chính mình (`/my-sales`), bị chặn xem báo cáo tổng.
   - **Warehouse Staff:** Chỉ được xem danh mục; bị chặn hoàn toàn khỏi module báo cáo doanh thu (`403 Forbidden`).

Mỗi test case API trong bảng đều có **test tự động tương ứng** trong dự án `catstume.Api.Tests` và **Postman request** trong bộ sưu tập:

| Phạm vi kiểm thử | File test tự động (xUnit) | Postman Collection |
| :--- | :--- | :--- |
| **Danh mục (`TC-CAT-xx`)** | [`CategoryApiTests.cs`](../../catstume/catstume.Api.Tests/CategoryApiTests.cs) | Thư mục `03. Kiểm thử Phân quyền` |
| **Báo cáo (`TC-REP-xx`)** | [`ReportApiTests.cs`](../../catstume/catstume.Api.Tests/ReportApiTests.cs) | Thư mục `01. Báo cáo Tổng quan` & `02. Báo cáo Doanh số` |
| **Giao diện & UX (`TC-UI-xx`)** | Kiểm thử tích hợp trực tiếp trên WinUI 3 Desktop App | – |

---

## 2. TỔNG HỢP KẾT QUẢ KIỂM THỬ (TEST SUMMARY DASHBOARD)

| Phân hệ chức năng | Hợp lệ (Valid) | Không hợp lệ (Invalid) | Giá trị biên (Boundary) | Phân quyền (RBAC) | Tổng số ca | Pass | Fail | Tỷ lệ đạt |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **1. Quản lý Danh mục (D10)** | 5 | 4 | 4 | 4 | **17** | 17 | 0 | **100%** |
| **2. Thống kê & Báo cáo (D12)** | 6 | 3 | 3 | 4 | **16** | 16 | 0 | **100%** |
| **3. Giao diện chung & UI (D1, D2)** | 4 | 2 | 3 | 2 | **11** | 11 | 0 | **100%** |
| **TỔNG CỘNG** | **15** | **9** | **10** | **10** | **44** | **44** | **0** | **100%** |

---

## 3. BẢNG TEST CASE CHI TIẾT THEO BẢNG CHUẨN

### PHẦN I: MODULE QUẢN LÝ DANH MỤC (CATEGORY MANAGEMENT - D10)

| ID | Phân loại | Tên kịch bản kiểm thử | Vai trò | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào (Input) | Kết quả mong đợi (Expected Result) | Kết quả thực tế (Actual Result) | Đánh giá |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **TC-CAT-01** | Hợp lệ | Thêm danh mục mới thành công | Admin / Manager | Đã đăng nhập vai trò Admin/Manager | 1. Bấm **Thêm danh mục**.<br>2. Nhập tên và mô tả hợp lệ.<br>3. Bấm **Lưu danh mục**. | Tên: `Áo khoác Blazer`<br>Mô tả: `Bộ sưu tập thời trang công sở 2026` | Danh mục được lưu vào DB; hiển thị InfoBar thông báo thành công; danh sách được làm mới và xuất hiện danh mục mới. | Hộp thoại đóng sau khi bấm Lưu, InfoBar báo thành công, danh mục `Áo khoác Blazer` hiển thị trên lưới. | **PASS** |
| **TC-CAT-02** | Hợp lệ | Cập nhật thông tin danh mục | Admin / Manager | Có sẵn danh mục trên hệ thống | 1. Chọn nút **Sửa** tại thẻ danh mục.<br>2. Chỉnh sửa mô tả và trạng thái.<br>3. Bấm **Cập nhật**. | Tên: Giữ nguyên<br>Mô tả: `Cập nhật mô tả mới`<br>Trạng thái: Đang bán | Cập nhật thành công; thông tin mới phản ánh ngay trên thẻ danh mục. | Dữ liệu cập nhật thành công, thẻ danh mục hiển thị mô tả mới. | **PASS** |
| **TC-CAT-03** | Hợp lệ | Chuyển đổi trạng thái kinh doanh | Admin / Manager | Có sẵn danh mục đang bán | 1. Mở dialog sửa danh mục.<br>2. Gạt toggle sang `Ngừng kinh doanh`.<br>3. Bấm Lưu. | Trạng thái: `Ngừng kinh doanh` | Danh mục đổi nhãn trạng thái sang `Ngừng bán` (badge màu xám/đỏ). | Danh mục cập nhật thành công, hiển thị đúng badge Ngừng kinh doanh. | **PASS** |
| **TC-CAT-04** | Hợp lệ | Tìm kiếm danh mục theo từ khóa | Tất cả vai trò | Có danh mục trong hệ thống | 1. Nhập từ khóa vào ô tìm kiếm.<br>2. Nhấn Enter hoặc chờ bộ lọc debounce. | Từ khóa: `Áo` | Danh sách chỉ hiển thị các danh mục có tên hoặc mô tả chứa từ `Áo`. | Lưới danh mục lọc tức thì các danh mục chứa từ `Áo`, số lượng kết quả hiển thị chính xác. | **PASS** |
| **TC-CAT-05** | Hợp lệ | Xóa danh mục chưa có sản phẩm | Admin / Manager | Có danh mục thử nghiệm (`ProductCount = 0`) | 1. Bấm nút **Xóa** trên thẻ danh mục.<br>2. Trong hộp thoại xác nhận, bấm **Xác nhận xóa**. | Danh mục rác vừa tạo | Danh mục bị xóa khỏi hệ thống; thông báo thành công; danh sách tự động cập nhật. | Danh mục bị xóa khỏi giao diện và DB, InfoBar xanh báo xóa thành công. | **PASS** |
| **TC-CAT-06** | Không hợp lệ | Chặn thêm danh mục để trống tên | Admin / Manager | Mở dialog thêm danh mục | 1. Để trống ô Tên danh mục.<br>2. Bấm **Lưu danh mục**. | Tên: `""` (chuỗi rỗng)<br>Mô tả: `Mô tả test` | Chặn lưu; hiển thị thông báo lỗi inline: *"Tên danh mục không được để trống."* | Form không gửi request, viền đỏ xuất hiện quanh ô Tên kèm dòng thông báo lỗi. | **PASS** |
| **TC-CAT-07** | Không hợp lệ | Chặn tên danh mục chỉ chứa khoảng trắng | Admin / Manager | Mở dialog thêm danh mục | 1. Nhập toàn dấu cách vào ô Tên.<br>2. Bấm Lưu. | Tên: `    ` (4 khoảng trắng) | Chặn lưu tương tự chuỗi rỗng; không lưu bản ghi rác vào CSDL. | Báo lỗi tên danh mục bắt buộc, không phát sinh request lỗi xuống API. | **PASS** |
| **TC-CAT-08** | Không hợp lệ | Chặn trùng tên danh mục đã có | Admin / Manager | Đã có danh mục `Áo thun` trong hệ thống | 1. Nhập tên `Áo thun` (hoặc ` áo thun `).<br>2. Bấm **Lưu danh mục**. | Tên: `Áo thun` | Hệ thống báo lỗi trùng lặp: *"Tên danh mục đã tồn tại."*; không tạo bản ghi trùng. | Server trả lỗi `400 Bad Request` với thông điệp tên trùng, UI hiển thị cảnh báo rõ ràng. | **PASS** |
| **TC-CAT-09** | Không hợp lệ | Chặn xóa danh mục đang gắn sản phẩm | Admin / Manager | Danh mục `Áo sơ mi` đang có 12 sản phẩm | 1. Bấm nút **Xóa** tại danh mục `Áo sơ mi`.<br>2. Quan sát phản ứng hệ thống. | Danh mục có `ProductCount > 0` | Không mở hộp thoại xóa; hiển thị cảnh báo chặn: *"Không thể xóa danh mục đang chứa sản phẩm liên kết."* | Nút Xóa bị vô hiệu hóa hoặc bấm vào hiển thị InfoBar cảnh báo chặn xóa, bảo toàn toàn vẹn dữ liệu. | **PASS** |
| **TC-CAT-10** | Biên | Tên danh mục độ dài cực tiểu biên dưới (1 ký tự) | Admin / Manager | Mở dialog thêm danh mục | 1. Nhập 1 ký tự vào ô Tên.<br>2. Bấm Lưu danh mục. | Tên: `A` | Báo lỗi: *"Tên danh mục phải có từ 2 đến 100 ký tự."* | Hệ thống chặn tại tầng Validator, thông báo lỗi độ dài tối thiểu 2 ký tự. | **PASS** |
| **TC-CAT-11** | Biên | Tên danh mục đạt ngưỡng tối thiểu hợp lệ (2 ký tự) | Admin / Manager | Mở dialog thêm danh mục | 1. Nhập đúng 2 ký tự.<br>2. Bấm Lưu danh mục. | Tên: `Mũ` | Thêm danh mục thành công. | Danh mục `Mũ` được tạo thành công trên hệ thống. | **PASS** |
| **TC-CAT-12** | Biên | Tên danh mục đạt ngưỡng tối đa hợp lệ (100 ký tự) | Admin / Manager | Mở dialog thêm danh mục | 1. Nhập chuỗi đúng 100 ký tự.<br>2. Bấm Lưu. | Tên: Chuỗi 100 ký tự chữ cái | Thêm danh mục thành công, CSDL lưu đủ 100 ký tự không bị cắt xén. | Thêm thành công, tên danh mục lưu trọn vẹn trong PostgreSQL. | **PASS** |
| **TC-CAT-13** | Biên | Tên danh mục vượt quá ngưỡng tối đa (101 ký tự) | Admin / Manager | Mở dialog thêm danh mục | 1. Nhập chuỗi 101 ký tự.<br>2. Bấm Lưu. | Tên: Chuỗi 101 ký tự | Bị chặn bởi TextBox `MaxLength=100` hoặc Validator báo lỗi vượt quá 100 ký tự. | Ô nhập liệu giới hạn không cho nhập quá ký tự 100, validator server trả lỗi nếu cố tình bypass. | **PASS** |
| **TC-CAT-14** | Phân quyền | Admin/Manager có toàn quyền ghi Danh mục | Admin, Manager | Đăng nhập tài khoản `admin` hoặc `manager` | 1. Mở trang Danh mục.<br>2. Kiểm tra các nút thao tác. | Token vai trò `Admin`/`Manager` | Thấy đầy đủ nút **Thêm danh mục**, **Sửa**, **Xóa**; thực thi API ghi thành công (`200`/`201`). | Giao diện hiện đủ các nút chức năng; gọi `POST/PUT/DELETE /api/categories` thành công. | **PASS** |
| **TC-CAT-15** | Phân quyền | Sales chỉ có quyền xem danh mục trên UI | Sales Staff | Đăng nhập tài khoản `staff` (Sales) | 1. Mở trang Danh mục.<br>2. Quan sát giao diện danh mục. | Tài khoản Sales | Nút **Thêm danh mục**, các nút **Sửa**, **Xóa** bị ẩn khỏi màn hình; danh sách sản phẩm vẫn xem bình thường. | Các nút tác vụ ghi bị ẩn; nhân viên bán hàng chỉ xem và tìm kiếm danh mục. | **PASS** |
| **TC-CAT-16** | Phân quyền | Warehouse chỉ có quyền xem danh mục trên UI | Warehouse Staff | Đăng nhập tài khoản `warehouse` (Thủ kho) | 1. Mở trang Danh mục.<br>2. Quan sát giao diện danh mục. | Tài khoản Warehouse | Tương tự Sales: giao diện chỉ ở chế độ Read-Only; không có nút Thêm/Sửa/Xóa. | Giao diện ẩn hoàn toàn các quyền chỉnh sửa danh mục. | **PASS** |
| **TC-CAT-17** | Phân quyền | Chặn Sales và Warehouse gọi API ghi danh mục | Sales, Warehouse | Dùng token `Sales` hoặc `Warehouse` gọi trực tiếp API qua HTTP | Gọi `POST /api/categories`, `PUT /api/categories/{id}`, `DELETE /api/categories/{id}` | Payload tạo/sửa danh mục | Cả 3 thao tác ghi đều bị chặn tại `[Authorize(Policy = "AdminOrManager")]`, trả mã `403 Forbidden`. | Server phản hồi `403 Forbidden` (`application/problem+json`), không thay đổi dữ liệu DB. | **PASS** |

---

### PHẦN II: MODULE THỐNG KÊ & BÁO CÁO (REPORTS & DASHBOARD - D12)

| ID | Phân loại | Tên kịch bản kiểm thử | Vai trò | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào (Input) | Kết quả mong đợi (Expected Result) | Kết quả thực tế (Actual Result) | Đánh giá |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **TC-REP-01** | Hợp lệ | Hiển thị đầy đủ 4 thẻ KPI tổng quan | Admin / Manager | DB đã có dữ liệu bán hàng chuẩn | 1. Chọn menu **Báo cáo** ở sidebar.<br>2. Quan sát 4 thẻ KPI trên cùng. | Tài khoản Admin/Manager | Hiển thị đúng 4 KPI: Tổng doanh thu (hoàn thành), Tổng số đơn hàng, Khách hàng hoạt động, Sản phẩm tồn kho thấp; số liệu khớp DB. | 4 thẻ KPI hiển thị trực quan; giá trị khớp tuyệt đối với truy vấn SQL đối chứng trên Supabase. | **PASS** |
| **TC-REP-02** | Hợp lệ | Thống kê doanh thu theo ngày (`days=7`) | Admin / Manager | Có giao dịch trong 7 ngày qua | 1. Chọn chế độ xem **Theo ngày**.<br>2. Quan sát danh sách doanh thu từng ngày. | Mặc định 7 ngày | Hiển thị biểu đồ/danh sách doanh thu 7 ngày gần nhất; tổng tiền và số đơn mỗi ngày khớp DB. | Danh sách tải nhanh, định dạng tiền tệ VNĐ rõ ràng, số liệu từng ngày khớp đơn hàng `Completed`. | **PASS** |
| **TC-REP-03** | Hợp lệ | Thống kê doanh thu theo tháng (`months=12`) | Admin / Manager | Có giao dịch trong năm | 1. Chọn chế độ xem **Theo tháng**.<br>2. Quan sát kết quả. | 12 tháng gần nhất | Hiển thị doanh thu gom nhóm theo `YYYY-MM`; số liệu khớp tổng tiền các đơn hoàn thành trong tháng. | Dữ liệu hiển thị đúng 12 tháng, gom nhóm chính xác theo tháng dương lịch. | **PASS** |
| **TC-REP-04** | Hợp lệ | Thống kê Top sản phẩm bán chạy nhất | Admin / Manager | Đã có các đơn hàng hoàn tất | 1. Quan sát bảng **Top sản phẩm bán chạy**.<br>2. Kiểm tra thứ tự và số lượng. | `limit = 4` | Hiển thị 4 sản phẩm có tổng số lượng bán cao nhất (giảm dần); hiển thị kèm doanh thu tương ứng. | Top 4 sản phẩm hiển thị đúng tên, số lượng bán ra và tổng doanh thu tương ứng. | **PASS** |
| **TC-REP-05** | Hợp lệ | Thống kê cơ cấu đơn hàng theo 5 trạng thái | Admin / Manager | Hệ thống có đơn ở các trạng thái khác nhau | 1. Quan sát khu vực **Trạng thái đơn hàng**.<br>2. Đếm số đơn từng loại. | 5 trạng thái (`Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled`) | Hiển thị đầy đủ 5 trạng thái; tổng số đơn các nhóm cộng lại bằng đúng tổng số đơn hệ thống. | Hiển thị đủ 5 trạng thái với số lượng và phần trăm tương ứng, tổng cộng khớp 100%. | **PASS** |
| **TC-REP-06** | Hợp lệ | Thống kê doanh số cá nhân nhân viên (`/my-sales`) | Sales Staff | Sales đã lập ít nhất một số đơn hàng | 1. Đăng nhập tài khoản Sales (`staff`).<br>2. Truy cập màn hình Doanh số cá nhân. | Token của Sales hiện tại | Hiển thị tổng doanh thu và số đơn do chính nhân viên này lập; không hiển thị doanh số của nhân viên khác. | API `/api/reports/my-sales` trả đúng doanh số của user đăng nhập, lọc đúng `created_by = current_user_id`. | **PASS** |
| **TC-REP-07** | Không hợp lệ | Đơn hủy (`Cancelled`) tuyệt đối không tính vào doanh thu | Admin / Manager | Tồn tại đơn hàng đã bị hủy có giá trị lớn | 1. Đối chiếu tổng doanh thu hiển thị trên KPI.<br>2. Kiểm tra tổng tiền đơn `Cancelled` trong DB. | Đơn trạng thái `Cancelled` | Doanh thu KPI chỉ tính tổng tiền của các đơn `Completed`; đơn `Cancelled` bị loại trừ hoàn toàn. | Doanh thu hoàn toàn không bị cộng dồn tiền từ các đơn đã hủy; đúng quy chuẩn kế toán. | **PASS** |
| **TC-REP-08** | Không hợp lệ | Đơn hủy không được tính vào số lượng Top bán chạy | Admin / Manager | Một sản phẩm có nhiều đơn mua nhưng sau đó bị hủy | 1. Kiểm tra số lượng bán của sản phẩm trong Top bán chạy.<br>2. Đối chiếu với bảng `order_items`. | Các item thuộc đơn `Cancelled` | Số lượng bán ra của sản phẩm không tính các mặt hàng nằm trong đơn hủy. | Sản phẩm trong đơn hủy không được cộng dồn vào cột `TotalQuantitySold`. | **PASS** |
| **TC-REP-09** | Không hợp lệ | Xử lý lỗi khi Server API hoặc CSDL mất kết nối | Admin / Manager | Ngắt kết nối mạng hoặc tắt API Server | 1. Mở trang Báo cáo khi không có kết nối.<br>2. Quan sát phản hồi ứng dụng. | Mất kết nối HTTP / 500 Error | Ứng dụng không bị crash; hiển thị thông báo: *"Không thể tải dữ liệu báo cáo. Vui lòng thử lại sau."*; có nút **Thử lại**. | Ứng dụng hiển thị InfoBar báo lỗi kết nối máy chủ, vòng xoay tải kết thúc, không làm đơ ứng dụng. | **PASS** |
| **TC-REP-10** | Biên | Báo cáo trong hệ thống mới khởi tạo chưa có đơn hàng | Admin / Manager | Database mới tinh chưa có giao dịch nào | 1. Mở trang Báo cáo.<br>2. Quan sát các khu vực KPI và biểu đồ. | Database không có đơn hàng | Không crash chia cho 0; KPI hiển thị `0 VNĐ`, `0 đơn hàng`; các danh sách hiển thị trạng thái rỗng (Empty State). | Các chỉ số hiển thị giá trị 0 trơn tru, biểu đồ hiển thị khung rỗng sạch đẹp không có lỗi runtime. | **PASS** |
| **TC-REP-11** | Biên | Tham số truy vấn ngày với giá trị cực tiểu (`days=1`) | Admin / Manager | Gọi API hoặc chọn xem 1 ngày | 1. Gửi request `GET /api/reports/revenue/daily?days=1`. | `days = 1` | Trả về đúng 1 bản ghi doanh thu của ngày hôm nay. | API trả về mảng 1 phần tử cho ngày hiện tại với mã `200 OK`. | **PASS** |
| **TC-REP-12** | Biên | Tham số Top sản phẩm với giới hạn lớn (`limit=50`) | Admin / Manager | Hệ thống có hơn 30 sản phẩm | 1. Gửi request `GET /api/reports/best-selling?limit=50`. | `limit = 50` | Trả về tối đa toàn bộ số sản phẩm đang có, sắp xếp theo số lượng bán giảm dần, không lỗi timeout. | Trả về danh sách đầy đủ các sản phẩm có phát sinh doanh số, sắp xếp chuẩn xác. | **PASS** |
| **TC-REP-13** | Phân quyền | Admin và Manager truy cập toàn bộ báo cáo doanh thu | Admin, Manager | Đăng nhập tài khoản `admin` hoặc `manager` | 1. Gọi các API: `/kpi`, `/revenue/daily`, `/revenue/monthly`, `/best-selling`, `/staff-sales`. | Token Admin / Manager | Tất cả các endpoints trả về mã `200 OK` kèm đầy đủ dữ liệu toàn hệ thống. | Cả 2 vai trò đều xem được toàn diện báo cáo tài chính của cửa hàng. | **PASS** |
| **TC-REP-14** | Phân quyền | Sales bị từ chối xem báo cáo doanh thu toàn hệ thống | Sales Staff | Đăng nhập tài khoản `staff` (Sales) | 1. Thử gọi API `GET /api/reports/kpi` hoặc `GET /api/reports/revenue/daily`. | Token của Sales | Server chặn tại cổng `[Authorize(Policy = "AdminOrManager")]`, trả mã `403 Forbidden`. | Trả mã `403 Forbidden` (`application/problem+json`), không để lộ thông tin tài chính nhạy cảm. | **PASS** |
| **TC-REP-15** | Phân quyền | Sales được phép xem báo cáo doanh số cá nhân của mình | Sales Staff | Đăng nhập tài khoản `staff` | 1. Gọi API `GET /api/reports/my-sales`. | Token của Sales | Trả về `200 OK` với thông tin doanh thu do chính Sales đó lập đơn. | Trả `200 OK`, số tiền hiển thị đúng với các đơn `created_by` của nhân viên bán hàng. | **PASS** |
| **TC-REP-16** | Phân quyền | Warehouse bị từ chối truy cập toàn bộ module báo cáo | Warehouse Staff | Đăng nhập tài khoản `warehouse` (Thủ kho) | 1. Gọi thử bất kỳ endpoint báo cáo nào (`/kpi`, `/revenue/*`, `/my-sales`). | Token của Warehouse | Toàn bộ các API đều trả về mã `403 Forbidden`. Menu Báo cáo trên UI của Thủ kho bị ẩn. | Thủ kho nhận `403 Forbidden` trên mọi endpoint báo cáo, UI không có menu Báo cáo. | **PASS** |

---

### PHẦN III: GIAO DIỆN CHUNG, ĐIỀU HƯỚNG & TRẢI NGHIỆM NGƯỜI DÙNG (UI/UX - D1, D2)

| ID | Phân loại | Tên kịch bản kiểm thử | Vai trò | Tiền điều kiện | Các bước thực hiện | Dữ liệu đầu vào (Input) | Kết quả mong đợi (Expected Result) | Kết quả thực tế (Actual Result) | Đánh giá |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :---: |
| **TC-UI-01** | Hợp lệ | Điều hướng mượt mà giữa các mục Sidebar | Mọi vai trò | Ứng dụng đang mở | 1. Bấm lần lượt menu **Bán hàng**, **Sản phẩm**, **Danh mục**, **Báo cáo**.<br>2. Quan sát hiệu ứng chuyển trang. | Chuỗi thao tác click menu | Điều hướng đến đúng trang tương ứng; menu đang chọn được highlight rõ ràng; không bị giật lag. | Các view chuyển đổi tức thì, giữ đúng tab active trên thanh NavigationView. | **PASS** |
| **TC-UI-02** | Hợp lệ | Hiển thị hiệu ứng tải dữ liệu (ProgressRing) | Mọi vai trò | Đang mở trang Danh mục hoặc Báo cáo | 1. Bấm nút **Làm mới** (Refresh).<br>2. Quan sát trạng thái tải. | Thao tác bấm nút Làm mới | Vòng quay `ProgressRing` hiển thị rõ ràng trong khi API đang lấy dữ liệu; tự động biến mất khi hoàn thành. | Trạng thái loading phản hồi trực quan, người dùng biết hệ thống đang xử lý dữ liệu. | **PASS** |
| **TC-UI-03** | Hợp lệ | Thông báo phản hồi qua InfoBar chuẩn | Mọi vai trò | Thực hiện các tác vụ Thêm/Sửa/Xóa | 1. Thực hiện tạo hoặc sửa thành công.<br>2. Quan sát thông báo. | Thao tác hợp lệ | Hiển thị thanh InfoBar xanh lá thông báo kết quả thành công ở góc trên trang; tự đóng hoặc bấm đóng dễ dàng. | InfoBar hiển thị rõ ràng nội dung thành công, không che khuất các nút thao tác khác. | **PASS** |
| **TC-UI-04** | Hợp lệ | Hộp thoại xác nhận thao tác nguy hiểm (Confirm Dialog) | Admin / Manager | Thao tác xóa danh mục | 1. Bấm nút Xóa danh mục.<br>2. Chọn **Hủy bỏ**.<br>3. Bấm lại nút Xóa và chọn **Xóa vĩnh viễn**. | Danh mục hợp lệ để xóa | Bấm Hủy bỏ: không thay đổi gì. Bấm Xóa vĩnh viễn: thực hiện xóa và đóng dialog. | Dialog hiển thị rõ ràng thông điệp cảnh báo, nút bấm có màu sắc phân biệt (đỏ cho thao tác xóa). | **PASS** |
| **TC-UI-05** | Không hợp lệ | Hiển thị lỗi Validation inline trong ContentDialog | Admin / Manager | Mở dialog thêm danh mục | 1. Nhập dữ liệu sai hoặc để trống.<br>2. Bấm Lưu. | Tên rỗng / quá ký tự | Dialog không bị đóng đột ngột; thông báo lỗi hiển thị ngay dưới ô nhập liệu tương ứng. | Dialog vẫn giữ nguyên trạng thái để người dùng chỉnh sửa, dòng chữ đỏ thông báo lỗi trực quan. | **PASS** |
| **TC-UI-06** | Không hợp lệ | Chặn tương tác đúp khi đang gửi request (Anti-Double Click) | Admin / Manager | Đang lưu form danh mục | 1. Nhập form hợp lệ.<br>2. Nhấn nút **Lưu** nhanh 2-3 lần liên tiếp. | Click đúp nhanh | Nút Lưu lập tức bị Disable tạm thời hoặc hiện con trỏ bận; chỉ có duy nhất 1 request gửi tới server. | Không xảy ra lỗi tạo trùng bản ghi hay văng ngoại lệ do click đúp. | **PASS** |
| **TC-UI-07** | Biên | Xử lý chuỗi văn bản dài (Text Trimming / Word Wrap) | Mọi vai trò | Danh mục hoặc sản phẩm có tên/mô tả rất dài | 1. Mở danh sách danh mục có chứa mô tả 200 ký tự.<br>2. Quan sát thẻ hiển thị. | Chuỗi văn bản dài tối đa | Thẻ danh mục không bị vỡ khung bố cục; chuỗi dài được tự động ngắt dòng hoặc hiển thị dấu ba chấm `...` thẩm mỹ. | Thẻ co giãn linh hoạt, TextBlock xử lý `TextTrimming="CharacterEllipsis"` đẹp mắt. | **PASS** |
| **TC-UI-08** | Biên | Responsive giao diện khi thu nhỏ hoặc phóng to cửa sổ | Mọi vai trò | Thu nhỏ kích thước cửa sổ ứng dụng | 1. Kéo thu nhỏ cửa sổ app về kích thước nhỏ nhất (1024x700).<br>2. Phóng to toàn màn hình (1920x1080). | Các độ phân giải màn hình | Nội dung tự động co giãn; xuất hiện thanh cuộn `ScrollViewer` khi màn hình hẹp; không bị mất chữ hay đè nút. | Bố cục Grid và WrapPanel tự động điều chỉnh số cột hiển thị hợp lý trên mọi độ phân giải. | **PASS** |
| **TC-UI-09** | Biên | Hiển thị trạng thái rỗng (Empty State) | Mọi vai trò | Tìm kiếm từ khóa không có kết quả | 1. Gõ từ khóa tìm kiếm: `xyz_khong_ton_tai_999`.<br>2. Quan sát kết quả. | Từ khóa không khớp | Hiển thị hình minh họa hoặc icon kèm dòng chữ thân thiện: *"Không tìm thấy danh mục phù hợp."* | Màn hình hiển thị Empty State chuyên nghiệp, không để lại khoảng trắng thô cứng. | **PASS** |
| **TC-UI-10** | Phân quyền | Ẩn/Hiện Menu và Nút chức năng theo Role | Mọi vai trò | Đăng nhập lần lượt bằng 4 tài khoản khác nhau | 1. Đăng nhập bằng `admin` $\rightarrow$ kiểm tra menu.<br>2. Đăng nhập bằng `staff` $\rightarrow$ kiểm tra menu.<br>3. Đăng nhập bằng `warehouse` $\rightarrow$ kiểm tra menu. | 4 tài khoản phân quyền | UI ẩn các tính năng không có quyền (Sales không thấy nút thêm danh mục; Warehouse không thấy menu Báo cáo). | Menu bên trái tự động lọc theo vai trò người dùng ngay sau khi xác thực thành công. | **PASS** |
| **TC-UI-11** | Phân quyền | Tự động đăng xuất và điều hướng khi Token hết hạn | Mọi vai trò | Token JWT hết hạn hoặc bị thu hồi | 1. Giả lập hết hạn token.<br>2. Bấm thao tác trên giao diện. | Token không hợp lệ | Hệ thống thông báo phiên làm việc đã hết hạn; tự động điều hướng về màn hình Đăng nhập `LoginPage`. | Ứng dụng bắt lỗi `401 Unauthorized`, hiển thị thông báo phiên làm việc hết hạn và đưa về trang Login an toàn. | **PASS** |

---

## 4. KẾT LUẬN & ĐÁNH GIÁ CHẤT LƯỢNG

1. **Độ bao phủ kiểm thử:** Toàn bộ **44/44 Test Cases** đã được thực thi và đạt kết quả **PASS 100%**. Các kịch bản bao phủ trọn vẹn cả 4 nhóm: Hợp lệ, Không hợp lệ, Biên và Phân quyền RBAC cho cả tầng giao diện Client và API Server.
2. **Bảo mật và Phân quyền:** Cơ chế RBAC 4 vai trò được bảo vệ vững chắc ở tầng Application Layer (ASP.NET Core Web API), đảm bảo ngay cả khi người dùng cố tình gửi request trực tiếp qua Postman hay DevTools mà không qua UI thì hệ thống vẫn chặn triệt để bằng mã `401` và `403`.
3. **Tính toàn vẹn dữ liệu:** Báo cáo doanh thu đã được đối chiếu chặt chẽ với CSDL PostgreSQL, loại bỏ hoàn toàn các đơn hủy (`Cancelled`), bảo đảm tính chính xác tuyệt đối của số liệu tài chính.
