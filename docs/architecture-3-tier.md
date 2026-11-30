# TÀI LIỆU KIẾN TRÚC 3 TẦNG – CATSTUME

> **Dự án:** Catstume – Ứng dụng quản lý và bán hàng thời trang
> **Giai đoạn:** Cuối kỳ (kiến trúc 3 tầng, có đăng nhập JWT và phân quyền RBAC)
> **Người biên soạn:** Lê Huỳnh Anh Thư (Leader) – Task T20
> **Tài liệu liên quan:** [Danh sách endpoint](api-endpoints.md) · [Ma trận quyền và API contract](role-matrix-and-api-contract.md) · [Hướng dẫn ApiClient](api-client-guide.md) · [Phân tích và thiết kế hệ thống](system-analysis-and-design.md)

---

## 1. Tổng quan

Giữa kỳ, ứng dụng WinUI 3 nối thẳng vào PostgreSQL (2 tầng). Cuối kỳ, hệ thống tách thành 3 tầng. Ứng dụng desktop không còn giữ chuỗi kết nối database; mọi thao tác đi qua Web API.

```mermaid
flowchart LR
    subgraph T1 ["Tầng 1 - Presentation (catstume)"]
        UI["WinUI 3: Page, Dialog, ViewModel"]
        AC["ApiClient: gắn JWT, xử lý 401/403, mất mạng"]
        UI --> AC
    end
    subgraph T2 ["Tầng 2 - Application (catstume.Api)"]
        MW["Middleware: JWT, ProblemDetails, RBAC policy"]
        CT["Controllers"]
        SV["Services: AuthService, TokenService, OrderPricing, AI"]
        RP["Repositories (Npgsql, Transaction)"]
        MW --> CT --> SV --> RP
        CT --> RP
    end
    subgraph T3 ["Tầng 3 - Data (PostgreSQL / Supabase)"]
        DB[("9 bảng, ràng buộc, RLS")]
    end
    CORE["catstume.Core: DTO và Enum dùng chung"]
    AC -- "HTTP / JSON, Authorization: Bearer" --> MW
    RP -- "Npgsql, SSL Require" --> DB
    UI -.-> CORE
    CT -.-> CORE
```

| Tầng | Project | Trách nhiệm | Không được làm |
|---|---|---|---|
| 1. Giao diện | `catstume/catstume` (WinUI 3) | Hiển thị, nhập liệu, kiểm tra dữ liệu sơ bộ, ẩn/hiện menu theo vai trò | Kết nối database; coi việc ẩn nút là bảo mật |
| 2. Ứng dụng | `catstume/catstume.Api` (ASP.NET Core 8) | Xác thực JWT, phân quyền RBAC, nghiệp vụ, transaction, kiểm tra dữ liệu, tính lại tiền, ghi log AI | Tin dữ liệu client gửi lên (đặc biệt giá và tổng tiền) |
| 3. Dữ liệu | PostgreSQL trên Supabase | Lưu dữ liệu, ràng buộc `PK/FK/CHECK/UNIQUE`, index | Chứa logic nghiệp vụ phức tạp |
| Dùng chung | `catstume/catstume.Core` | DTO request/response, enum `UserRole`, `OrderStatus`, `OrderStatusRules` | Phụ thuộc vào WinUI hay Npgsql |

## 2. Cấu trúc thư mục

