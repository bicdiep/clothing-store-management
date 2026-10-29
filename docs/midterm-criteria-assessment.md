# Báo cáo đánh giá tiêu chí giữa kỳ - Catstume

**Ngày đánh giá:** 24/10/2026  
**Phạm vi:** Đánh giá source, SQL, tài liệu test và Git. Kết quả kiểm thử được lấy từ test case nhóm đã ghi lại. Chấm theo các tiêu chí và điểm tối đa đã nêu; các thiếu sót nhỏ không ảnh hưởng chức năng chính chỉ bị trừ nhẹ.

## A. Bảng tổng điểm

| Tiêu chí | Tối đa | Điểm đề xuất | Mức đánh giá | Bằng chứng chính | Việc còn thiếu / rủi ro |
|---|---:|---:|---|---|---|
| 1. Phân tích nghiệp vụ và thiết kế hệ thống | 0,25 | **0,24** | Đạt | `README.md:1-13,19-28,41-55`; use case tạo đơn `docs/use-cases/create-order.md:3-34,38-47` | Loại hình, nghiệp vụ, đối tượng dữ liệu và kiến trúc đã xác định. Một số placeholder README có thể hoàn thiện sau, không làm mất nội dung cốt lõi. |
| 2. Thiết kế database | 0,50 | **0,49** | Đạt | `catstume/catstume/database/schema.sql:18-120` | Có bảng, quan hệ, PK/FK, kiểu dữ liệu, constraint và index phù hợp. Schema có cảnh báo thao tác tạo lại sẽ xóa dữ liệu cũ (`schema.sql:4,8-15`). |
| 3. Giao diện và trải nghiệm | 0,50 | **0,48** | Đạt | `MainWindow.xaml:407-584`; `docs/ui-design-rules.md:34-71,152-181`; test-case UI `docs/test-cases/categories-reports-ui-test-cases.md:72-82` | Có điều hướng, quy chuẩn UI, validation/dialog và test-case. Lần kiểm thử đầu ghi nhận hai lỗi thêm danh mục và kiểm tra tên trùng; sau khi sửa, toàn bộ 35 ca liên quan đã chạy lại và đạt. |
| 4. Chức năng quản lý dữ liệu | 1,00 | **0,98** | Đạt | Product/search/stock: `Products/ProductRepository.cs:24-71,131-184,187-258,305-382`; đơn hàng: `Orders/Services/SqlOrderService.cs:29-99,107-143,152-222`; các test-case modules | Các nghiệp vụ CRUD chính, tìm kiếm/lọc, biến thể quần áo, tồn kho và vòng đời đơn hàng đã có code. Hai lỗi danh mục ghi nhận trong lần kiểm thử đầu đã được sửa; người kiểm thử đã chạy lại toàn bộ 110 ca hồi quy và tất cả đều đạt. |
| 5. Kết nối và xử lý với Database Server | 0,75 | **0,74** | Đạt | `Core/Database.cs:14-68,77-131`; `Core/AppConfig.cs:18-45,47-88`; `SqlOrderService.cs:40-98`; test-case tại `docs/test-cases/` | Có kết nối Npgsql qua cấu hình, CRUD, transaction cho đơn hàng/kho và xử lý lỗi cơ bản. Các test-case ghi nhận thao tác với DB; hướng dẫn cấu hình có tại `catstume/catstume/database/README.md:38-56`. |
| 6. Dữ liệu demo | 0,25 | **0,25** | Đạt theo script | `database/seed.sql:9-55` (10 danh mục, 24 sản phẩm); `:424-439` (14 khách); `:441-466,494-500` (20 đơn, có kiểm tra số lượng) | Vượt ngưỡng tối thiểu theo khai báo script. Đây là đếm fixtures, không phải số dòng đã xác minh trên DB. Script bắt đầu bằng TRUNCATE toàn bộ 7 bảng (`:1-7`), tuyệt đối không chạy trên DB có dữ liệu cần giữ. |
| 7. Git Repository và quá trình phát triển | 0,25 | **0,25** | Đạt | `README.md`; `CONTRIBUTING.md:7-12,25-47`; `git log` 92 commits; `.env.example` trên repository GitHub | Repository có source, README, lịch sử commit thể hiện quá trình phát triển. Theo xác nhận của nhóm, không có secret được push. Bản `.env.example` có trên GitHub; file bị xóa ở working tree local khi bắt đầu phiên rà soát. |
| **Tổng** | **3,50** | **3,43 / 3,50** | **Đạt** | Tổng điểm theo các điểm đề xuất ở trên | Mức tin cậy khá, dựa trên source, schema, seed, tài liệu test và xác nhận của nhóm về repository GitHub. |

