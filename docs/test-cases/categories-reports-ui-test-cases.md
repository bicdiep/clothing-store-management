# BẢNG TEST CASE MODULE DANH MỤC, THỐNG KÊ VÀ GIAO DIỆN (CATEGORIES, REPORTS & UI) [Task K9]

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) - Đồ án giữa kỳ
- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – Catstume
- **Người kiểm thử**: **Nguyễn Đình Trung Kiên**
- **Người phụ trách module**: **Dương Thị Bích Diệp**
- **Nhóm tính năng**: Danh mục (D3), thống kê (D4), dashboard (D5), giao diện chung và điều hướng (D1-D2)
- **Mã công việc**: **Task K9 - Kiểm thử chéo module của Diệp**
- **Môi trường thử nghiệm**:
  - Hệ điều hành: Windows 11
  - Framework: C# .NET 8, WinUI 3 (Windows App SDK 1.6)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server)
  - Bộ dữ liệu kiểm thử: `catstume/catstume/database/seed.sql`

> Đối chiếu code hiện tại: menu **Danh mục** mở trang quản lý CRUD `CategoriesPage`; menu **Thống kê** mở `ReportsPage`; **Cửa hàng** mở `HomePage` (trang mua sắm). KPI/báo cáo hiện có nằm trong `ReportsPage`; không thấy dashboard phân tích độc lập ở `HomePage`. Test REP-014 giữ yêu cầu D5 trong kế hoạch để xác nhận và ghi nhận thiếu sót nếu chạy app đúng như code hiện tại.

---

## 1. Mục tiêu và Tiêu chí kiểm thử

Dựa trên phiếu giao việc **Task K9** và các tính năng **D1-D5** của Diệp:
1. **Kiểm tra quản lý danh mục (D3)**: Tạo, sửa, tìm kiếm danh mục; chặn tên trùng, tên rỗng và chặn xóa danh mục đang được sản phẩm sử dụng.
2. **Kiểm tra thống kê (D4)**: Đối chiếu doanh thu ngày/tháng, top sản phẩm bán chạy và số đơn theo trạng thái với dữ liệu PostgreSQL; đơn hủy không được tính vào doanh thu và top bán chạy.
3. **Đối chiếu yêu cầu Dashboard (D5)**: Xác định luồng giao diện hiện có; kiểm tra KPI, top sản phẩm, tồn thấp và biểu đồ trên đúng trang, ghi nhận nếu Dashboard yêu cầu trong kế hoạch chưa có trong ứng dụng.
4. **Kiểm tra giao diện dùng chung và điều hướng (D1-D2)**: Điều hướng đúng trang, thông báo và xác nhận rõ ràng, trạng thái tải/không có dữ liệu dễ hiểu, giao diện không bị cắt hoặc chồng lấn.
5. **Kiểm thử hồi quy**: Sau khi sửa lỗi, chạy lại test case lỗi và các luồng liên quan; ghi Issue cho lỗi tìm thấy và báo Thư các tiêu chí còn thiếu.

## 2. Tổng hợp kết quả kiểm thử (Test Summary Dashboard)

| Tổng số Test Cases | Pass | Fail | Blocked | Tỷ lệ Đạt (Pass Rate) | Đánh giá |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **36** | **0** | **0** | **0** | **Chưa chạy** | **CHƯA THỰC HIỆN** |

> Tất cả test case bắt đầu ở trạng thái **NOT RUN**. Chỉ cập nhật bảng tổng hợp sau khi kiểm thử thực tế. Dùng database test có thể khôi phục; không xóa/sửa dữ liệu trên database dùng chung khi chưa được nhóm đồng ý.

## 3. Danh mục Test Cases chi tiết

