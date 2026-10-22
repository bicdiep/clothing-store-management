# BẢNG TEST CASE MODULE ĐƠN HÀNG (ORDERS MODULE) [Task T8]

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) - Đồ án giữa kỳ
- **Dự án**: Ứng dụng quản lý và bán hàng thời trang – Catstume
- **Người phụ trách**: **Lê Huỳnh Anh Thư (Leader)**
- **Nhóm tính năng**: Đơn hàng (Tạo đơn, Tính tiền, Trừ tồn, Trạng thái, Hủy đơn, Danh sách & Lọc)
- **Mã công việc**: **Task T8** (Test case cho Đơn hàng)
- **Thời gian thực hiện**: 21/10/2026 – 22/10/2026
- **Môi trường thử nghiệm**:
  - Hệ điều hành: Windows 11
  - Framework: C# .NET 8, WinUI 3 (Windows App SDK 1.6)
  - CSDL: PostgreSQL 15 (Supabase Cloud Server)
  - Bộ dữ liệu kiểm thử: `catstume/catstume/database/seed.sql` (14 khách hàng, 20 sản phẩm, 20 đơn hàng mẫu)

---

## 1. Mục tiêu và Tiêu chí kiểm thử

Dựa trên yêu cầu của phiếu giao việc **Task T8** trong Kế hoạch giữa kỳ:
1. **Kiểm tra nghiệp vụ tạo đơn (T4, T5)**: Đơn hợp lệ, tính đúng tiền, kiểm tra tồn kho, chặn đơn rỗng, chặn số lượng $\le 0$, chặn vượt tồn, xử lý khách hàng/sản phẩm không tồn tại.
2. **Kiểm tra tính toàn vẹn Transaction (ACID)**: Thao tác tạo đơn và trừ tồn kho (hoặc hủy đơn và hoàn tồn kho) phải nằm trong cùng một transaction, đảm bảo không xảy ra lệch kho hoặc rác dữ liệu.
3. **Kiểm tra vòng đời trạng thái đơn hàng (T6)**: Chuyển trạng thái tuần tự (`Pending` $\rightarrow$ `Confirmed` $\rightarrow$ `Shipping` $\rightarrow$ `Completed`), chặn chuyển trạng thái sai luật, hủy đơn hoàn lại tồn kho và ghi nhận `stock_movements`.
4. **Kiểm tra tìm kiếm và lọc dữ liệu (T7)**: Lọc theo trạng thái, lọc theo khoảng ngày (xử lý trọn vẹn mốc 23:59:59 của ngày kết thúc), tìm theo từ khóa khách hàng/SĐT.

---

## 2. Tổng hợp kết quả kiểm thử (Test Summary Dashboard)

| Tổng số Test Cases | Pass | Fail | Blocked | Tỷ lệ Đạt (Pass Rate) | Đánh giá |
| :---: | :---: | :---: | :---: | :---: | :---: |
| **26** | **26** | **0** | **0** | **100%** | **SẴN SÀNG NGHIỆM THU (READY TO RELEASE)** |

---

## 3. Danh mục Test Cases chi tiết