Điểm đề xuất trong bảng là kết quả đánh giá ngày 24/10/2026, trước khi hai lỗi Danh mục được sửa và kiểm thử lại; điểm chưa được tính lại sau cập nhật này.

### A.1 Checklist các điểm còn thiếu theo độ ưu tiên

Cập nhật checklist: **28/10/2026**. Checklist dưới đây theo dõi các điểm còn thiếu/rủi ro đã nêu trong phần đánh giá. Thứ tự ưu tiên dựa trên ảnh hưởng tới chức năng được chấm.

| Ưu tiên | Hoàn tất | Tiêu chí | Việc còn thiếu cần xử lý | Điều kiện hoàn tất |
|---|:---:|---|---|---|
| **P1 – Cao** | [x] | 3, 4, 5 | Sửa lỗi `42P08` khi thêm danh mục và kiểm tra tên trùng; chạy lại bộ test. | Người kiểm thử đã chạy lại toàn bộ 110 ca hồi quy và tất cả đều đạt; riêng bộ Danh mục, Thống kê và Giao diện đạt 35/35. |
| **P2 – Trung bình** | [ ] | 1 | Điền các placeholder còn lại trong README về người dùng, công nghệ, cài đặt và môi trường; cân nhắc bổ sung use case ngoài luồng tạo đơn. | README có hướng dẫn người dùng/cài đặt/môi trường cần thiết; các nghiệp vụ chính có tài liệu phù hợp. |
| **P2 – Trung bình** | [ ] | 2 | Xác nhận chính sách xóa liên quan lịch sử giao dịch và timezone timestamp trong schema/database. | Nhóm thống nhất chính sách và ghi rõ trong tài liệu database. |
| **P2 – Trung bình** | [ ] | 2, 6 | Kiểm tra số lượng dữ liệu demo trên DB demo; seed hiện được đếm từ file và bắt đầu bằng lệnh `TRUNCATE`. | Dữ liệu tối thiểu được xác nhận trên môi trường demo phù hợp; không chạy seed trên DB có dữ liệu cần giữ. |
| **P2 – Trung bình** | [ ] | 2, 4, 5 | Thống nhất định dạng SĐT giữa validator ứng dụng và constraint DB; cải thiện phản hồi lỗi KPI và lỗi đồng bộ storefront đã nêu trong đánh giá. | Quy tắc SĐT được thống nhất; lỗi dịch vụ được thông báo/ghi nhận phù hợp thay vì bị nuốt hoặc chỉ ghi Debug. |

## B. Phân tích từng tiêu chí

### 1. Phân tích nghiệp vụ và thiết kế hệ thống - 0,24/0,25

**Đã đáp ứng:**
- Xác định đúng cửa hàng quần áo và mục đích quản lý sản phẩm theo size/màu, danh mục, khách hàng, đơn, kho và doanh thu (`README.md:1-13`).
- Liệt kê chức năng giữa kỳ, phân biệt dự kiến cuối kỳ; kiến trúc hiện tại là ứng dụng kết nối DB trực tiếp (`README.md:19-55`).
- Use case tạo đơn có tác nhân, điều kiện, hậu điều kiện, luồng chính/ngoại lệ và sơ đồ Mermaid; mô tả kiểm tra tồn, transaction, khách vãng lai, lỗi kết nối (`docs/use-cases/create-order.md:3-34,38-92`).

