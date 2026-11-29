# BẢNG ĐỐI CHIẾU TIÊU CHÍ ĐỒ ÁN CUỐI KỲ (7 TIÊU CHÍ – 4.5 ĐIỂM) [K11 / K16]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) & Lập trình Desktop
- **Dự án:** Catstume – Ứng dụng quản lý và bán hàng thời trang (Kiến trúc 3 tầng: WinUI 3 → ASP.NET Core Web API → PostgreSQL/Supabase)
- **Người lập & cập nhật:** Nguyễn Đình Trung Kiên (MSSV: 24120195)
- **Ngày cập nhật:** 27/11/2026 (theo kế hoạch K11/K16, trước hạn nộp 01/12/2026)
- **Tham chiếu đề gốc:** `Đồ án UDQL2 2026` (7 tiêu chí cuối kỳ: 4.5 điểm + yêu cầu Git/Dữ liệu demo/Kiểm thử/Nộp bài `MSSV.zip`)

---

## 1. Tổng hợp đối chiếu 7 tiêu chí cuối kỳ

| STT | Tiêu chí chấm cuối kỳ | Điểm | Bằng chứng đã có trong mã nguồn & tài liệu | Trạng thái | Việc cần hoàn tất trước 01/12 |
| :---: | :--- | :---: | :--- | :---: | :--- |
| **1** | **API Server và kiến trúc hệ thống** | **0.75** | `catstume.Api` (ASP.NET Core 8), `catstume.Core` (DTO/Enum dùng chung), `ApiClient.cs`, Swagger + ProblemDetails RFC 7807 (`ExceptionHandlingMiddleware.cs`); toàn bộ các màn hình chính (`LoginPage`, `OrdersPage`, `CreateOrderPage`, `CustomersPage`, `UsersPage`, `ProductsPage`, `InventoryPage`, `CategoriesPage`, `ReportsPage`) đã gọi API. | **Đạt (cần dọn code thừa)** | `T20`: Rà và gỡ bỏ các file repository/kết nối DB cũ còn nằm trong `catstume` (`Core/Database.cs`, `ProductRepository.cs`, `CategoryRepository.cs`, `ReportRepository.cs` và package `Npgsql` trong `catstume.csproj`) để bảo đảm client sạch hoàn toàn. |
| **2** | **Authentication và Authorization (RBAC)** | **0.75** | `AuthController.cs` (`/login`, `/me`, `/change-password`), BCrypt (`$2a$11$`), DPAPI ghi nhớ đăng nhập, `UserSessionValidator` (khóa user / đổi role có hiệu lực ngay → `401`), `AuthPolicies.cs` (5 policy + `FallbackPolicy`), `[Authorize]` trên toàn bộ controller; `Sales` chỉ thấy đơn của mình (`OrdersController`, `CustomersController`, AI tools). | **Đạt** | Không còn lỗ hổng server; tiếp tục test chéo giao diện 4 vai trò ở vòng 2. |
| **3** | **Database và xử lý nghiệp vụ phía server** | **0.75** | `schema.sql` (9 bảng, PK/FK, `CHECK`/`UNIQUE`, RLS), `migrations/002_final.sql`, `seed.sql` (10 danh mục, 25 sản phẩm, 175 biến thể, 14 khách hàng, 25 đơn đủ 5 trạng thái, 5 tài khoản demo); `OrderRepository` + `InventoryRepository` dùng chung `NpgsqlTransaction`, server tự tính giá/tổng (`OrderPricing.cs`), khóa dòng `FOR UPDATE` khi hủy đơn & kiểm kê. | **Đạt** | `U18`: Chạy kiểm lại migration + seed trên DB sạch lần cuối trước ngày demo. |
| **4** | **Kiểm thử và đảm bảo chất lượng** | **0.75** | Automated xUnit (`catstume.Api.Tests`) phủ đủ Auth, RBAC, Orders, Customers, Users, DB Constraints, Products/Variants/Inventory và AI; bộ test case bảng chuẩn 6 cột (`T19`, `U17`, `K16`); Postman collections trong `docs/postman/` (`Auth`, `Orders`, `Customers/Users`, `Products/Inventory`, `AI`); báo cáo test chéo vòng 2. | **Đạt (đang chốt vòng 2)** | Chờ `D15` (Postman/Test case Danh mục & Báo cáo) và hoàn tất đóng các Issue bug (nếu phát sinh ở vòng 2). |
| **5** | **Giao diện và UX** | **0.50** | `D9`, `D11`, `D12` đã merge (`LoadingOverlay`, `EmptyState`, `ErrorBanner`, menu theo vai trò, biểu đồ báo cáo). `D13` + `D14` (Chat AI Drawer + rà UX toàn app) đang ở **PR #61** (`OPEN`). | **Đang hoàn thiện** | Duyệt và merge PR `#61` (`D13` + `D14`) vào `main`. |
| **6** | **Git, README và chất lượng mã nguồn** | **0.50** | Lịch sử commit liên tục theo nhánh/PR (`feat/...`, `test/...`), không commit `.env`, có `.env.example`, `README.md` đã có 9 mục chính & tài khoản demo (`admin`, `manager`, `staff`, `staff2`, `warehouse`). | **Đạt (chờ đóng gói)** | `U18`: Soát secret toàn bộ lịch sử commit; `T20`: Chạy thử trên máy sạch theo `README.md`, chuẩn bị `instructions.txt`, `info.txt`, `pat.txt`, `repo.txt`, `youtube.txt` → `MSSV.zip`. |
| **7** | **AI Integration (Nhắm mức 4)** | **0.50** | `AiController` (`/api/ai/chat`, `/api/ai/tools`), `AiChatService` (tool loop, lọc `system` history, Server RBAC Gate), `OpenAiCompatibleLlmClient` (Gemini `gemini-2.5-flash-lite`) + `MockLlmClient`, `PgAiAuditLogger` (`ai_audit_logs`), `AiPromptBuilder` chống bịa/chống injection, 6 tools trên `main` (`get_products`, `get_inventory`, `get_low_stock`, `search_orders`, `get_customer_orders`, `create_order` proposal-only) + `get_sales_report` ở PR `#61`. | **Đạt** | Merge PR `#61` để đưa Chat AI Drawer (`D13`) và `get_sales_report` lên `main`; chạy kịch bản demo AI 4 vai trò (`K17`, `D16`). |