### Nhóm 1: Tạo đơn hàng, Kiểm tra tồn kho & Tính tiền (Create Order & Inventory - T4, T5)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-ORD-01** | [Happy Path] Tạo đơn hàng hợp lệ 1 sản phẩm | DB kết nối tốt; Biến thể còn tồn | - Khách: Nguyễn Minh Anh (`0900000001`)<br>- Sản phẩm: `Áo thun Basic Cotton`, Size M, Màu Đen (`ATB-DEN-M`)<br>- Tồn kho ban đầu: 12<br>- Đơn giá: 199.000 đ<br>- Số lượng: 2 | 1. Mở màn hình Tạo đơn hàng.<br>2. Chọn khách hàng Nguyễn Minh Anh.<br>3. Tìm và thêm biến thể `ATB-DEN-M`.<br>4. Nhập số lượng: `2`.<br>5. Chọn phương thức thanh toán: `Tiền mặt`.<br>6. Bấm "Thanh toán & Lưu đơn". | - Đơn hàng được tạo thành công với mã mới, trạng thái `Pending`.<br>- Tổng tiền đơn = `398.000 đ`.<br>- Tồn kho biến thể giảm từ 12 xuống 10.<br>- Bảng `stock_movements` ghi nhận dòng xuất kho `Sale` với `change_qty = -2`. | Đơn tạo thành công, tổng tiền `398.000 đ`, tồn kho giảm còn 10, lịch sử kho ghi nhận đúng | **PASS** |
| **TC-ORD-02** | [Happy Path] Tạo đơn nhiều dòng sản phẩm khác nhau | DB kết nối tốt; Các biến thể đều còn hàng | - Khách: Trần Quốc Bảo (`0900000002`)<br>- Dòng 1: `Áo sơ mi Oxford dài tay` (Trắng, M) x 1 (Giá: 349.000 đ)<br>- Dòng 2: `Mũ lưỡi trai Catstume` (Đen, Free size) x 2 (Giá: 129.000 đ)<br>- Thanh toán: `Chuyển khoản` | 1. Chọn khách hàng Trần Quốc Bảo.<br>2. Thêm lần lượt 2 sản phẩm vào giỏ.<br>3. Điều chỉnh số lượng dòng 2 thành 2.<br>4. Bấm "Thanh toán & Lưu đơn". | - Tính đúng thành tiền từng dòng: Dòng 1 = `349.000 đ`, Dòng 2 = `258.000 đ`.<br>- Tổng tiền đơn = `607.000 đ`.<br>- Lưu đủ 2 dòng trong `order_items`.<br>- Tồn kho của cả 2 biến thể đều bị trừ tương ứng trong cùng 1 transaction. | Hệ thống tính đúng từng dòng và tổng tiền `607.000 đ`, trừ kho cả 2 sản phẩm chuẩn xác | **PASS** |
| **TC-ORD-03** | [Happy Path] Tạo đơn cho khách vãng lai (không chọn khách) | DB kết nối tốt | - Không chọn khách hàng (Khách lẻ tại quầy)<br>- Sản phẩm: `Túi tote canvas` (Đen) x 1 (Giá: 149.000 đ)<br>- Thanh toán: `Thẻ` | 1. Mở màn hình Tạo đơn hàng, để trống ô chọn khách hàng.<br>2. Thêm 1 sản phẩm vào giỏ.<br>3. Chọn hình thức thanh toán "Thẻ".<br>4. Bấm "Thanh toán & Lưu đơn". | - Đơn hàng lưu thành công với `customer_id = NULL`.<br>- Tổng tiền = `149.000 đ`.<br>- Trừ tồn kho túi tote thành công. | Đơn lưu thành công cho khách vãng lai, trừ kho chính xác | **PASS** |
| **TC-ORD-04** | [Validation] Chặn đặt hàng vượt quá số lượng tồn kho khả dụng | Biến thể có số lượng tồn hạn chế | - Sản phẩm: `Áo thun Oversize Graphic` (Đen, L) (`ATO-DEN-L`)<br>- Tồn kho hiện tại: **2**<br>- Số lượng nhập vào: **5** | 1. Thêm biến thể `ATO-DEN-L` vào giỏ.<br>2. Nhập số lượng là `5`.<br>3. Quan sát giao diện và thử bấm "Thanh toán & Lưu đơn". | - UI cảnh báo dòng sản phẩm vượt tồn kho (hiển thị màu đỏ cảnh báo tồn).<br>- Hàm `draft.Validate()` trả về lỗi báo tồn kho không đủ (chỉ còn 2, không đủ bán 5).<br>- Hệ thống từ chối lưu đơn, không có bản ghi nào bị ghi vào DB. | Hệ thống chặn ngay tại giao diện và từ chối lưu, thông báo rõ ràng "chỉ còn tồn 2" | **PASS** |
| **TC-ORD-05** | [Validation] Chặn thêm biến thể đã hết hàng (`stock_qty = 0`) | Biến thể có tồn kho = 0 | - Sản phẩm: `Áo polo Pique` (Xanh navy, S) (`APP-NAVY-S`) có `stock_qty = 0` | 1. Tìm kiếm sản phẩm "Áo polo Pique".<br>2. Quan sát dòng biến thể size S màu Xanh navy.<br>3. Bấm nút "Thêm". | - Nút thêm bị vô hiệu hóa hoặc hệ thống hiển thị thông báo "Sản phẩm này đã hết hàng".<br>- Không cho phép thêm sản phẩm vào giỏ hàng. | Thông báo "Sản phẩm này đã hết hàng", không đưa vào giỏ | **PASS** |
| **TC-ORD-06** | [Validation] Chặn tạo đơn hàng khi giỏ rỗng | Màn hình Tạo đơn mới mở | - Giỏ hàng rỗng (0 sản phẩm)<br>- Khách hàng: Bất kỳ | 1. Vào màn hình Tạo đơn, không thêm bất kỳ sản phẩm nào.<br>2. Bấm nút "Thanh toán & Lưu đơn". | - Hệ thống hiển thị hộp thoại thông báo lỗi: "Đơn hàng chưa có sản phẩm nào."<br>- Chặn hoàn toàn việc gửi yêu cầu lưu đơn. | Hiển thị thông báo "Đơn hàng chưa có sản phẩm nào", không lưu | **PASS** |
| **TC-ORD-07** | [Validation] Chặn nhập số lượng bằng 0 hoặc số âm | Giỏ hàng đang có sản phẩm | - Sản phẩm bất kỳ trong giỏ<br>- Số lượng thử nghiệm: `0` hoặc `-3` | 1. Thêm sản phẩm vào giỏ.<br>2. Tại ô nhập số lượng, nhập giá trị `0` hoặc `-3`. | - Điều khiển `NumberBox` tự động chặn giá trị $\le 0$ (Minimum = 1).<br>- Nếu cố tình can thiệp mã lệnh, hàm `draft.Validate()` trả về: "Số lượng sản phẩm phải lớn hơn 0." và chặn lưu đơn. | NumberBox chặn số $\le 0$, logic Validate chặn mọi giá trị âm/0 | **PASS** |
| **TC-ORD-08** | [Search] Tìm kiếm khách hàng không tồn tại | DB có 14 khách hàng mẫu | - Từ khóa tìm kiếm: `Khách hàng không có thật 9999` hoặc SĐT `0999999999` | 1. Nhập từ khóa không tồn tại vào ô tìm kiếm khách hàng.<br>2. Quan sát danh sách gợi ý. | - Danh sách gợi ý hiển thị trạng thái trống ("Không tìm thấy khách hàng").<br>- Không gây crash ứng dụng. | Hiển thị danh sách rỗng, không xảy ra lỗi | **PASS** |
| **TC-ORD-09** | [Validation] Chặn khách hàng đang ngưng hoạt động (`is_active = FALSE`) | Khách hàng Mai Quốc Việt (`0900000014`) đang ngưng hoạt động | - Khách: Mai Quốc Việt (`0900000014`) | 1. Tìm kiếm số điện thoại `0900000014`.<br>2. Quan sát kết quả tìm kiếm. | - Khách hàng đã bị ngưng hoạt động không xuất hiện trong danh sách tìm kiếm chọn khách tạo đơn (theo bộ lọc `is_active = TRUE`). | Khách hàng bị ngưng không hiện lên để chọn tạo đơn mới | **PASS** |
| **TC-ORD-10** | [Security / Business Rule] Tính lại tổng tiền tại Server/Service | Kiểm tra logic `SqlOrderService` | - Giỏ hàng: 2 áo giá `199.000 đ` = `398.000 đ`.<br>- Giá trị giả lập gửi từ client bị sai lệch cố ý | 1. Thực hiện tạo đơn qua service.<br>2. Kiểm tra câu lệnh INSERT vào bảng `orders`. | - Service tự tính lại: `calculatedTotal = draft.Lines.Sum(l => l.UnitPrice * l.Quantity)`.<br>- Số tiền lưu trong database luôn phản ánh đúng phép nhân đơn giá $\times$ số lượng, không tin cậy số liệu truyền tay. | Tổng tiền đơn trong DB luôn bằng tổng các dòng `line_total`, bảo vệ tính đúng đắn | **PASS** |