**Có thể hoàn thiện thêm:** README còn placeholder về người dùng, công nghệ, cài đặt và môi trường (`README.md:15,37,76-106,118-129`); tài liệu use case chi tiết tập trung luồng tạo đơn. Đây là phần tài liệu có thể bổ sung, trong khi loại cửa hàng, nghiệp vụ chính, đối tượng dữ liệu và kiến trúc đã rõ.

**Chấm điểm:** 0,24/0,25. README đã mô tả rõ loại cửa hàng, nghiệp vụ và kiến trúc; chỉ còn vài thông tin hướng dẫn có thể bổ sung.


### 2. Thiết kế database - 0,49/0,50

**Đã đáp ứng:**
- Có 7 bảng phù hợp: categories, products, product_variants, customers, orders, order_items, stock_movements (`schema.sql:18-120`).
- PK identity, FK và các hành động xóa phù hợp một phần (`:18-20,26-29,43-50,56-90,96-104`). Có uniqueness SKU và biến thể theo sản phẩm-size-màu; CHECK cho tên, giá, tồn, số lượng, trạng thái, thanh toán; index cho tìm kiếm/liên kết (`:39-53,79-107`).
- `order_items.unit_price` lưu giá tại thời điểm bán, tránh giá hiện tại làm thay đổi lịch sử (`:84-90`). Tồn quản lý tại biến thể, phù hợp quần áo.

**Lưu ý cải thiện:** `schema.sql:4,8-15` cảnh báo chạy lại sẽ xóa bảng; cần chạy đúng môi trường demo. Chính sách xóa liên quan đến lịch sử và timezone timestamp (`:36,43-46,62,70,84-104`) có thể được nhóm xác nhận khi hoàn thiện; không làm giảm đáng kể chất lượng thiết kế cốt lõi.

**Chấm điểm:** 0,49/0,50. Các bảng và ràng buộc cốt lõi được thiết kế phù hợp; chỉ lưu ý cẩn thận khi chạy script tạo lại schema vì script xóa dữ liệu cũ.


### 3. Giao diện và trải nghiệm - 0,48/0,50

**Đã đáp ứng:**
- `MainWindow.xaml:407-494,584` khai báo sidebar đi tới danh mục, sản phẩm, khách hàng, đơn hàng, tồn kho, báo cáo và vùng nội dung.
- Có tài liệu design system về palette, typography, thành phần thẻ/nút và quy tắc dialog (`docs/ui-design-rules.md:34-71,92-169`). Có helper validation dùng chung được mô tả ở `:171-182`.
- Có test cases ghi nhận menu, hộp thoại xác nhận, thông báo, loading và trạng thái rỗng (`docs/test-cases/categories-reports-ui-test-cases.md:72-82`). Đây là kết quả tài liệu, chưa phải xác minh độc lập.

**Kết quả kiểm thử:** Lần đầu, tài liệu ghi 35 trường hợp, 33 đạt và 2 chưa đạt. Hai lỗi là lưu danh mục mới và báo tên trùng; truy vấn Npgsql báo không xác định được kiểu tham số thứ hai (`docs/test-cases/categories-reports-ui-test-cases.md:28-30,39-40,92-95`). Sau khi Diệp sửa lỗi, người kiểm thử đã chạy lại toàn bộ 35 ca và tất cả đều đạt.

**Chấm điểm tại lần đánh giá ban đầu:** 0,48/0,50. Giao diện, điều hướng và hệ thống form/dialog được đầu tư. Hai lỗi thao tác danh mục được ghi nhận ở lần kiểm thử đầu; cả hai đã được sửa và kiểm thử lại đạt sau đó.


### 4. Chức năng quản lý dữ liệu - 0,98/1,00

