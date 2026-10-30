# BÁO CÁO KIỂM THỬ HỒI QUY

- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – Catstume
- **Người kiểm thử**: Nguyễn Đình Trung Kiên
- **Ngày kiểm thử**: 24/10/2026
- **Môi trường**: Windows 11, .NET 8, WinUI 3, PostgreSQL test database.
- **Cách kiểm thử**: Chạy hồi quy theo điều kiện tiên quyết, dữ liệu đầu vào và bước thực hiện trong từng bộ test case; đối chiếu kết quả thực tế với mong đợi và dữ liệu database.

## Tổng hợp

| Lần chạy | Tổng test case | PASS | FAIL | Bị chặn | Tỷ lệ đạt |
|---|---:|---:|---:|---:|---:|
| Ban đầu (24/10/2026) | 110 | 108 | 2 | 0 | 98.18% |
| Chạy lại sau sửa lỗi | 110 | 110 | 0 | 0 | 100% |

Sau khi CAT-002 và CAT-003 được sửa, người kiểm thử đã chạy lại toàn bộ 110 test case hồi quy và tất cả đều đạt. Bảng kết quả theo từng ca bên dưới lưu kết quả của lần chạy ban đầu; tổng hợp lần chạy lại được ghi riêng ở trên và cuối báo cáo.

## Danh sách test case theo nhóm

### BẢNG TEST CASE MODULE SẢN PHẨM VÀ TỒN KHO (PRODUCT & INVENTORY MODULE) [Task K8]

| Mã test case | Tên test case | Kết quả lần chạy ban đầu |
|---|---|:---:|
| **SP-001** | [Happy Path] Thêm sản phẩm hợp lệ | **PASS** |
| **SP-002** | [Validation] Tên sản phẩm rỗng | **PASS** |
| **SP-003** | [Boundary] Tên sản phẩm quá dài | **PASS** |
| **SP-004** | [Validation] Giá âm | **PASS** |
| **SP-005** | [Validation] Giá bằng 0 | **PASS** |
| **SP-006** | [Validation] Chưa chọn danh mục | **PASS** |
| **SP-007** | [Update] Sửa giá hợp lệ | **PASS** |
| **SP-008** | [Business Rule] Ngưng bán sản phẩm đã có đơn hàng | **PASS** |
| **SP-009** | [Happy Path] Thêm biến thể hợp lệ | **PASS** |
| **SP-010** | [Validation] Trùng size và màu | **PASS** |
| **SP-011** | [Validation] Tồn kho âm khi thêm biến thể | **PASS** |
| **SP-012** | [Data Integrity] Tồn kho riêng từng biến thể | **PASS** |
| **SP-013** | [Search] Tìm theo tên | **PASS** |
| **SP-014** | [Filter] Lọc kết hợp nhiều điều kiện | **PASS** |
| **SP-015** | [Search] Tìm kiếm không có kết quả | **PASS** |
| **TK-001** | [Happy Path] Nhập hàng hợp lệ | **PASS** |
| **TK-002** | [Validation] Số lượng bằng 0 hoặc âm | **PASS** |
| **TK-003** | [Adjustment] Điều chỉnh giảm hợp lệ | **PASS** |
| **TK-004** | [Alert] Biến thể dưới ngưỡng | **PASS** |
| **TK-005** | [Boundary] Biến thể bằng đúng ngưỡng | **PASS** |
| **TK-006** | [Alert] Đổi ngưỡng cảnh báo | **PASS** |

### BẢNG TEST CASE MODULE ĐƠN HÀNG (ORDERS MODULE) [Task T8]