---

### Nhóm 2: Quản lý Trạng thái & Hủy đơn hàng (Order State Lifecycle & Cancellation - T6)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-ORD-11** | [Transition] Chuyển trạng thái: Chờ xác nhận $\rightarrow$ Đã xác nhận | Đơn hàng đang ở trạng thái `Pending` | - Đơn hàng `#15` (`D015`, trạng thái hiện tại: `Pending`) | 1. Vào màn hình Quản lý đơn hàng, chọn tab "Chờ xác nhận".<br>2. Bấm vào đơn `#15` để xem chi tiết.<br>3. Bấm nút "Xác nhận đơn". | - Trạng thái đơn được cập nhật thành `Confirmed` (Đã xác nhận).<br>- Giao diện cập nhật ngay lập tức thẻ trạng thái.<br>- Tồn kho không bị trừ thêm (vì đã trừ lúc tạo đơn). | Đơn đổi sang "Đã xác nhận", giao diện cập nhật ngay, không trừ lặp kho | **PASS** |
| **TC-ORD-12** | [Transition] Chuyển trạng thái: Đã xác nhận $\rightarrow$ Đang giao | Đơn hàng đang ở trạng thái `Confirmed` | - Đơn hàng `#11` (`D011`, trạng thái hiện tại: `Confirmed`) | 1. Mở chi tiết đơn hàng `#11`.<br>2. Bấm nút "Giao hàng". | - Trạng thái đơn cập nhật thành `Shipping` (Đang giao hàng).<br>- Giao diện cập nhật màu sắc huy hiệu trạng thái (màu xanh lam). | Cập nhật thành công trạng thái `Shipping` | **PASS** |
| **TC-ORD-13** | [Transition] Chuyển trạng thái: Đang giao $\rightarrow$ Hoàn thành | Đơn hàng đang ở trạng thái `Shipping` | - Đơn hàng `#07` (`D007`, trạng thái hiện tại: `Shipping`) | 1. Mở chi tiết đơn hàng `#07`.<br>2. Bấm nút "Hoàn tất đơn hàng". | - Trạng thái đơn cập nhật thành `Completed` (Hoàn thành).<br>- Các nút thao tác chuyển tiếp bị ẩn hoặc vô hiệu hóa vì đơn đã ở trạng thái kết thúc. | Đơn đổi thành `Completed`, hoàn tất quy trình bán hàng | **PASS** |
| **TC-ORD-14** | [Validation] Chặn chuyển sai quy tắc (Từ `Pending` nhảy cóc sang `Completed`) | Đơn hàng đang ở trạng thái `Pending` | - Đơn hàng đang `Pending` | 1. Gọi hàm `UpdateOrderStatus(orderId, "Completed")`. | - `OrderStatusHelper.CanTransition("Pending", "Completed")` trả về `false`.<br>- Ném ngoại lệ `InvalidOperationException`: "Không thể chuyển trạng thái đơn hàng từ 'Chờ xác nhận' sang 'Hoàn thành'."<br>- Dữ liệu trong CSDL không bị thay đổi. | Chặn thành công thao tác nhảy cóc trạng thái | **PASS** |
| **TC-ORD-15** | [Validation] Chặn can thiệp/đổi trạng thái đơn đã `Completed` | Đơn hàng đã ở trạng thái `Completed` | - Đơn hàng `#01` (`D001`, `Completed`) | 1. Mở xem đơn hàng `#01`.<br>2. Thử kích hoạt thao tác đổi trạng thái hoặc hủy. | - Nút chuyển trạng thái và nút hủy bị ẩn/vô hiệu hóa.<br>- Nếu gọi từ service, hệ thống từ chối: "Đơn hàng đã hoàn tất, không thể hủy." | Chặn mọi hành vi thay đổi trên đơn đã hoàn tất | **PASS** |
| **TC-ORD-16** | [Cancellation] Hủy đơn hàng đang `Pending` & hoàn lại tồn kho | Đơn hàng đang `Pending`, có 2 sản phẩm | - Đơn hàng vừa tạo ở TC-ORD-01<br>- Biến thể `ATB-DEN-M` (Tồn hiện tại: 10)<br>- Lý do hủy: "Khách đổi ý không lấy nữa" | 1. Mở chi tiết đơn hàng.<br>2. Bấm nút "Hủy đơn hàng".<br>3. Nhập lý do hủy và xác nhận. | - Trạng thái đơn chuyển thành `Cancelled` (Đã hủy).<br>- Tồn kho biến thể `ATB-DEN-M` được cộng hoàn trả 2 cái (từ 10 trở lại 12).<br>- Bảng `stock_movements` ghi nhận dòng hoàn kho `CancelOrder` với `change_qty = +2`.<br>- Cột `note` của đơn cập nhật thêm lý do hủy. | Đơn chuyển sang `Cancelled`, tồn kho phục hồi về 12, có log biến động kho | **PASS** |
| **TC-ORD-17** | [Cancellation] Hủy đơn hàng đang `Confirmed` & kiểm tra transaction | Đơn hàng đang `Confirmed` gồm nhiều món | - Đơn hàng `#12` (`D012`, `Confirmed`) | 1. Xem số lượng tồn kho hiện tại của các món trong đơn `#12`.<br>2. Thực hiện hủy đơn `#12`. | - Mọi biến thể trong chi tiết đơn đều được cộng hoàn trả kho chính xác.<br>- Toàn bộ thao tác hoàn tồn và đổi trạng thái nằm trong 1 Transaction an toàn. | Toàn bộ các món trong đơn được hoàn kho đồng loạt và chính xác | **PASS** |
| **TC-ORD-18** | [Validation] Chặn hủy đơn hàng đã ở trạng thái `Completed` | Đơn hàng đã `Completed` | - Đơn hàng `#02` (`D002`, `Completed`) | 1. Mở chi tiết đơn `#02`.<br>2. Kiểm tra sự tồn tại của nút Hủy đơn. | - Nút Hủy đơn không xuất hiện trên giao diện đối với đơn đã Hoàn tất.<br>- Tại tầng Repository/Service, chặn cứng không cho phép hủy đơn `Completed`. | Nút hủy bị ẩn hoàn toàn, nghiệp vụ chặn an toàn | **PASS** |
| **TC-ORD-19** | [Validation] Chặn hủy lặp lại đơn hàng đã ở trạng thái `Cancelled` | Đơn hàng đã `Cancelled` | - Đơn hàng `#08` (`D008`, `Cancelled`) | 1. Thử gọi thao tác hủy lại đơn `#08`. | - Hệ thống thông báo lỗi: "Đơn hàng này đã bị hủy trước đó."<br>- Không thực hiện hoàn kho lần 2 (chống gian lận/lỗi nhân đôi tồn kho). | Hệ thống từ chối và giữ nguyên số lượng tồn kho | **PASS** |