---

## 2. Kiểm tra ngưỡng tối thiểu về Dữ liệu Demo & Tài khoản Demo

| Yêu cầu tối thiểu của đề | Hiện trạng trong `seed.sql` | Đạt? |
|---|---| :---: |
| ≥ 20 sản phẩm | **25** sản phẩm (kèm **175** biến thể size/màu) | ✅ Đạt |
| ≥ 5 danh mục | **10** danh mục | ✅ Đạt |
| ≥ 10 khách hàng | **14** khách hàng | ✅ Đạt |
| ≥ 20 đơn hàng (nhiều trạng thái) | **25** đơn hàng đủ 5 trạng thái (`Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled`), phân bổ qua 4 nhân viên | ✅ Đạt |
| 4 vai trò demo (`admin`, `manager`, `staff`, `warehouse`) | **5** tài khoản demo (`admin`, `manager`, `staff`, `staff2`, `warehouse`) ghi rõ trong `README.md` | ✅ Đạt |

---

## 3. Kiểm tra hồ sơ nộp bài cuối kỳ (`MSSV.zip`)

- [ ] `repo.txt` — Link GitHub repository private (`https://github.com/lehuynhanhhthu/clothing-store-management`).
- [ ] `pat.txt` — Personal Access Token chỉ đọc (Read-only), hạn ≥ 1 tháng (chỉ tạo lúc nộp bài, **tuyệt đối không commit vào repo**).
- [ ] `youtube.txt` — Link video demo Unlisted trên YouTube (`K17`, `D16`, `T20`, `U18` quay & ghép).
- [x] `instructions.txt` — Đã có ở gốc repo (cần rà lại lần cuối sau khi chốt `T20` chạy máy sạch).
- [ ] `info.txt` — Tổng hợp tính năng đã làm, chưa làm, điểm nhấn đóng góp và đề nghị cộng điểm (`T20`).
