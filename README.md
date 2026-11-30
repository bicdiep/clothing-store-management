# ỨNG DỤNG QUẢN LÝ VÀ BÁN HÀNG THỜI TRANG – CATSTUME

---

## 1. Tên đồ án và loại cửa hàng

* **Tên đồ án:** Ứng dụng quản lý và bán hàng thời trang (Catstume)
* **Loại cửa hàng:** Cửa hàng bán quần áo nhỏ và phụ kiện thời trang (túi tote, mũ)
* **Chủ đề đồ án:** Nhóm chủ đề số cuối MSSV 3, 4 (Cửa hàng quần áo, balo, túi xách)
* **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) & Lập trình Desktop – Trường Đại học Khoa học Tự nhiên, ĐHQG-HCM

---

## 2. Mô tả ngắn về ứng dụng

**Catstume** là ứng dụng desktop hiện đại hỗ trợ toàn diện công tác quản trị và vận hành bán lẻ cho cửa hàng thời trang:
* **Đối tượng sử dụng:** Chủ cửa hàng (Admin), Quản lý cửa hàng, Thu ngân/Nhân viên bán hàng tại quầy và Nhân viên quản lý kho.
* **Giải quyết bài toán thực tế:**
  1. Quản lý chi tiết sản phẩm thời trang theo đa biến thể (**Kích thước / Size** $\times$ **Màu sắc / Color**), kiểm soát số lượng tồn kho chính xác tới từng biến thể riêng biệt.
  2. Tối ưu tốc độ bán hàng tại quầy: Tạo đơn nhanh, tính tiền tự động, trừ tồn kho tức thời trong cùng một **Database Transaction** an toàn chống thất thoát và chống bán âm.
  3. Theo dõi chặt chẽ vòng đời đơn hàng qua 4 trạng thái, hỗ trợ hủy đơn hoàn tồn kho tự động và ghi nhận lịch sử biến động kho (`stock_movements`).
  4. Quản lý thông tin khách hàng, lưu trữ lịch sử mua sắm và cung cấp báo cáo thống kê doanh thu theo ngày/tháng hỗ trợ ra quyết định kinh doanh.

---

## 3. Danh sách chức năng chính

### Giai đoạn giữa kỳ (Mô hình một Admin, kết nối trực tiếp Database Server) – [Đã hoàn thành 100%]:

- [x] **Quản lý sản phẩm & biến thể:** Thêm, sửa, ngưng bán, tìm kiếm theo tên, lọc theo danh mục và khoảng giá; quản lý biến thể size/màu, kiểm tra chống trùng lặp, quản lý mã SKU và ảnh sản phẩm trên cloud.
- [x] **Quản lý danh mục:** Thêm, sửa, tìm kiếm danh mục sản phẩm; ràng buộc toàn vẹn chặn xóa danh mục đang có sản phẩm liên kết.
- [x] **Quản lý khách hàng:** Thêm mới, cập nhật, ngưng hoạt động (soft-delete), ràng buộc số điện thoại duy nhất, tra cứu lịch sử mua hàng và tổng chi tiêu lũy kế.
- [x] **Tạo & Quản lý đơn hàng:** Lập đơn tại quầy, chọn khách hàng, chọn biến thể, tự động tính tiền từng dòng và tổng tiền đơn, kiểm tra tồn kho khả dụng trước khi thanh toán.
- [x] **Xử lý giao dịch an toàn (Transaction):** Lưu đơn hàng, chi tiết đơn và trừ số lượng tồn kho trong một transaction duy nhất; rollback sạch sẽ khi có lỗi.
- [x] **Theo dõi trạng thái đơn hàng & Hủy đơn:** Chuyển trạng thái chuẩn 4 bước (`Pending` $\rightarrow$ `Confirmed` $\rightarrow$ `Shipping` $\rightarrow$ `Completed`); hủy đơn chưa hoàn tất kèm cơ chế tự động hoàn trả tồn kho và lưu vết lý do.
- [x] **Tra cứu & Lọc đơn hàng:** Lọc theo 6 tab trạng thái, lọc theo khoảng ngày linh hoạt (xử lý trọn vẹn mốc 23:59:59 của ngày kết thúc), tìm kiếm theo tên hoặc số điện thoại khách hàng.
- [x] **Quản lý kho hàng & Biến động:** Nhập hàng, điều chỉnh kiểm kê thực tế, theo dõi lịch sử biến động kho (`stock_movements`) và cảnh báo sản phẩm sắp hết hàng.
- [x] **Báo cáo & Thống kê:** Doanh thu theo ngày và theo tháng (loại trừ đơn hủy), biểu đồ phân bổ trạng thái đơn hàng, top sản phẩm bán chạy và Dashboard tổng quan.
- [x] **Xuất hóa đơn bán lẻ:** Xuất hóa đơn đơn hàng ra định dạng HTML chuyên nghiệp sẵn sàng in ấn.