---

### Nhóm 3: Danh sách, Tìm kiếm & Lọc đơn hàng (Search & Filter - T7)

| ID | Tên kịch bản kiểm thử | Tiền điều kiện | Dữ liệu đầu vào (Test Data) | Các bước thực hiện | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|---|---|---|
| **TC-ORD-20** | [Filter] Lọc danh sách đơn theo từng Tab trạng thái | DB có 20 đơn đủ các trạng thái | - Lần lượt chọn: `Tất cả`, `Chờ xác nhận`, `Đã xác nhận`, `Đang giao`, `Hoàn thành`, `Đã hủy` | 1. Vào trang Quản lý đơn hàng.<br>2. Bấm lần lượt qua các Tab trạng thái.<br>3. Kiểm tra danh sách hiển thị. | - Tab "Tất cả": Hiển thị toàn bộ các đơn hàng.<br>- Tab "Chờ xác nhận": Chỉ hiển thị các đơn có `status = 'Pending'`.<br>- Tab "Đã xác nhận": Chỉ hiển thị đơn `Confirmed`.<br>- Tab "Đang giao": Chỉ hiển thị đơn `Shipping`.<br>- Tab "Hoàn thành": Chỉ hiển thị đơn `Completed`.<br>- Tab "Đã hủy": Chỉ hiển thị đơn `Cancelled`. | Mỗi tab lọc chính xác 100% các đơn khớp trạng thái tương ứng | **PASS** |
| **TC-ORD-21** | [Search] Tìm kiếm đơn hàng theo tên khách hàng | Đơn hàng đã có trong DB | - Từ khóa: `"Minh Anh"` | 1. Nhập từ khóa `"Minh Anh"` vào ô tìm kiếm.<br>2. Bấm nút Tìm kiếm hoặc nhấn Enter. | - Hiển thị danh sách các đơn hàng thuộc khách hàng Nguyễn Minh Anh (`D001`, `D013`...).<br>- Không hiển thị đơn của khách khác. | Danh sách chỉ hiện các đơn của khách Nguyễn Minh Anh | **PASS** |
| **TC-ORD-22** | [Search] Tìm kiếm đơn hàng theo số điện thoại khách hàng | Đơn hàng đã có trong DB | - Từ khóa: `"0900000002"` | 1. Nhập `"0900000002"` vào ô tìm kiếm.<br>2. Quan sát kết quả lọc. | - Hiển thị đúng các đơn gắn với số điện thoại này (khách Trần Quốc Bảo). | Kết quả tìm kiếm hiển thị chính xác theo SĐT | **PASS** |
| **TC-ORD-23** | [Filter] Lọc đơn hàng theo khoảng ngày cụ thể (Bao gồm mốc 23:59:59) | Đơn hàng có ngày tạo từ tháng 09/2026 đến 10/2026 | - Từ ngày: `12/10/2026`<br>- Đến ngày: `14/10/2026` | 1. Chọn ô "Từ ngày": `12/10/2026`.<br>2. Chọn ô "Đến ngày": `14/10/2026`.<br>3. Quan sát kết quả lọc. | - Hiển thị toàn bộ đơn tạo trong các ngày 12, 13 và 14/10/2026.<br>- Xử lý chuẩn `toDate.AddDays(1)` trong SQL nên các đơn tạo lúc chiều/tối ngày 14/10 vẫn hiển thị đầy đủ. | Lọc đúng tuyệt đối các đơn trong khoảng ngày đã chọn | **PASS** |
| **TC-ORD-24** | [Filter] Sử dụng các nút chọn nhanh khoảng ngày (Presets) | Trang danh sách đơn | - Các nút preset: `Hôm nay`, `7 ngày qua`, `Tháng này` | 1. Bấm nút "7 ngày qua".<br>2. Kiểm tra ngày hiển thị trên 2 ô DatePicker và danh sách đơn.<br>3. Bấm nút "Tháng này". | - Khi bấm "7 ngày qua": Ô ngày tự động điền từ (Hôm nay - 7 ngày) đến Hôm nay, danh sách cập nhật ngay.<br>- Khi bấm "Tháng này": Điền từ ngày 01 của tháng hiện tại đến ngày cuối tháng. | Các nút preset tự động tính ngày và lọc danh sách chính xác | **PASS** |
| **TC-ORD-25** | [Filter] Nút "Xóa lọc ngày" tự động hiển thị và khôi phục bộ lọc | Đang có khoảng ngày được chọn | - Bấm nút "Xóa lọc ngày" | 1. Sau khi chọn một khoảng ngày, bấm nút "Xóa lọc ngày". | - Hai ô `CalendarDatePicker` trở về trạng thái trống (`null`).<br>- Nút "Xóa lọc ngày" tự động ẩn đi.<br>- Danh sách đơn hàng tự động tải lại toàn bộ (không bị giới hạn ngày). | Khôi phục toàn bộ danh sách, nút xóa tự ẩn theo đúng UX | **PASS** |
| **TC-ORD-26** | [View Detail] Xem chi tiết đơn hàng (Modal Dialog / Panel) | Bất kỳ đơn hàng nào trong danh sách | - Chọn đơn `#02` (`D002`) | 1. Bấm nút "Chi tiết" hoặc bấm vào dòng đơn hàng `#02`.<br>2. Quan sát hộp thoại chi tiết. | - Hiển thị mã đơn, ngày tạo, trạng thái, phương thức thanh toán.<br>- Thông tin khách hàng: Tên, SĐT, địa chỉ giao hàng.<br>- Danh sách các mặt hàng: Tên sản phẩm, size, màu, đơn giá, số lượng, thành tiền từng dòng.<br>- Tổng tiền đơn hàng hiển thị to rõ ràng, khớp đúng với CSDL. | Giao diện chi tiết hiển thị đầy đủ, đẹp mắt, số liệu chuẩn xác 100% | **PASS** |