### Nhóm 1: Quản lý Danh mục (Category Management - D3)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **CAT-001** | [Navigation] Mở trang Quản lý Danh mục | Ứng dụng kết nối được DB | Không có | 1. Chọn mục **Danh mục** ở sidebar.<br>2. Quan sát tiêu đề, ô tìm kiếm, nút Làm mới/Thêm danh mục và danh sách. | `CategoriesPage` mở được; thấy tiêu đề **Quản lý Danh mục**, ô tìm kiếm, hai nút thao tác và danh sách/tổng số danh mục; không có lỗi tải. |  | **NOT RUN** |
| **CAT-002** | [Happy Path] Thêm danh mục hợp lệ | Tên danh mục chưa tồn tại | Tên: `K9 - Phụ kiện` (2-100 ký tự)<br>Mô tả: `Phụ kiện thời trang` | 1. Bấm **Thêm danh mục**.<br>2. Nhập tên và mô tả trong hộp thoại **Thêm danh mục mới**.<br>3. Bấm **Lưu danh mục**.<br>4. Đóng thông báo thành công và tìm lại danh mục. | Hộp thoại đóng sau khi lưu; có thông báo thành công; danh sách được tải lại theo nội dung ô tìm kiếm hiện tại và có danh mục mới đúng một lần. |  | **NOT RUN** |
| **CAT-003** | [Validation] Chặn tên danh mục trùng | Đã có danh mục `Áo thun` | Tên: `Áo thun`<br>Lặp lại với: ` áo thun ` hoặc khác kiểu chữ | 1. Mở form thêm danh mục.<br>2. Nhập tên trùng.<br>3. Bấm Lưu.<br>4. Lặp lại với khoảng trắng/chữ hoa-thường khác. | Không tạo danh mục trùng; báo lỗi rõ ràng; dữ liệu cũ không đổi. |  | **NOT RUN** |
| **CAT-004** | [Validation] Kiểm tra tên bắt buộc và độ dài | Đang ở hộp thoại thêm danh mục | Tên: rỗng; chỉ khoảng trắng; 1 ký tự; 101 ký tự | 1. Thử từng giá trị tên trong hộp thoại **Thêm danh mục mới**.<br>2. Bấm **Lưu danh mục** sau mỗi giá trị. | Tên rỗng/khoảng trắng bị báo bắt buộc; tên dưới 2 hoặc trên 100 ký tự bị báo độ dài; hộp thoại vẫn mở và không có bản ghi nào được lưu. |  | **NOT RUN** |
| **CAT-005** | [Update] Sửa tên và mô tả danh mục | Có danh mục chưa được sản phẩm sử dụng, ví dụ `K9 - Phụ kiện` | Tên/mô tả mới hợp lệ | 1. Mở sửa danh mục.<br>2. Đổi tên và mô tả.<br>3. Bấm Lưu.<br>4. Tải lại danh sách. | Thay đổi được lưu và còn đúng sau khi tải lại; không tạo bản ghi thứ hai. |  | **NOT RUN** |
| **CAT-006** | [Validation] Sửa danh mục thành tên đã tồn tại | Có hai danh mục khác nhau | Đổi tên danh mục A thành tên danh mục B | 1. Mở sửa danh mục A.<br>2. Nhập tên danh mục B.<br>3. Bấm Lưu. | Hệ thống từ chối tên trùng; tên và dữ liệu ban đầu của A được giữ nguyên. |  | **NOT RUN** |
| **CAT-007** | [Delete] Hủy xác nhận xóa danh mục chưa có sản phẩm | Có danh mục không được sản phẩm nào tham chiếu | Danh mục kiểm thử | 1. Bấm nút **Xóa** trên thẻ danh mục.<br>2. Trong hộp thoại **Xác nhận xóa danh mục**, bấm **Hủy bỏ**.<br>3. Tìm lại danh mục. | Hộp thoại đóng; danh mục vẫn còn nguyên trong DB và danh sách. |  | **NOT RUN** |
| **CAT-008** | [Delete] Xóa danh mục chưa có sản phẩm | Có danh mục không được sản phẩm nào tham chiếu | Danh mục kiểm thử | 1. Bấm nút **Xóa** trên thẻ danh mục.<br>2. Bấm **Xóa vĩnh viễn** trong hộp thoại xác nhận.<br>3. Tìm lại danh mục. | Danh mục bị xóa; có thông báo thành công; danh sách được tải lại theo từ khóa hiện tại. |  | **NOT RUN** |
| **CAT-009** | [Business Rule] Chặn xóa danh mục đang có sản phẩm | Có danh mục được ít nhất một sản phẩm sử dụng | Danh mục có ProductCount lớn hơn 0 | 1. Bấm **Xóa** trên thẻ danh mục có sản phẩm.<br>2. Quan sát thông báo và danh sách. | Hiện lỗi **Chặn thao tác xóa** nêu số sản phẩm liên kết; không hiện hộp thoại xác nhận; danh mục và sản phẩm vẫn còn nguyên. |  | **NOT RUN** |
| **CAT-010** | [Search] Tìm danh mục theo tên và mô tả | Có nhiều danh mục; có mô tả dễ nhận biết | Từ khóa là một phần tên; sau đó một từ trong mô tả | 1. Nhập từ khóa tên vào ô tìm kiếm.<br>2. Ghi nhận kết quả.<br>3. Thử từ khóa trong mô tả. | Chỉ hiển thị danh mục khớp từ khóa tên hoặc mô tả; không hiện kết quả không liên quan. |  | **NOT RUN** |
| **CAT-011** | [Search] Tìm kiếm không có kết quả và khôi phục danh sách | Danh sách có dữ liệu | Từ khóa: `xyzxyz-khong-ton-tai` | 1. Nhập từ khóa không tồn tại.<br>2. Quan sát trạng thái rỗng.<br>3. Xóa từ khóa. | Hiển thị thông báo không tìm thấy; xóa từ khóa sẽ tải lại danh sách. |  | **NOT RUN** |
| **CAT-012** | [Refresh] Làm mới danh sách và giữ từ khóa tìm kiếm | Có dữ liệu danh mục; có thể cập nhật một bản ghi trong DB test | Từ khóa: một phần tên danh mục có thật | 1. Nhập từ khóa vào ô **Tìm kiếm tên danh mục...**.<br>2. Bấm **Làm mới**.<br>3. Đối chiếu kết quả và dòng tổng số. | Danh sách được truy vấn lại bằng đúng từ khóa hiện tại; số kết quả và nội dung khớp DB; không nhân đôi thẻ. |  | **NOT RUN** |
| **CAT-013** | [Update] Đổi trạng thái hoạt động của danh mục | Có danh mục bất kỳ | Trạng thái hiện tại và trạng thái ngược lại | 1. Bấm **Sửa** trên thẻ danh mục.<br>2. Đổi công tắc **Trạng thái kinh doanh** (Đang kinh doanh/Ngừng kinh doanh).<br>3. Bấm **Cập nhật**.<br>4. Mở sửa lại hoặc tải lại danh sách. | Có thông báo cập nhật; trạng thái được lưu và thẻ hiển thị đúng nhãn **Đang bán/Ngừng bán** sau khi tải lại. |  | **NOT RUN** |
| **CAT-014** | [Update] Lưu lại danh mục mà không đổi tên | Có danh mục hiện hữu | Giữ nguyên tên; cập nhật mô tả hoặc giữ nguyên toàn bộ | 1. Bấm **Sửa**.<br>2. Giữ nguyên tên đang có.<br>3. Bấm **Cập nhật**. | Không báo tên trùng với chính nó; cập nhật thành công và không tạo bản ghi mới. |  | **NOT RUN** |