| Mã test case | Tên test case | Kết quả hồi quy |
|---|---|:---:|
| **TC-ORD-01** | [Happy Path] Tạo đơn hàng hợp lệ 1 sản phẩm | **PASS** |
| **TC-ORD-02** | [Happy Path] Tạo đơn nhiều dòng sản phẩm khác nhau | **PASS** |
| **TC-ORD-03** | [Happy Path] Tạo đơn cho khách vãng lai (không chọn khách) | **PASS** |
| **TC-ORD-04** | [Validation] Chặn đặt hàng vượt quá số lượng tồn kho khả dụng | **PASS** |
| **TC-ORD-05** | [Validation] Chặn thêm biến thể đã hết hàng (`stock_qty = 0`) | **PASS** |
| **TC-ORD-06** | [Validation] Chặn tạo đơn hàng khi giỏ rỗng | **PASS** |
| **TC-ORD-07** | [Validation] Chặn nhập số lượng bằng 0 hoặc số âm | **PASS** |
| **TC-ORD-08** | [Search] Tìm kiếm khách hàng không tồn tại | **PASS** |
| **TC-ORD-09** | [Validation] Chặn khách hàng đang ngưng hoạt động (`is_active = FALSE`) | **PASS** |
| **TC-ORD-10** | [Security / Business Rule] Tính lại tổng tiền tại Server/Service | **PASS** |
| **TC-ORD-11** | [Transition] Chuyển trạng thái: Chờ xác nhận $\rightarrow$ Đã xác nhận | **PASS** |
| **TC-ORD-12** | [Transition] Chuyển trạng thái: Đã xác nhận $\rightarrow$ Đang giao | **PASS** |
| **TC-ORD-13** | [Transition] Chuyển trạng thái: Đang giao $\rightarrow$ Hoàn thành | **PASS** |
| **TC-ORD-14** | [Validation] Chặn chuyển sai quy tắc (Từ `Pending` nhảy cóc sang `Completed`) | **PASS** |
| **TC-ORD-15** | [Validation] Chặn can thiệp/đổi trạng thái đơn đã `Completed` | **PASS** |
| **TC-ORD-16** | [Cancellation] Hủy đơn hàng đang `Pending` & hoàn lại tồn kho | **PASS** |
| **TC-ORD-17** | [Cancellation] Hủy đơn hàng đang `Confirmed` & kiểm tra transaction | **PASS** |
| **TC-ORD-18** | [Validation] Chặn hủy đơn hàng đã ở trạng thái `Completed` | **PASS** |
| **TC-ORD-19** | [Validation] Chặn hủy lặp lại đơn hàng đã ở trạng thái `Cancelled` | **PASS** |
| **TC-ORD-20** | [Filter] Lọc danh sách đơn theo từng Tab trạng thái | **PASS** |
| **TC-ORD-21** | [Search] Tìm kiếm đơn hàng theo tên khách hàng | **PASS** |
| **TC-ORD-22** | [Search] Tìm kiếm đơn hàng theo số điện thoại khách hàng | **PASS** |
| **TC-ORD-23** | [Filter] Lọc đơn hàng theo khoảng ngày cụ thể (Bao gồm mốc 23:59:59) | **PASS** |
| **TC-ORD-24** | [Filter] Sử dụng các nút chọn nhanh khoảng ngày (Presets) | **PASS** |
| **TC-ORD-25** | [Filter] Nút "Xóa lọc ngày" tự động hiển thị và khôi phục bộ lọc | **PASS** |
| **TC-ORD-26** | [View Detail] Xem chi tiết đơn hàng (Modal Dialog / Panel) | **PASS** |

### BẢNG TEST CASE MODULE KHÁCH HÀNG & DATABASE [Task U7]