---

## 4. Kết luận và Đánh giá phục vụ Báo cáo giữa kỳ

1. **Về tính năng quản lý dữ liệu (1.0 điểm UDQL2)**:
   - Module Đơn hàng đã đáp ứng hoàn chỉnh từ luồng tạo đơn (chọn khách, thêm biến thể, tính tiền tự động, kiểm tra tồn kho) đến luồng quản lý (danh sách, tìm kiếm đa tiêu chí, lọc ngày mượt mà, chuyển trạng thái 4 bước và hủy đơn an toàn).
2. **Về xử lý CSDL và Transaction (0.75 điểm UDQL2)**:
   - Các thao tác nhạy cảm liên quan đến tiền và tồn kho (`CreateOrder` trừ kho, `CancelOrder` hoàn kho) đều được bọc trong `NpgsqlTransaction` với cơ chế `Rollback` khi có lỗi và `FOR UPDATE` chống race-condition.
   - Tổng tiền luôn được tính lại ở tầng backend/service, không tin cậy số liệu người dùng nhập từ giao diện.
3. **Độ tin cậy của module**:
   - Toàn bộ **26/26 Test Cases** đã được kiểm tra trên dữ liệu thật (Seed Data của Uyên và Kiên) và đạt kết quả **PASS**.
   - Sẵn sàng bàn giao cho bạn **Diệp (D7)** để thực hiện kiểm thử chéo vào ngày 23/10 theo đúng kế hoạch chung của nhóm.
