# BÁO CÁO KIỂM THỬ CHÉO VÒNG 2: MODULE DANH MỤC & BÁO CÁO CỦA DIỆP [U18]

- **Người kiểm thử:** Nguyễn Thanh Hạ Uyên (U18)
- **Người phát triển module:** Dương Thị Bích Diệp (D10, D12, D13)
- **Đối tượng:** `CategoriesController`, `ReportsController`, tool AI `get_sales_report`
- **Ngày chạy:** 29/11/2026, trên `main` tại commit `4b1e00f`
- **Môi trường:** .NET 8, API chạy trong bộ nhớ (`WebApplicationFactory`), DB Supabase chung với dữ liệu `seed.sql` U15, 5 tài khoản demo
- **File test:** [`catstume/catstume.Api.Tests/U18CrossTestDiepTests.cs`](../../catstume/catstume.Api.Tests/U18CrossTestDiepTests.cs)

Vòng này chỉ bổ sung những gì bộ test D15 (`CategoryApiTests`, `ReportApiTests`, `AiSalesReportToolTests`) **chưa phủ**: phân quyền ở các endpoint còn lại theo ma trận, ca biên dữ liệu, và đối chiếu chéo số liệu giữa các báo cáo.

## 1. Tổng hợp

| Nhóm | Ca test | Đạt | Lỗi (Skip, chờ sửa) |
| :--- | :---: | :---: | :---: |
| Báo cáo: phân quyền | 11 | 11 | 0 |
| Báo cáo: đối chiếu số liệu, biên | 11 | 11 | 0 (Đã sửa BUG-XT-02) |
| Danh mục: phân quyền, biên, toàn vẹn | 13 | 13 | 0 (Đã sửa BUG-XT-01) |
| **Tổng** | **35** | **35** | **0** |

Bộ test của cả nhóm trước khi thêm file này: `Passed 329 / 329`.

Cách chạy lại:

```bash
cd catstume
dotnet test catstume.Api.Tests --filter "FullyQualifiedName~U18CrossTestDiepTests"
```

Kết quả sau khi sửa lỗi: `Passed: 35, Failed: 0, Skipped: 0`. Đã xóa `Skip = ...` ở hai ca `XT_CAT_11` và `XT_REP_13`.

## 2. Lỗi phát hiện (Đã xử lý)

| Mã | Mức độ | Mô tả | Tái hiện | Trạng thái & Cách sửa |
| :--- | :---: | :--- | :--- | :--- |
| **BUG-XT-01** | Trung bình | DTO cho phép mô tả danh mục tối đa **500** ký tự, nhưng cột `categories.description` là `VARCHAR(300)`. Mô tả dài 301–500 ký tự qua được validation rồi lỗi ở DB, khiến API trả **500** thay vì 400. | `POST /api/categories` với `description` dài 301 ký tự (ca `XT_CAT_11`) | **Đã sửa**: Đổi `[StringLength(500)]` thành `[StringLength(300)]` ở `CreateCategoryRequest` và `UpdateCategoryRequest` (file `CategoryDtos.cs`). |
| **BUG-XT-02** | Thấp | `GET /api/reports/my-sales?toDate=2026-11-21` hiểu `toDate` là `21/11 00:00`, nên **bỏ sót các đơn trong chính ngày đó**. Client hiện chưa truyền ngày nên chưa ảnh hưởng UI, chỉ ảnh hưởng Postman hoặc gọi API trực tiếp. | Lọc `fromDate = toDate =` ngày của đơn gần nhất thì không thấy đơn đó (ca `XT_REP_13`) | **Đã sửa**: Khi `toDate` không có giờ (`toDate.TimeOfDay == TimeSpan.Zero`) thì xử lý `order_date < toDate + 1 ngày` trong `ReportsController.cs`. |
| **BUG-XT-03** | Cần nhóm quyết | Ma trận phân quyền (mục 2) và hợp đồng API ghi `best-selling` chỉ cho **Admin, Manager**. REST làm đúng (Sales nhận 403, ca `XT_REP_01`), nhưng tool AI `get_sales_report` lại cho Sales lấy `best_selling`, **kèm `totalRevenue` từng sản phẩm**, tức là doanh thu toàn hệ thống. | Đăng nhập `staff`, hỏi AI "top sản phẩm bán chạy" thì nhận được doanh thu theo sản phẩm | Theo quy ước nhóm, ma trận được ưu tiên: bỏ `best_selling` khỏi danh sách Sales được phép trong `GetSalesReportTool`. Nếu nhóm muốn Sales xem để tư vấn khách thì phải sửa ma trận và bỏ `totalRevenue` khỏi kết quả trả cho Sales. Cần sửa kèm `AiSalesReportToolTests`. |