### Giai đoạn cuối kỳ:

- [x] **Kiến trúc 3 tầng (3-Tier):** Tách riêng API Server (ASP.NET Core RESTful Web API), Client không truy cập trực tiếp Database ([tài liệu kiến trúc](docs/architecture-3-tier.md), [danh sách endpoint](docs/api-endpoints.md)).
- [x] **Đăng nhập & Xác thực:** JWT có hạn, mật khẩu băm BCrypt, ghi nhớ đăng nhập bằng DPAPI, đổi mật khẩu, khóa tài khoản có hiệu lực ngay.
- [x] **Phân quyền theo vai trò (RBAC):** Kiểm tra quyền hạn chặt chẽ ở phía Server cho 4 vai trò: Admin, Quản lý, Nhân viên bán hàng, Nhân viên kho.
- [ ] **Quy trình Đổi/Trả hàng:** *Chưa thực hiện* (ngoài phạm vi đã chốt của nhóm); đơn đã hoàn tất hiện chưa hỗ trợ đổi/trả.
- [x] **Kiểm thử tự động (Automated Testing):** Unit test, integration test (xUnit + WebApplicationFactory), bảng test case và Postman collection (xem [báo cáo chất lượng](docs/quality-report-final.md)).
- [x] **Tích hợp Trí tuệ nhân tạo (AI Integration):** AI hỗ trợ Quản lý phân tích doanh thu qua API; AI hỗ trợ Nhân viên tư vấn chọn đồ theo ngân sách của khách.

---

## 4. Kiến trúc hệ thống

### Giai đoạn Báo cáo tiến độ Giữa kỳ (Mô hình 2 Tầng):
```
Ứng dụng WinUI 3 Desktop (Client)  ──[Npgsql TCP/SSL]──>  PostgreSQL Database Server (Supabase Cloud)
```
* Client kết nối trực tiếp đến PostgreSQL Server thông qua thư viện Npgsql.
* Cấu hình kết nối được tách biệt trong biến môi trường hoặc file `.env` (bảo vệ bằng `.gitignore`).
* Chi tiết thiết kế xem tại: [`docs/system-analysis-and-design.md`](docs/system-analysis-and-design.md) *(Lưu ý: Tài liệu hoàn thành ở Task T9, đồng bộ sau khi merge PR T9)*.

### Giai đoạn Cuối kỳ (Mô hình 3 Tầng hoàn chỉnh, đã triển khai):
```
Ứng dụng Client (WinUI 3)  ──[HTTPS / JSON / JWT]──>  API Server (ASP.NET Core)  ──>  Database Server
```