### Nhóm 2: Thống kê và Đối chiếu Dashboard (Reports & D4-D5)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **REP-001** | [Navigation] Mở trang Thống kê | DB có seed data | Không có | 1. Chọn mục **Thống kê** ở sidebar.<br>2. Chờ tải dữ liệu hoàn tất. | `ReportsPage` mở được; vòng tải kết thúc; thấy bốn KPI, nút Làm mới, chọn Theo ngày/Theo tháng, doanh thu, top 5 sản phẩm, thống kê trạng thái đơn và phương thức thanh toán. |  | **NOT RUN** |
| **REP-002** | [KPI] Doanh thu hoàn thành và tạm tính | Có đơn `Completed`, đơn đang xử lý và đơn `Cancelled` | Tổng `total_amount` theo từng nhóm trạng thái trong DB | 1. Tính tổng đơn `Completed`.<br>2. Tính tổng mọi đơn trừ `Cancelled`.<br>3. So với KPI doanh thu và dòng tạm tính. | KPI doanh thu khớp tổng đơn `Completed`; tạm tính khớp tổng đơn không hủy; đơn hủy không được tính. |  | **NOT RUN** |
| **REP-003** | [KPI] Tổng đơn và phân nhóm trạng thái | DB có đơn ở các trạng thái | Số đơn `Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled` | 1. Đếm tổng số đơn.<br>2. Đếm hoàn thành, đang xử lý và đã hủy.<br>3. So với KPI. | Tổng số và từng nhóm khớp DB; các nhóm cộng lại bằng tổng số đơn. |  | **NOT RUN** |
| **REP-004** | [KPI] Tổng khách hàng hoạt động | DB có khách đang hoạt động và ngưng hoạt động | `customers.is_active` | 1. Đếm khách `is_active = TRUE` trong DB.<br>2. So với KPI khách hàng. | KPI chỉ tính khách đang hoạt động và khớp số đếm DB. |  | **NOT RUN** |
| **REP-005** | [KPI] Số biến thể tồn kho thấp | Có biến thể tồn kho nhỏ hơn, bằng và lớn hơn ngưỡng 5 | Các giá trị tồn kho quanh ngưỡng: 4, 5, 6 | 1. Đếm biến thể có `stock_qty <= 5`.<br>2. So với KPI tồn thấp. | KPI khớp số biến thể có tồn kho `<= 5`; biến thể tồn 4 và 5 được tính, tồn 6 không tính. |  | **NOT RUN** |
| **REP-006** | [Revenue] Doanh thu theo ngày | DB có đơn không hủy và đơn hủy ở nhiều ngày | Ngày đặt đơn, trạng thái, tổng tiền trong DB | 1. Chọn **Theo ngày**.<br>2. Đối chiếu các dòng ngày hiển thị với DB. | Hiển thị tối đa 15 ngày gần nhất có đơn không hủy, theo thứ tự ngày mới đến cũ; tổng tiền và số đơn mỗi ngày khớp DB; đơn `Cancelled` không được tính. |  | **NOT RUN** |
| **REP-007** | [Revenue] Doanh thu theo tháng | DB có đơn không hủy ở nhiều tháng | Tháng đặt đơn, trạng thái, tổng tiền trong DB | 1. Chọn **Theo tháng**.<br>2. Đối chiếu các dòng tháng hiển thị với DB. | Hiển thị tối đa 12 tháng gần nhất có đơn không hủy, theo thứ tự mới đến cũ; tổng tiền và số đơn từng tháng khớp DB; đơn hủy bị loại. |  | **NOT RUN** |
| **REP-008** | [Revenue] Chuyển qua lại giữa ngày và tháng | Đang ở trang Thống kê | Không có | 1. Chọn Theo tháng.<br>2. Chọn Theo ngày.<br>3. Quan sát danh sách và trạng thái nút. | Dữ liệu hiển thị đúng chế độ; nút đang chọn dễ nhận biết; không nhân đôi kết quả sau nhiều lần chuyển. |  | **NOT RUN** |
| **REP-009** | [Top Products] Top 5 sản phẩm bán chạy | DB có order items thuộc đơn thường và đơn hủy | Tổng số lượng và doanh thu theo sản phẩm từ đơn không hủy | 1. Tự tổng hợp số lượng và doanh thu theo sản phẩm từ đơn không hủy.<br>2. So sánh top sản phẩm trên giao diện. | Hiển thị tối đa 5 sản phẩm; xếp theo số lượng giảm dần, nếu bằng nhau thì doanh thu giảm dần; số lượng/doanh thu khớp DB; đơn hủy bị loại. |  | **NOT RUN** |
| **REP-010** | [Order Status] Thống kê đủ 5 trạng thái | DB có đơn ở một số hoặc tất cả trạng thái | `Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled` | 1. Đếm số đơn và tổng tiền theo từng trạng thái.<br>2. So sánh với báo cáo. | Hiển thị đủ 5 trạng thái; số đơn và tổng tiền từng trạng thái khớp DB; trạng thái không có đơn hiển thị 0. |  | **NOT RUN** |
| **REP-011** | [Refresh] Làm mới toàn bộ báo cáo sau khi DB thay đổi | Có thể thay đổi dữ liệu an toàn trên DB test | Một thay đổi kiểm thử có thể hoàn tác, ví dụ trạng thái đơn | 1. Ghi nhận KPI và một báo cáo chi tiết.<br>2. Thay đổi dữ liệu trên DB test.<br>3. Bấm **Làm mới** trên trang Thống kê. | Tải lại KPI, doanh thu, top sản phẩm, trạng thái đơn và phương thức thanh toán; số liệu mới khớp DB, không cần khởi động lại app. |  | **NOT RUN** |
| **REP-012** | [Empty State] Thống kê trên DB chưa có dữ liệu | Dùng DB test trống hoặc snapshot không có dữ liệu phù hợp | Không có đơn, khách, hoặc sản phẩm | 1. Mở trang Thống kê.<br>2. Quan sát KPI, doanh thu, top sản phẩm, trạng thái và phương thức thanh toán. | Không crash; KPI hiển thị 0; doanh thu/top/phương thức thanh toán hiện trạng thái rỗng; khu vực trạng thái đơn vẫn hiển thị đủ 5 trạng thái với 0 đơn và 0 đ. |  | **NOT RUN** |
| **REP-013** | [Payment Method] Thống kê theo phương thức thanh toán | DB có đơn theo nhiều phương thức và có đơn hủy | `Cash`, `Transfer`, `Card`; số đơn và tổng tiền mỗi loại | 1. Đếm số đơn và tổng `total_amount` theo phương thức, loại đơn `Cancelled`.<br>2. So với khu vực Phương thức thanh toán. | Nhãn hiển thị lần lượt Tiền mặt/Chuyển khoản/Thẻ-POS; số đơn và tổng tiền khớp DB; đơn hủy bị loại; thứ tự tổng tiền giảm dần. |  | **NOT RUN** |
| **REP-014** | [Requirement Gap] Kiểm tra Dashboard D5 theo kế hoạch giữa kỳ | Ứng dụng chạy được; DB có seed data | Kế hoạch D5 yêu cầu KPI, top bán chạy, sắp hết hàng và biểu đồ trên Dashboard | 1. Chọn **Cửa hàng** trên sidebar để mở trang hiện được gán là trang Home.<br>2. Kiểm tra có dashboard quản trị với KPI, top bán chạy, sắp hết hàng và biểu đồ hay không.<br>3. Chọn **Thống kê** để xác định các báo cáo/KPI hiện có nằm ở trang nào. | Đối chiếu đúng yêu cầu D5. Theo code hiện tại, `HomePage` là storefront; KPI và báo cáo nằm trong `ReportsPage`. Nếu không có dashboard riêng đáp ứng D5, ghi nhận thiếu chức năng và báo Thư, không đánh dấu PASS chỉ vì trang Thống kê có KPI. |  | **NOT RUN** |
| **REP-015** | [Error Handling] Lỗi tải thống kê khi DB mất kết nối | Chỉ dùng môi trường test; có thể ngắt và khôi phục DB có kiểm soát | DB ngắt kết nối rồi hoạt động lại | 1. Ngắt DB test có kiểm soát.<br>2. Mở/làm mới Thống kê.<br>3. Quan sát KPI, lỗi trong từng khu vực và vòng tải.<br>4. Khôi phục DB và bấm **Làm mới**. | Ứng dụng không crash; KPI về 0 theo xử lý hiện tại; các khu vực báo cáo hiển thị thông báo lỗi tải; vòng tải kết thúc; sau khi DB phục hồi, làm mới tải lại được dữ liệu. |  | **NOT RUN** |