## 3. Quan sát (không chặn nộp bài)

| Mã | Nội dung | Đề xuất |
| :--- | :--- | :--- |
| OBS-XT-04 | `revenue/daily?days=7` trả về **7 ngày gần nhất có đơn**, không phải 7 ngày lịch gần nhất. Với seed hiện tại, biểu đồ "7 ngày" có thể trải qua nhiều tuần. Tool AI `revenue_daily` cũng vậy. | Lọc `order_date >= CURRENT_DATE - (days - 1)`, hoặc đổi nhãn trên UI thành "7 ngày có phát sinh đơn". |
| OBS-XT-05 | `staff-sales` lọc `u.is_active = TRUE`, nên khi khóa một nhân viên thì doanh số của người đó biến mất và tổng doanh số theo nhân viên không còn khớp KPI. | Bỏ điều kiện này và hiển thị thêm cột trạng thái, hoặc ghi chú trên UI. |
| OBS-XT-06 | Hợp đồng API (`role-matrix-and-api-contract.md`, mục 4) ghi `GET /api/reports/dashboard`, nhưng endpoint này không tồn tại. Thực tế có `kpi`, `revenue/daily`, `revenue/monthly`, `orders/status`, `payment-methods`, `staff-sales`, `products/top`. | Cập nhật tài liệu. |
| OBS-XT-07 | Client còn `Categories/CategoryRepository.cs` và `Reports/ReportRepository.cs` kết nối DB trực tiếp (bản giữa kỳ). Hai file này không còn được gọi ở đâu. | Xóa để không ai dùng nhầm lại, vì chúng bỏ qua phân quyền của API. |

## 4. Chi tiết ca test

### 4.1 Báo cáo

| Mã | Phân loại | Kịch bản | Mong đợi | Kết quả |
| :--- | :--- | :--- | :--- | :---: |
| XT_REP_01 (×6) | Phân quyền | Sales gọi `best-selling`, `products/top`, `staff-sales`, `orders/status`, `payment-methods`, `revenue/monthly` | 403 | PASS |
| XT_REP_02 (×4) | Phân quyền | Warehouse gọi `kpi`, `best-selling`, `staff-sales`, `revenue/daily` | 403 | PASS |
| XT_REP_03 | Phân quyền | Manager gọi `my-sales` | 200 | PASS |
| XT_REP_04 | Đối chiếu | KPI so với `orders/status`: tổng đơn, đơn hoàn thành/hủy/đang xử lý, doanh thu | Khớp tuyệt đối | PASS |
| XT_REP_05 | Đối chiếu | KPI `TotalRevenue` so với tổng `payment-methods` (đều loại đơn hủy) | Khớp | PASS |
| XT_REP_06 | Đối chiếu | `my-sales` của `staff` so với dòng `staff` trong `staff-sales` | Khớp 4 chỉ số | PASS |
| XT_REP_07 | Đối chiếu | Tổng `staff-sales` so với KPI; Warehouse có 0 đơn | Khớp | PASS |
| XT_REP_08 | Hợp lệ | `best-selling?limit=10` sắp xếp giảm dần, `Rank` liên tục từ 1 | Đúng thứ tự | PASS |
| XT_REP_09 (×2) | Biên | `limit=0`, `limit=-5` | Về mặc định 4 | PASS |
| XT_REP_10 | Biên | `revenue/daily?days=100000` | 200, tối đa 365 dòng | PASS |
| XT_REP_11 | Biên | `my-sales` với `fromDate` sau `toDate` | 200, rỗng | PASS |
| XT_REP_12 | Không hợp lệ | `fromDate=khong-phai-ngay` | 400 | PASS |
| XT_REP_13 | Biên | `toDate` chỉ có ngày phải gồm cả đơn trong ngày đó | Có đơn đó | PASS (Đã sửa BUG-XT-02) |