**Đã đáp ứng trong code:**
- **Sản phẩm:** truy vấn lọc theo từ khóa, danh mục, khoảng giá, trạng thái (`Products/ProductRepository.cs:24-71`); thêm/cập nhật sản phẩm (`:131-169`); ngưng/mở bán (`:172-184`); biến thể CRUD, duplicate guard và bảo vệ xóa biến thể đang được tham chiếu (`:409-427,431-527,529-573`).
- **Tồn kho:** tìm kiếm tồn, low stock, nhập và điều chỉnh tồn với transaction và lịch sử biến động (`ProductRepository.cs:187-258,305-382`).
- **Khách hàng:** test-case tài liệu bao phủ CRUD, validation, tìm kiếm và xóa mềm (`docs/test-cases/customers-db-test-cases.md:19-25,29-35`); source có `CustomerService`, `CustomerRepository`, validator, các trang và lịch sử mua hàng. Điện thoại ở validator app bị giới hạn 10 số bắt đầu bằng 0, còn DB check cho phép 9–11 số (`Customers/CustomerValidator.cs:9`; `Shared/ValidationHelper.cs:33`; `database/schema.sql:59`); hai lớp có quy tắc khác nhau.
- **Đơn hàng:** tạo đơn tính lại tổng, ghi header/details và trừ tồn trong một transaction; rollback khi lỗi (`Orders/Services/SqlOrderService.cs:29-99`). Tìm kiếm/lọc có trong `Orders/OrderRepository.cs:12-42`; chuyển trạng thái và hủy/hoàn kho có xử lý (`SqlOrderService.cs:107-143,152-222`).
- **Danh mục và báo cáo:** module có trang/repository/service trong codebase. Hai test thêm danh mục hợp lệ và chặn tên trùng thất bại trong lần kiểm thử đầu do truy vấn Npgsql không xác định được kiểu tham số (`docs/test-cases/categories-reports-ui-test-cases.md:39-40`); cả hai đã được sửa và kiểm thử lại đạt.
- Nghiệp vụ cửa hàng quần áo được phản ánh ở biến thể size/màu, SKU và tồn kho theo biến thể (`schema.sql:42-50`).

**Cập nhật kiểm thử:** Hai lỗi ở thao tác thêm và kiểm tra tên danh mục trong lần chạy đầu đã được sửa. Người kiểm thử đã chạy lại toàn bộ 110 ca hồi quy và tất cả đều đạt; bộ Danh mục, Thống kê và Giao diện đạt 35/35. `Reports/ReportsPage.xaml.cs:91-101,130-136` có nhánh KPI chỉ ghi `Debug.WriteLine`; `Core/StoreCatalogService.cs:311-324` bắt lỗi đồng bộ catalog. Đây là các điểm hoàn thiện thông báo lỗi và storefront, không ảnh hưởng các luồng CRUD quản trị chính.

**Chấm điểm tại lần đánh giá ban đầu:** 0,98/1,00. Các nghiệp vụ chính đa dạng và có logic rõ. Hai lỗi Danh mục được ghi nhận ở lần kiểm thử đầu đã được sửa và kiểm thử lại đạt sau đó; điểm đề xuất chưa được tính lại.


### 5. Kết nối và xử lý dữ liệu với Database Server - 0,74/0,75

**Đã đáp ứng trong code:**
- `Core/Database.cs:15-37` dựng connection string từ cấu hình ngoài source, SSL Require; tạo kết nối Npgsql.
- Có `TestConnectionAsync()` và xử lý cấu hình thiếu, lỗi PostgreSQL, lỗi Npgsql/network, timeout và thông báo thân thiện (`Database.cs:43-69,77-131`).
- `AppConfig.cs:18-45,47-88` đọc biến môi trường hoặc `.env` từ thư mục chạy lên cha.
- Repositories thực hiện SELECT/INSERT/UPDATE/DELETE; ví dụ product search/save/active (`ProductRepository.cs:24-71,131-184`), đơn hàng ghi transaction (`SqlOrderService.cs:40-98`). Tài liệu test ghi nhận thao tác DB; hai lần thêm danh mục và kiểm tra tên trùng gặp lỗi truy vấn không xác định được kiểu tham số (`docs/test-cases/categories-reports-ui-test-cases.md:39-40`).
- Customer/product validators và service cho thấy validation trước khi ghi; `CustomerService.cs:28-47` đổi lỗi unique phone thành thông báo có ý nghĩa. Tuy vậy, `StoreCatalogService.cs:311-324` nuốt mọi exception của luồng thử đồng bộ catalog; không coi đó là bằng chứng dữ liệu storefront đã đọc từ DB.