### Nhóm 3: Giao diện dùng chung và Điều hướng (Shared UI & Navigation - D1, D2)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **UI-001** | [Navigation] Điều hướng tới đúng trang theo menu | Ứng dụng đang mở | Các mục sidebar: Danh mục, Thống kê, Cửa hàng, Bộ sưu tập | 1. Bấm **Danh mục**.<br>2. Bấm **Thống kê**.<br>3. Bấm **Cửa hàng**.<br>4. Bấm **Bộ sưu tập**.<br>5. Quan sát nội dung và trạng thái nút đang chọn sau mỗi lần bấm. | Danh mục mở `CategoriesPage`; Thống kê mở `ReportsPage`; Cửa hàng mở `HomePage`; Bộ sưu tập mở `CategoryPage`; nút menu tương ứng được đánh dấu active. |  | **NOT RUN** |
| **UI-002** | [Validation] Lỗi nhập danh mục hiển thị ngay trong hộp thoại | Đang mở hộp thoại thêm hoặc sửa danh mục | Tên rỗng, ngắn hơn 2 ký tự hoặc trùng danh mục khác | 1. Nhập một giá trị không hợp lệ.<br>2. Bấm **Lưu danh mục** hoặc **Cập nhật**.<br>3. Quan sát nội dung hộp thoại. | Hộp thoại không đóng; thông báo lỗi hiện bên trong form; DB không thay đổi; có thể sửa giá trị và lưu lại. |  | **NOT RUN** |
| **UI-003** | [Confirmation] Hộp thoại xác nhận xóa danh mục | Có danh mục chưa được sản phẩm sử dụng | Danh mục kiểm thử | 1. Bấm Xóa.<br>2. Chọn Hủy.<br>3. Mở lại và xác nhận xóa. | Hủy không làm thay đổi DB; chỉ xóa khi xác nhận; tiêu đề/nút xác nhận dễ hiểu. |  | **NOT RUN** |
| **UI-004** | [Feedback] Phản hồi thành công và lỗi theo đúng thao tác | Có thể thực hiện một thao tác hợp lệ và một thao tác sai | Tạo danh mục hợp lệ; sau đó thử tên trùng | 1. Lưu danh mục hợp lệ và đóng thông báo thành công.<br>2. Thử lưu danh mục trùng.<br>3. Quan sát lỗi trong hộp thoại thêm danh mục. | Lưu hợp lệ có thông báo thành công; lỗi tên trùng hiện inline trong hộp thoại, hộp thoại vẫn mở; không phát sinh hộp thoại lỗi thứ hai hoặc lưu trùng dữ liệu. |  | **NOT RUN** |
| **UI-005** | [Layout] Kiểm tra khả năng đọc và bố cục các trang Diệp phụ trách | Độ phân giải màn hình thông dụng; DB có dữ liệu và chuỗi dài | Thẻ danh mục, số tiền, tên sản phẩm/tên trạng thái dài | 1. Mở **Danh mục** và **Thống kê**.<br>2. Kiểm tra tiêu đề, thẻ, nút, báo cáo và nội dung dài.<br>3. Thử cuộn trang. | Chữ/nút không bị cắt hoặc chồng; vùng cuộn hoạt động; tên/mô tả dài được xử lý theo thiết kế; màu chữ dễ đọc. |  | **NOT RUN** |
| **UI-006** | [Loading] Trạng thái tải khi làm mới báo cáo | DB phản hồi bình thường | Bấm Làm mới liên tiếp vài lần | 1. Mở Thống kê.<br>2. Bấm Làm mới nhiều lần.<br>3. Quan sát vòng tải và nội dung. | Giao diện không treo; trạng thái tải có phản hồi; không xuất hiện thông báo chồng hoặc nội dung bị nhân đôi. |  | **NOT RUN** |
| **UI-007** | [KPI Navigation] Mở module tương ứng từ thẻ KPI | Đang ở trang Thống kê | Thẻ Tổng đơn, Khách hàng, Tồn thấp | 1. Bấm thẻ KPI **Tổng đơn**.<br>2. Quay lại Thống kê.<br>3. Bấm KPI **Khách hàng**.<br>4. Quay lại và bấm KPI **Tồn thấp**. | Lần lượt điều hướng tới Đơn hàng, Khách hàng và Tồn kho; không áp dụng kiểm tra click cho KPI Doanh thu vì thẻ này không có handler điều hướng trong code hiện tại. |  | **NOT RUN** |