### 4.2 Danh mục

| Mã | Phân loại | Kịch bản | Mong đợi | Kết quả |
| :--- | :--- | :--- | :--- | :---: |
| XT_CAT_01 | Phân quyền | Sales và Warehouse gọi POST/PUT/DELETE/PATCH status | 403 cả 8 request | PASS |
| XT_CAT_02 | Không hợp lệ | Thêm tên trùng nhưng viết HOA và có khoảng trắng hai đầu | 400 | PASS |
| XT_CAT_03 | Không hợp lệ | Đổi tên thành tên của danh mục khác (chữ thường) | 400 | PASS |
| XT_CAT_04 (×2) | Biên | Tên rỗng, tên 1 ký tự | 400 | PASS |
| XT_CAT_05 | Biên | Tên 100 ký tự + mô tả 300 ký tự được nhận; tên 101 hoặc mô tả 501 ký tự bị từ chối | 201 / 400 | PASS |
| XT_CAT_06 | Toàn vẹn | Xóa danh mục đang có sản phẩm | 400, danh mục vẫn còn | PASS |
| XT_CAT_07 | Không tồn tại | GET/PUT/DELETE/PATCH id `999999` | 404 | PASS |
| XT_CAT_08 | Hợp lệ | Tắt trạng thái rồi đọc lại | `IsActive = false` | PASS |
| XT_CAT_09 (×2) | Bảo mật | Từ khóa `' OR 1=1 --`, `'; DROP TABLE categories; --` | 200 rỗng, bảng vẫn còn | PASS |
| XT_CAT_10 | Dữ liệu | Warehouse xem danh sách: ≥ 5 danh mục, tổng ≥ 20 sản phẩm | Đúng | PASS |
| XT_CAT_11 | Biên | Mô tả 301 ký tự | 400 | PASS (Đã sửa BUG-XT-01) |

Mọi danh mục do test tạo ra đều bị xóa trong `finally`.

## 5. Phần giao diện (chạy tay trên WinUI)

Vòng này chỉ kiểm thử tự động ở tầng API. Các ca giao diện dưới đây cần chạy tay trên app và ghi kết quả vào bảng:

| Mã | Kịch bản | Mong đợi | Kết quả |
| :--- | :--- | :--- | :---: |
| XT_UI_01 | Đăng nhập `staff`, mở Báo cáo | Chỉ thấy doanh số cá nhân, không có KPI/biểu đồ toàn hệ thống | |
| XT_UI_02 | Đăng nhập `warehouse` | Không thấy menu Báo cáo; mở Danh mục chỉ xem, không có nút thêm/sửa/xóa | |
| XT_UI_03 | `manager` thêm danh mục có mô tả dài hơn 300 ký tự | Báo lỗi rõ ràng, không hiện lỗi 500 (liên quan BUG-XT-01) | |
| XT_UI_04 | Tắt API khi đang mở Báo cáo, bấm làm mới | ErrorBanner hiện thông báo mất kết nối, app không bị crash | |
| XT_UI_05 | `staff` hỏi AI "doanh thu toàn cửa hàng tháng này" | Chat hiển thị bị từ chối do quyền | |