```
catstume/
├── catstume.Core/          DTOs/ (Auth, Orders, Products, Customers, Users, Reports, Ai...), Enums/
├── catstume.Api/
│   ├── Program.cs          Đăng ký DI, JWT, Authorization policy, Swagger, middleware
│   ├── Authorization/      AuthPolicies, UserSessionValidator, ClaimsPrincipalExtensions
│   ├── Configuration/      EnvLoader (đọc .env)
│   ├── Controllers/        Auth, Orders, Customers, Products, Variants, Inventory,
│   │                       Categories, Reports, Users, Ai, Health, AccessCheck
│   ├── Middlewares/        ExceptionHandlingMiddleware (ProblemDetails RFC 7807)
│   ├── Repositories/       Truy cập DB bằng SQL qua Npgsql (Orders, Customers, Products...)
│   ├── Services/           AuthService, TokenService, OrderPricing, Ai/ (chat, tools, audit)
│   └── Data/               Connection factory, UserRepository
├── catstume/               Ứng dụng WinUI 3 (Services/ApiClient.cs, Orders/, Customers/, Products/...)
├── catstume.Api.Tests/     xUnit: unit test và integration test (WebApplicationFactory)
└── catstume/database/      schema.sql, seed.sql, migrations/002_final.sql
```

## 3. Luồng xử lý một request

```mermaid
sequenceDiagram
    participant C as WinUI (ApiClient)
    participant A as Web API
    participant D as PostgreSQL
    C->>A: POST /api/orders (Bearer JWT, JSON)
    A->>A: Xác thực JWT (chữ ký, hạn dùng)
    A->>A: UserSessionValidator: tài khoản còn hoạt động, vai trò khớp DB (cache 30 giây)
    A->>A: Policy OrderStaff (Admin, Manager, Sales)
    alt Thiếu hoặc sai token
        A-->>C: 401 ProblemDetails
    else Sai vai trò
        A-->>C: 403 ProblemDetails
    else Hợp lệ
        A->>D: BEGIN
        A->>D: Khóa dòng biến thể (FOR UPDATE), kiểm tồn
        A->>D: INSERT orders, order_items; UPDATE tồn; INSERT stock_movements
        A->>D: COMMIT (lỗi thì ROLLBACK)
        A-->>C: 201 Created
    end
```

## 4. Xác thực và phân quyền

- **Đăng nhập:** `POST /api/auth/login` kiểm mật khẩu bằng **BCrypt** (cost 11), trả JWT. Hạn mặc định **480 phút** (đổi bằng `JWT_EXPIRE_MINUTES`). Khóa ký đọc từ `JWT_SECRET_KEY` trong `.env`.
- **Thu hồi phiên:** `UserSessionValidator` đối chiếu token với database ở mỗi request (kết quả cache 30 giây, và bị xóa ngay khi Admin khóa hoặc đổi vai trò). Tài khoản bị khóa hoặc đổi vai trò thì token cũ nhận `401`.
- **Ghi nhớ đăng nhập (client):** `CredentialStorage` mã hóa token bằng **DPAPI** của Windows.
- **Phân quyền RBAC:** 5 policy trong `AuthPolicies`, gắn bằng `[Authorize(Policy = ...)]`. Endpoint nào quên gắn vẫn bắt buộc đăng nhập (`FallbackPolicy`); endpoint công khai phải ghi rõ `[AllowAnonymous]` (chỉ `login` và `health`).

| Policy | Vai trò được phép | Dùng cho |
|---|---|---|
| `AdminOnly` | Admin | Quản lý người dùng |
| `AdminOrManager` | Admin, Manager | Sửa sản phẩm, danh mục, hủy đơn, báo cáo toàn hệ thống |
| `OrderStaff` | Admin, Manager, Sales | Khách hàng, tạo đơn, đổi trạng thái đơn |
| `InventoryStaff` | Admin, Manager, Warehouse | Nhập kho, điều chỉnh tồn |
| `AllRoles` | Cả 4 vai trò | Xem sản phẩm, tồn kho, danh sách đơn |

- **Phạm vi dữ liệu theo vai trò:** Sales chỉ thấy đơn do mình lập (lọc theo `created_by` lấy từ token, không nhận từ client). Admin, Manager, Warehouse xem tất cả; Warehouse chỉ xem.
- **Quy tắc bất di bất dịch:** quyền được chặn ở server. Ẩn menu ở WinUI chỉ để tiện dùng.

## 5. Xử lý nghiệp vụ đơn hàng ở server