### Cấu trúc thư mục mã nguồn:
```
clothing-store-management/
├── catstume/                      # Solution và mã nguồn
│   ├── catstume.Api/              # Tầng 2: ASP.NET Core Web API (Controllers, Services, Repositories, JWT, RBAC, AI)
│   ├── catstume.Core/             # DTO và Enum dùng chung giữa Client và API
│   ├── catstume.Api.Tests/        # xUnit: unit test và integration test
│   ├── catstume/                  # Tầng 1: ứng dụng WinUI 3
│   │   ├── Core/                  # Cấu hình AppConfig, kết nối Database, Theme
│   │   ├── Shared/                # Thành phần UI dùng chung, DialogHelper, Validation
│   │   ├── Products/              # Nghiệp vụ Sản phẩm, Biến thể và Quản lý Kho (Kiên)
│   │   ├── Categories/            # Quản lý Danh mục sản phẩm (Diệp)
│   │   ├── Customers/             # Quản lý Khách hàng và Lịch sử mua hàng (Uyên)
│   │   ├── Orders/                # Quản lý Đơn hàng, Bán hàng, Trạng thái (Thư)
│   │   ├── Reports/               # Thống kê doanh thu, Báo cáo và Dashboard (Diệp)
│   │   └── database/              # Scripts CSDL: schema.sql (9 bảng), seed.sql (5 tài khoản, 25 SP, 10 DM, 14 KH, 25 đơn)
│   └── catstume.sln               # Visual Studio Solution
└── docs/                          # Tài liệu phân tích, đặc tả và test cases
    ├── system-analysis-and-design.md  # Tài liệu phân tích nghiệp vụ & thiết kế hệ thống (T9)
    ├── architecture-3-tier.md     # Kiến trúc 3 tầng cuối kỳ (T20)
    ├── api-endpoints.md           # Danh sách endpoint và quyền (T20)
    ├── role-matrix-and-api-contract.md  # Ma trận 4 vai trò và API contract
    ├── quality-report-final.md    # Báo cáo chất lượng tổng hợp (T20)
    ├── postman/                   # Postman collection Auth và Orders
    ├── test-cases/                # Bảng kịch bản kiểm thử (Test cases) của cả 4 phân hệ
    └── use-cases/                 # Đặc tả chi tiết các Use Case chính
```

---

## 5. Công nghệ sử dụng

| Thành phần | Công nghệ / Thư viện | Ghi chú |
|---|---|---|
| **Ngôn ngữ lập trình** | C# 12 / .NET 8.0 | Nền tảng hiện đại, hiệu năng cao |
| **Giao diện Desktop (UI)** | WinUI 3 (Windows App SDK 2.x) | Giao diện Fluent Design chuẩn Windows 11 |
| **API Server** | ASP.NET Core 8 Web API, Swagger | Cổng duy nhất tới database; ProblemDetails RFC 7807 |
| **Xác thực / Phân quyền** | JWT Bearer, BCrypt.Net, policy RBAC 4 vai trò | Mật khẩu băm BCrypt cost 11; DPAPI ghi nhớ đăng nhập ở client |
| **Kiểm thử** | xUnit, WebApplicationFactory, Postman | `dotnet test catstume/catstume.Api.Tests` |
| **Trợ lý AI** | Gemini (OpenAI-compatible) hoặc chế độ `mock` | Công cụ bị chặn theo vai trò, ghi `ai_audit_logs` |
| **Hệ quản trị CSDL** | PostgreSQL 15 | Triển khai trên nền tảng Supabase Cloud |
| **Thư viện kết nối CSDL** | Npgsql 8.x | ADO.NET Data Provider chính thức cho PostgreSQL |
| **Quản lý mã nguồn** | Git & GitHub | Quy trình Git Flow (feature branch, Pull Request review) |
| **Công cụ phát triển (IDE)**| Visual Studio 2022 (v17.10+) | Workload: *.NET Desktop Development* |

---

## 6. Hướng dẫn cài đặt và chạy chương trình

### Yêu cầu môi trường:
* Hệ điều hành: **Windows 10 (bản 1809 trở lên) hoặc Windows 11**.
* Công cụ: **Visual Studio 2022** (khuyến nghị bản 17.10 trở lên).
* Thành phần Visual Studio bắt buộc:
  * Workload **.NET Desktop Development** (Phát triển ứng dụng máy tính .NET).
  * Gói tùy chọn: **Windows App SDK C# Templates**.

### Các bước cài đặt và chạy ứng dụng:

1. **Clone repository về máy:**
   ```bash
   git clone https://github.com/lehuynhanhhthu/clothing-store-management.git
   cd clothing-store-management
   ```

2. **Cấu hình biến môi trường kết nối CSDL:**
   * Tạo bản sao file `.env` từ file mẫu `.env.example`:
     ```bash
     copy .env.example .env
     ```
   * Mở file `.env` và điền thông số kết nối Database Server Supabase của bạn (xem hướng dẫn chi tiết ở Mục 7).