**Ghi chú:** Các test case trong `docs/test-cases/` ghi lại thao tác với database và kết quả nhóm quan sát được. Trong code, một số lỗi đồng bộ catalog bị bắt mà không hiện thông báo (`StoreCatalogService.cs:311-324`), và lỗi KPI chỉ ghi vào Debug (`ReportsPage.xaml.cs:101,136`); có thể cải thiện cách báo lỗi cho người dùng.

**Chấm điểm:** 0,74/0,75. Kết nối Npgsql, CRUD, transaction và xử lý lỗi cơ bản đều có bằng chứng trong code và test case.


### 6. Dữ liệu demo - 0,25/0,25

**Đếm trực tiếp trong seed SQL:**
- 10 danh mục — các tuple `INSERT` tại `database/seed.sql:10-22`.
- 24 sản phẩm — các tuple trong `VALUES` tại `:27-52`.
- 14 khách hàng — các tuple tại `:424-439`.
- 20 đơn hàng — fixtures D001–D020 tại `:441-466`; script kiểm tra đúng 20 đơn và 40 dòng chi tiết ở `:494-500`.
- Seed còn khai báo nhiều biến thể size/màu, trạng thái đơn đa dạng, khách vãng lai, phương thức thanh toán và kiểm tra tổng tiền/tồn cuối (`:57-238,446-466,549-562`).

**Giới hạn:** Đây là đếm số fixtures trong file, không truy vấn DB thật. `seed.sql:1-7` cảnh báo script TRUNCATE toàn bộ bảy bảng và reset identity; không tự chạy trên môi trường không phải demo. Với script chạy sau khi đã truncate đúng schema, kỳ vọng các fixture được nạp; chỉ đơn hàng có assertion số lượng rõ ràng.

**Chấm điểm:** Đủ ngưỡng 20 sản phẩm, 5 danh mục, 10 khách hàng, 20 đơn hàng theo nội dung script và dữ liệu có độ đa dạng hợp lý.


### 7. Git Repository và quá trình phát triển - 0,25/0,25

**Đã đáp ứng:** Repository có source, README và CONTRIBUTING; `git log` hiện 92 commit với commit theo tính năng, sửa lỗi, test, tài liệu và merge PR, thể hiện lịch sử phát triển liên tục. `CONTRIBUTING.md:7-12,25-47` quy định nhánh, PR, bảo vệ thông tin cấu hình và commit. Theo xác nhận của nhóm, không có secret được push; `.env.example` có trên repository GitHub. Bản `.env.example` bị xóa trong working tree local khi bắt đầu rà soát, nhưng không phản ánh bản trên GitHub.

**Chấm điểm:** 0,25/0,25. Repository đáp ứng đủ các ý của tiêu chí, gồm source, README, lịch sử phát triển và thông tin cấu hình mẫu; nhóm xác nhận không có secret được push.


## C. Kết luận ngắn

1. Source đã có ứng dụng WinUI với các module quản lý cửa hàng quần áo, kết nối PostgreSQL, validation và transaction.
2. Schema và seed data phù hợp nghiệp vụ; các luồng CRUD, tìm kiếm, quản lý tồn và đơn hàng đã được triển khai.
3. Hai lỗi thêm danh mục và kiểm tra tên trùng ghi nhận ở lần kiểm thử đầu đã được sửa và kiểm thử lại đạt.
4. Hai lỗi thêm danh mục và kiểm tra tên trùng được ghi nhận ở lần test đầu đã được sửa và kiểm thử lại đạt; các điểm cải thiện còn lại gồm thông báo lỗi báo cáo và đồng bộ catalog.
5. README còn một số mục hướng dẫn cần điền đầy đủ hơn trước khi bàn giao.

---