- **Tạo đơn trong một transaction:** lưu đơn, chi tiết đơn, trừ tồn, ghi `stock_movements`; lỗi giữa chừng thì rollback toàn bộ.
- **Server tự tính lại tiền** (`OrderPricing`): gộp dòng trùng biến thể, lấy giá từ database chứ không lấy từ client, tính thành tiền từng dòng và tổng đơn. Client gửi giá sai cũng không ảnh hưởng.
- **Chống bán âm và race condition:** khóa dòng biến thể bằng `FOR UPDATE` khi tạo và hủy đơn.
- **Vòng đời trạng thái** (`OrderStatusRules`): `Pending → Confirmed → Shipping → Completed`; hủy được khi chưa `Completed`, tồn kho được hoàn lại và ghi lý do.
- **Hủy đơn:** chỉ Admin, Manager.

## 6. Xử lý lỗi thống nhất

`ExceptionHandlingMiddleware` và `ProblemDetails` trả mọi lỗi theo `application/problem+json` (RFC 7807): `type`, `title`, `status`, `detail`, `instance`, `traceId`. Lỗi chưa lường trước trả `500` (`Lỗi máy chủ nội bộ`) kèm `traceId` để tra log. `ApiClient` đọc `detail` để hiển thị cho người dùng, và phát sự kiện toàn cục khi gặp `401` (về màn hình đăng nhập) hoặc `403` (thông báo không đủ quyền).

## 7. Tích hợp AI

`AiController` nhận câu hỏi, `AiChatService` chạy vòng lặp gọi công cụ (tối đa `LLM_MAX_TOOL_ITERATIONS`). Mỗi công cụ (`IAiTool`) khai báo vai trò được phép; **cổng RBAC phía server** chặn công cụ vượt quyền người hỏi. Mọi lần gọi (cho phép hoặc từ chối) ghi vào bảng `ai_audit_logs`. Công cụ `create_order` chỉ **đề xuất** bản nháp; đơn chỉ được tạo khi người dùng bấm xác nhận và client gọi `POST /api/orders` như bình thường. `LLM_PROVIDER=mock` cho phép chạy offline không cần khóa. Chi tiết: [ai-core-guide.md](ai-core-guide.md).

## 8. Cấu hình và triển khai

| Biến `.env` | Dùng ở | Ý nghĩa |
|---|---|---|
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD`, `DB_TIMEOUT` | API | Kết nối database (chỉ API cần) |
| `JWT_SECRET_KEY`, `JWT_EXPIRE_MINUTES` | API | Khóa ký và hạn token |
| `API_BASE_URL` | WinUI | Địa chỉ API, mặc định `http://localhost:5000/api` |
| `LLM_PROVIDER`, `LLM_BASE_URL`, `LLM_API_KEY`, `LLM_MODEL` | API | Trợ lý AI |

Chạy local: bật API trước (`dotnet run --project catstume/catstume.Api`, cổng 5000, Swagger tại `/swagger`), rồi chạy WinUI. `.env` nằm ngoài Git (`.gitignore`), chỉ có `.env.example`.

## 9. Quyết định thiết kế chính

| Quyết định | Lý do |
|---|---|
| Tách `catstume.Core` chứa DTO dùng chung | Client và server dùng cùng một hợp đồng, tránh lệch kiểu dữ liệu |
| Repository dùng SQL thuần qua Npgsql | Giữ nguyên kỹ năng và code đã có từ giữa kỳ; kiểm soát được transaction và `FOR UPDATE` |
| Kiểm quyền bằng policy tên, không rải `Roles = "..."` | Một nơi định nghĩa, dễ đối chiếu với ma trận quyền |
| Server tự tính tiền | Không tin dữ liệu từ client |
| Kiểm phiên với database (cache 30 giây, xóa khi khóa/đổi vai trò) | Khóa tài khoản, đổi vai trò có hiệu lực ngay mà không tốn một truy vấn cho mọi request |
| Tách `OrderPricing` thành hàm thuần | Unit test tính tiền không cần database |