| Mã test case | Tên test case | Kết quả hồi quy |
|---|---|:---:|
| **TC-CUS-01** | [Happy Path] Thêm khách hàng mới đầy đủ thông tin | **PASS** |
| **TC-CUS-02** | [Happy Path] Thêm khách hàng chỉ nhập thông tin bắt buộc (Họ tên + SĐT) | **PASS** |
| **TC-CUS-03** | [Validation] Chặn thêm khi Họ tên rỗng | **PASS** |
| **TC-CUS-04** | [Validation] Chặn thêm khi Họ tên quá 100 ký tự | **PASS** |
| **TC-CUS-05** | [Validation] Chặn thêm khi SĐT rỗng | **PASS** |
| **TC-CUS-06** | [Validation] Chặn thêm khi SĐT sai định dạng (không bắt đầu bằng 0 hoặc không đủ 10 số) | **PASS** |
| **TC-CUS-07** | [Validation] Chặn thêm khi Email sai định dạng | **PASS** |
| **TC-CUS-08** | [Validation] Chặn thêm khi Địa chỉ quá 300 ký tự | **PASS** |
| **TC-CUS-09** | [Happy Path] Sửa thông tin hợp lệ (Email và Địa chỉ) | **PASS** |
| **TC-CUS-10** | [Happy Path] Sửa SĐT sang SĐT chưa tồn tại | **PASS** |
| **TC-CUS-11** | [Validation] Chặn sửa khi Họ tên bị xóa trắng | **PASS** |
| **TC-CUS-12** | [Validation] Chặn sửa khi Email quá 100 ký tự | **PASS** |
| **TC-CUS-13** | [Normalization] Chuẩn hóa SĐT có dấu cách / dấu gạch trước khi kiểm tra | **PASS** |
| **TC-CUS-14** | [Happy Path] Xóa khách hàng chưa có đơn hàng nào (Hard Delete) | **PASS** |
| **TC-CUS-15** | [Foreign Key] Xóa mềm khách hàng đã có đơn hàng (Soft Delete → Deactivate) | **PASS** |
| **TC-CUS-16** | [Foreign Key / DB Integrity] DB từ chối xóa cứng khi FK đang bị tham chiếu (kiểm tra tầng DB trực tiếp) | **PASS** |
| **TC-CUS-17** | [UI Guard] Nút Xóa không hoạt động khi chưa chọn khách hàng | **PASS** |
| **TC-CUS-18** | [Happy Path] Tìm kiếm theo tên (không phân biệt hoa thường – ILIKE) | **PASS** |
| **TC-CUS-19** | [Happy Path] Tìm kiếm theo SĐT (đầy đủ và tìm một phần) | **PASS** |
| **TC-CUS-20** | [Happy Path] Tìm kiếm theo mã khách hàng (gõ số nguyên) | **PASS** |
| **TC-CUS-21** | [Edge Case] Tìm kiếm từ khóa hoàn toàn không tồn tại | **PASS** |
| **TC-CUS-22** | [Edge Case] Tìm kiếm từ khóa rỗng (hiển thị toàn bộ danh sách) | **PASS** |
| **TC-DB-23** | [DB Unique] Chặn thêm khách hàng với SĐT đã tồn tại trong DB | **PASS** |
| **TC-DB-24** | [DB Unique] Chặn sửa SĐT sang SĐT đã thuộc về khách hàng khác | **PASS** |
| **TC-DB-25** | [DB CHECK] Ràng buộc CHECK SĐT phải là ký tự số (kiểm tra tầng DB trực tiếp) | **PASS** |
| **TC-DB-26** | [DB CHECK] Ràng buộc CHECK Họ tên không được toàn khoảng trắng (kiểm tra tầng DB trực tiếp) | **PASS** |
| **TC-DB-27** | [FK Integrity] Đơn hàng của khách bị ngưng vẫn toàn vẹn sau khi xóa mềm | **PASS** |
| **TC-DB-28** | [Rollback / Data Integrity] Không có dữ liệu rác khi Insert thất bại giữa chừng | **PASS** |

### BẢNG TEST CASE MODULE DANH MỤC, THỐNG KÊ VÀ GIAO DIỆN (CATEGORIES, REPORTS & UI) [Task K9]