## 4. Kết luận và Đánh giá phục vụ Báo cáo giữa kỳ

1. **Về quản lý Danh mục (D3)**:
   - Các test case bao phủ thêm, sửa, tìm kiếm, kiểm tra tên trùng/rỗng và quy tắc không xóa danh mục đang có sản phẩm.
2. **Về Thống kê và Dashboard (D4-D5)**:
   - Đối chiếu doanh thu ngày/tháng, top sản phẩm, trạng thái đơn và KPI với dữ liệu thực tế trong DB; kiểm tra cả trạng thái rỗng và lỗi kết nối.
3. **Về giao diện và điều hướng (D1-D2)**:
   - Kiểm tra menu, trạng thái tải, thông báo, hộp thoại xác nhận và bố cục các trang thuộc phạm vi Diệp.
4. **Kết quả thực thi**:
   - Có **36 Test Cases** trong phiếu kiểm thử. Tất cả đang ở trạng thái **NOT RUN**; chưa thể kết luận đạt/chưa đạt trước khi chạy trên môi trường kiểm thử.
   - Khi phát hiện lỗi, tạo Issue riêng có bước tái hiện, gán cho Diệp; sau khi sửa cần chạy lại test lỗi và các test hồi quy liên quan, rồi gửi danh sách mục còn thiếu cho Thư.