3. **Mở dự án và Chạy chương trình:**
   * Mở file solution `catstume/catstume.sln` bằng Visual Studio 2022.
   * Chờ Visual Studio tự động khôi phục các gói NuGet (Npgsql, Windows App SDK...).
   * Chọn project khởi động: **`catstume (Package)`** hoặc **`catstume`**, cấu hình **`Debug`** hoặc **`Release`**, nền tảng **`x64`**.
   * Nhấn phím **`F5`** (hoặc nút **Start Debugging**) để biên dịch và trải nghiệm ứng dụng.

### Cấu hình Backend API & Trợ lý AI (LLM API Key cho thành viên BE):

1. **Khởi chạy máy chủ Web API (`catstume.Api`):**
   ```powershell
   dotnet run --project catstume/catstume.Api
   ```
   Sau khi chạy thành công, mở Swagger UI tại **`http://localhost:5000/swagger`** (dùng `POST /api/auth/login` lấy JWT và dán vào nút **Authorize**).

2. **Cách lấy khóa API Google Gemini miễn phí (dùng cho `/api/ai/chat`):**
   1. Truy cập Google AI Studio: [https://aistudio.google.com/apikey](https://aistudio.google.com/apikey) và đăng nhập bằng tài khoản Google.
   2. Bấm **Create API key** (tạo dự án mới hoặc chọn dự án Google Cloud sẵn có) rồi sao chép khóa vừa sinh.
   3. Mở file `.env` ở thư mục gốc repository (tạo từ `.env.example`) và thêm cấu hình sau:
      ```env
      LLM_PROVIDER=openai-compatible
      LLM_BASE_URL=https://generativelanguage.googleapis.com/v1beta/openai/chat/completions
      LLM_API_KEY=<dán_khóa_gemini_của_bạn_vào_đây>
      LLM_MODEL=gemini-2.5-flash-lite
      LLM_TIMEOUT_SECONDS=30
      LLM_MAX_TOOL_ITERATIONS=5
      ```
   4. Khởi động lại `catstume.Api` để nạp biến mới.

3. **Lưu ý quan trọng dành cho thành viên BE:**
   * **Không chặn khởi động khi chưa có key:** Nếu bạn chỉ làm các module khác (Đơn hàng, Khách hàng, Báo cáo...) mà chưa điền `LLM_API_KEY`, `catstume.Api` vẫn khởi động bình thường; chỉ khi gọi `POST /api/ai/chat` ở chế độ thật mới trả `503 Service Unavailable`.
   * **Chế độ Mock để test/review không cần API key & không cần mạng:** Đặt `LLM_PROVIDER=mock` trong `.env` (hoặc `$env:LLM_PROVIDER="mock"` trong PowerShell). Toàn bộ luồng tool-calling, Server RBAC Gate, Audit Hook và truy vấn dữ liệu thật từ DB vẫn chạy đầy đủ.
   * **Dự phòng khi Gemini chạm hạn mức miễn phí (429):** Chỉ cần đổi 3 biến trong `.env` sang Groq (`LLM_BASE_URL=https://api.groq.com/openai/v1/chat/completions`, `LLM_MODEL=llama-3.3-70b-versatile`, `LLM_API_KEY=<groq_key>`) mà không cần sửa code.
   * **Bảo mật tuyệt đối:** Không bao giờ commit `.env`, không hardcode `LLM_API_KEY` vào mã nguồn, không dán khóa vào Issue/PR/nhóm chat công khai.
   * Hướng dẫn chi tiết cách gắn thêm AI Tool (`IAiTool`) và ghi `ai_audit_logs` (`IAiAuditLogger`) xem tại [`docs/ai-core-guide.md`](docs/ai-core-guide.md).

---

## 7. Cấu hình Database

Ứng dụng kết nối trực tiếp tới một database PostgreSQL trên Supabase. Hai script cần dùng nằm ở [`catstume/catstume/database/`](catstume/catstume/database/):

| File | Nội dung |
|---|---|
| [`schema.sql`](catstume/catstume/database/schema.sql) | Tạo 9 bảng (7 bảng nghiệp vụ + `users`, `ai_audit_logs`), khóa chính/khóa ngoại, ràng buộc `CHECK`/`UNIQUE`, index và bật RLS |
| [`seed.sql`](catstume/catstume/database/seed.sql) | Nạp dữ liệu demo: 5 tài khoản demo, 10 danh mục, 25 sản phẩm kèm biến thể, 14 khách hàng, 25 đơn hàng (đủ 5 trạng thái, do 4 nhân viên lập), lịch sử kho |
| [`migrations/002_final.sql`](catstume/catstume/database/migrations/002_final.sql) | Chỉ dùng để nâng cấp DB giữa kỳ (7 bảng) lên cuối kỳ; chạy trước `seed.sql` |

### 1. Tạo project Supabase

1. Vào [supabase.com](https://supabase.com) và đăng nhập (có thể dùng tài khoản GitHub).
2. Chọn **New project**, đặt tên (ví dụ `catstume`), chọn region gần Việt Nam (Singapore).
3. Đặt **Database Password** và **lưu lại ngay** (Supabase không cho xem lại, chỉ cho đặt lại).
4. Đợi project tạo xong (khoảng 1–2 phút). Không cần tạo database riêng vì Supabase đã có sẵn database `postgres`.

> Nếu nhóm đã có sẵn project Supabase dùng chung, **bỏ qua bước này**: xin thông tin kết nối từ trưởng nhóm và đi thẳng tới bước 4. Không chạy lại `schema.sql` hay `seed.sql` trên database chung khi chưa báo cả nhóm (xem cảnh báo bên dưới).

### 2. Tạo bảng (`schema.sql`)

1. Trong Supabase mở **SQL Editor** → **New query**.
2. Mở file `catstume/catstume/database/schema.sql`, sao chép toàn bộ nội dung, dán vào editor rồi bấm **Run**.
3. Vào **Table Editor** và kiểm tra có đủ 9 bảng: `categories`, `products`, `product_variants`, `customers`, `orders`, `order_items`, `stock_movements`, `users`, `ai_audit_logs`.

### 3. Nạp dữ liệu demo (`seed.sql`)

1. **New query** mới, dán toàn bộ nội dung `catstume/catstume/database/seed.sql`, bấm **Run**.
2. Script chạy trong một transaction và tự kiểm tra dữ liệu ở cuối. Nếu có lỗi, toàn bộ bị rollback và không có dữ liệu nào được nạp dở.
3. Kiểm tra nhanh bằng query sau, kết quả đúng là **10 – 25 – 14 – 25 – 5**:

```sql
SELECT (SELECT COUNT(*) FROM categories) AS danh_muc,
       (SELECT COUNT(*) FROM products)   AS san_pham,
       (SELECT COUNT(*) FROM customers)  AS khach_hang,
       (SELECT COUNT(*) FROM orders)     AS don_hang,
       (SELECT COUNT(*) FROM users WHERE username IN ('admin','manager','staff','staff2','warehouse')) AS tai_khoan_demo;
```

> ⚠️ **Cảnh báo mất dữ liệu:**
> - `schema.sql` **xóa toàn bộ bảng cũ rồi tạo lại**.
> - `seed.sql` **xóa sạch dữ liệu** trong 7 bảng nghiệp vụ (`TRUNCATE`) rồi nạp lại, đồng thời **đặt lại 5 tài khoản demo** về mật khẩu mặc định (tài khoản khác giữ nguyên).
>
> Chỉ chạy trên database demo/cá nhân. Thứ tự đúng khi cài mới: `schema.sql` trước, `seed.sql` sau (không cần chạy lại `schema.sql` khi chỉ muốn nạp lại dữ liệu mẫu). DB tạo từ giai đoạn giữa kỳ: chạy `migrations/002_final.sql` trước rồi mới chạy `seed.sql`.

### 4. Lấy thông tin kết nối

1. Bấm nút **Connect** ở đầu trang project Supabase.
2. Chọn kiểu **Session pooler** (host dạng `aws-0-...pooler.supabase.com`, port `5432`). **Không dùng "Direct connection"** vì mặc định dùng IPv6, nhiều mạng không kết nối được.
3. Ghi lại: host, port, database (`postgres`), user (dạng `postgres.<project-ref>`) và password.

### 5. Cấu hình ứng dụng (file `.env`)

1. Ở thư mục gốc của repo, sao chép `.env.example` thành `.env`:
   ```bash
   copy .env.example .env
   ```
2. Mở `.env` và điền thông tin thật vừa lấy ở bước 4:

| Biến | Giá trị mẫu | Bắt buộc | Ý nghĩa |
|---|---|:---:|---|
| `DB_HOST` | `aws-0-xxx.pooler.supabase.com` | Có | Địa chỉ máy chủ CSDL |
| `DB_PORT` | `5432` | Không | Cổng kết nối (mặc định `5432` nếu bỏ trống) |
| `DB_NAME` | `postgres` | Có | Tên database |
| `DB_USER` | `postgres.xxxxxxxxxxxx` | Có | Tên đăng nhập (phải có phần `postgres.<project-ref>` khi dùng pooler) |
| `DB_PASSWORD` | *(mật khẩu của bạn)* | Có | Mật khẩu database |
| `DB_TIMEOUT` | `5` | Không | Thời gian chờ kết nối, tính bằng giây (mặc định `5`) |

Lưu ý:
- Ứng dụng luôn bật SSL (`SslMode=Require`) nên không cần cấu hình biến SSL.
- Ứng dụng tìm `.env` bằng cách đi từ thư mục chạy (`binDebug...`) lên các thư mục cha, nên đặt `.env` ở thư mục gốc repo là đủ. Biến môi trường của Windows (nếu có) được ưu tiên hơn `.env`.
- Sau khi sửa `.env`, tắt và chạy lại ứng dụng.

> ⚠️ **BẢO MẬT:** `.env` chứa mật khẩu thật và đã nằm trong `.gitignore`. Tuyệt đối không commit file này lên GitHub. Mật khẩu của nhóm nhận từ trưởng nhóm qua kênh riêng, không đăng vào issue, chat chung hay commit.

### 6. Kiểm tra ứng dụng đã kết nối được

Chạy ứng dụng (`F5`), vào mục **Khách hàng** hoặc **Sản phẩm**: nếu hiện danh sách dữ liệu mẫu (ví dụ 14 khách hàng) là kết nối thành công. Nếu hiện hộp thoại lỗi, xem bảng bên dưới.

### 7. Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| `Thiếu cấu hình 'DB_...'` | Chưa có file `.env` hoặc thiếu biến bắt buộc. Kiểm tra `.env` nằm ở thư mục gốc repo và đã điền đủ |
| Không kết nối được / hết thời gian chờ | Dùng **Session pooler** thay vì Direct connection; kiểm tra mạng; thử tăng `DB_TIMEOUT` |
| `password authentication failed` | Sai mật khẩu, hoặc `DB_USER` thiếu phần `postgres.<project-ref>` |
| Project báo **Paused** | Gói free tự tạm dừng sau 7 ngày không dùng: vào dashboard Supabase và bấm **Restore** |
| `relation "..." does not exist` | Chưa chạy `schema.sql` (hoặc chạy sai database) |
| Danh sách trống sau khi cài | Chưa chạy `seed.sql` hoặc chạy bị lỗi và đã rollback: chạy lại và đọc thông báo lỗi |
| Lỗi trùng khóa khi tự thêm dòng sau khi seed | Không tự ghi cột id; để database tự sinh (`IDENTITY`) |

### 8. Quy ước làm việc với database

- Mọi thay đổi cấu trúc bảng phải sửa `schema.sql` qua Pull Request và được duyệt, không sửa trực tiếp trên giao diện Supabase.
- Giá trị hợp lệ của các cột trạng thái:
  - Trạng thái đơn: `Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled`.
  - Trạng thái sản phẩm: `Active`, `Inactive`.
  - Lý do biến động tồn kho: `Import`, `Sale`, `CancelOrder`, `Adjustment`.
  - Phương thức thanh toán: `Cash`, `Transfer`, `Card`.
- Khách hàng demo số 13 chưa có đơn hàng (dùng để thử xóa hẳn), số 14 đang ở trạng thái ngưng.
- Đơn demo D001–D025 (`order_id` 1–25): `staff` lập 9 đơn, `staff2` 7, `manager` 5, `admin` 4; `warehouse` không lập đơn. 5 đơn tháng 11/2026 để báo cáo tháng hiện tại có dữ liệu.

---

## 8. Tài khoản demo và vai trò tương ứng

### Giai đoạn Báo cáo tiến độ Giữa kỳ:
* Ứng dụng vận hành theo mô hình **Một Admin (Toàn quyền quản trị)**. Người dùng có thể thao tác trực tiếp mọi phân hệ: Quản lý sản phẩm, Danh mục, Khách hàng, Bán hàng tạo đơn, Quản lý kho và Xem thống kê doanh thu.

### Giai đoạn Cuối kỳ (Phân quyền RBAC 4 vai trò, đã áp dụng ở server):

| Vai trò (Role) | Tài khoản demo | Mật khẩu | Phạm vi quyền hạn thực tế |
|---|---|---|---|
| **Admin** | `admin` | `Admin@123` | Toàn quyền cấu hình hệ thống, quản lý tài khoản người dùng, xem toàn bộ dữ liệu |
| **Quản lý (Manager)** | `manager` | `Manager@123` | Quản lý bán hàng, duyệt đơn, xem toàn bộ báo cáo doanh thu & Dashboard KPI |
| **Nhân viên bán hàng (Staff)** | `staff` | `Staff@123` | Tạo đơn hàng tại quầy, tra cứu biến thể, quản lý thông tin khách hàng (Không xem doanh thu tổng) |
| **Nhân viên bán hàng 2 (Staff)** | `staff2` | `Staff2@123` | Như `staff`; dùng để demo Sales chỉ thấy đơn do chính mình lập |
| **Nhân viên kho (Warehouse)** | `warehouse` | `Warehouse@123` | Nhập hàng, điều chỉnh kiểm kê, theo dõi biến động tồn kho (Không sửa giá sản phẩm) |

---

## 9. Thông tin thành viên nhóm thực hiện

| STT | Họ và tên | MSSV | Username GitHub | Nhóm tính năng phụ trách chính |
|:---:|---|:---:|:---:|---|
| 1 | **Lê Huỳnh Anh Thư** *(Leader)* | **24120226** | [`lehuynhanhhthu`](https://github.com/lehuynhanhhthu) | **Nền tảng & Đơn hàng:** Khung project, Transaction tạo đơn & trừ kho, Vòng đời trạng thái, Hủy đơn hoàn kho, Bộ lọc đơn, Tài liệu phân tích hệ thống (T1–T20, TR) |
| 2 | **Nguyễn Thanh Hạ Uyên** | **24120243** | [`nguyenthanhhuyen`](https://github.com/nguyenthanhhuyen) | **CSDL & Khách hàng:** Thiết kế schema ERD, Dữ liệu demo seed.sql, CRUD Khách hàng, Lịch sử mua sắm, Xuất hóa đơn in ấn (U1–U10) |
| 3 | **Nguyễn Đình Trung Kiên** | **24120195** | [`tkien-ngdinh`](https://github.com/tkien-ngdinh) | **Sản phẩm & Tồn kho:** Quản lý sản phẩm, Biến thể Size/Màu, Nhập hàng, Kiểm kê tồn, Lịch sử biến động kho, Đối chiếu 7 tiêu chí (K1–K10) |
| 4 | **Dương Thị Bích Diệp** | **24120247** | [`bicdiep`](https://github.com/bicdiep) | **Giao diện & Thống kê:** Cửa sổ chính navigation, UI dùng chung, CRUD Danh mục, Thống kê doanh thu theo ngày/tháng, Dashboard KPI, Kịch bản demo (D1–D8) |

---

*Kiểm thử: chạy `dotnet test catstume/catstume.Api.Tests` (cần `.env` kết nối DB đã seed). Danh sách endpoint: [docs/api-endpoints.md](docs/api-endpoints.md). Quy ước làm việc nhóm, quy trình rẽ nhánh và kiểm thử xem chi tiết tại [CONTRIBUTING.md](CONTRIBUTING.md).*