| Mã test case | Tên test case | Kết quả hồi quy |
|---|---|:---:|
| **CAT-001** | [Navigation] Mở trang Quản lý Danh mục | **PASS** |
| **CAT-002** | [Happy Path] Thêm danh mục hợp lệ | **FAIL** |
| **CAT-003** | [Validation] Chặn tên danh mục trùng | **FAIL** |
| **CAT-004** | [Validation] Kiểm tra tên bắt buộc và độ dài | **PASS** |
| **CAT-005** | [Update] Sửa tên và mô tả danh mục | **PASS** |
| **CAT-006** | [Validation] Sửa danh mục thành tên đã tồn tại | **PASS** |
| **CAT-007** | [Delete] Hủy xác nhận xóa danh mục chưa có sản phẩm | **PASS** |
| **CAT-008** | [Delete] Xóa danh mục chưa có sản phẩm | **PASS** |
| **CAT-009** | [Business Rule] Chặn xóa danh mục đang có sản phẩm | **PASS** |
| **CAT-010** | [Search] Tìm danh mục theo tên và mô tả | **PASS** |
| **CAT-011** | [Search] Tìm kiếm không có kết quả và khôi phục danh sách | **PASS** |
| **CAT-012** | [Refresh] Làm mới danh sách và giữ từ khóa tìm kiếm | **PASS** |
| **CAT-013** | [Update] Đổi trạng thái hoạt động của danh mục | **PASS** |
| **CAT-014** | [Update] Lưu lại danh mục mà không đổi tên | **PASS** |
| **REP-001** | [Navigation] Mở trang Thống kê | **PASS** |
| **REP-002** | [KPI] Doanh thu hoàn thành và tạm tính | **PASS** |
| **REP-003** | [KPI] Tổng đơn và phân nhóm trạng thái | **PASS** |
| **REP-004** | [KPI] Tổng khách hàng hoạt động | **PASS** |
| **REP-005** | [KPI] Số biến thể tồn kho thấp | **PASS** |
| **REP-006** | [Revenue] Doanh thu theo ngày | **PASS** |
| **REP-007** | [Revenue] Doanh thu theo tháng | **PASS** |
| **REP-008** | [Revenue] Chuyển qua lại giữa ngày và tháng | **PASS** |
| **REP-009** | [Top Products] Top 5 sản phẩm bán chạy | **PASS** |
| **REP-010** | [Order Status] Thống kê đủ 5 trạng thái | **PASS** |
| **REP-011** | [Refresh] Làm mới toàn bộ báo cáo sau khi DB thay đổi | **PASS** |
| **REP-012** | [Empty State] Thống kê trên DB chưa có dữ liệu | **PASS** |
| **REP-013** | [Payment Method] Thống kê theo phương thức thanh toán | **PASS** |
| **REP-015** | [Error Handling] Lỗi tải thống kê khi DB mất kết nối | **PASS** |
| **UI-001** | [Navigation] Điều hướng tới đúng trang theo menu | **PASS** |
| **UI-002** | [Validation] Lỗi nhập danh mục hiển thị ngay trong hộp thoại | **PASS** |
| **UI-003** | [Confirmation] Hộp thoại xác nhận xóa danh mục | **PASS** |
| **UI-004** | [Feedback] Phản hồi thành công và lỗi theo đúng thao tác | **PASS** |
| **UI-005** | [Layout] Kiểm tra khả năng đọc và bố cục các trang Diệp phụ trách | **PASS** |
| **UI-006** | [Loading] Trạng thái tải khi làm mới báo cáo | **PASS** |
| **UI-007** | [KPI Navigation] Mở module tương ứng từ thẻ KPI | **PASS** |

## Kết luận lần chạy ban đầu

Lần chạy ban đầu ghi nhận **108/110 test case PASS (98.18%)**, **2 FAIL**, **0 bị chặn**.

Hai ca chưa đạt là **CAT-002 – Thêm danh mục hợp lệ** và **CAT-003 – Chặn tên danh mục trùng**. Cả hai phát sinh `Npgsql.PostgresException`, SQLSTATE `42P08`: `could not determine data type of parameter $2` (POSITION: 153).

Các bước thực hiện, dữ liệu kiểm thử, kết quả mong đợi và thực tế được trình bày trong từng file test case tương ứng tại `docs/test-cases`.

## Cập nhật sau khi sửa lỗi

Sau khi Diệp sửa hai lỗi trên, người kiểm thử đã chạy lại **toàn bộ 110/110 test case hồi quy**; tất cả đều **PASS** (**0 FAIL, 0 bị chặn; tỷ lệ đạt 100%**), bao gồm CAT-002 và CAT-003. Kết quả **108/110** trong phần kết luận ban đầu và các trạng thái ở bảng chi tiết được giữ lại để phản ánh lần chạy ngày 24/10/2026; kết quả chạy lại là kết quả mới nhất.
