# U18 – Hướng dẫn cài Database và chạy Web API

> **Người phụ trách:** Uyên · **Dành cho:** thành viên nhóm cài máy mới, người chấm muốn chạy lại đồ án
> Bản rút gọn không dấu nằm trong [`instructions.txt`](../instructions.txt). Chi tiết thao tác trên giao diện Supabase: [`catstume/catstume/database/README.md`](../catstume/catstume/database/README.md).

Ứng dụng chạy theo 3 tầng. Phải bật **theo đúng thứ tự**: Database → Web API → ứng dụng WinUI.

```
WinUI (catstume.exe) ──HTTP + JWT──▶ Web API (http://localhost:5000) ──Npgsql/SSL──▶ PostgreSQL (Supabase)
```

Client chỉ gọi API (`API_BASE_URL`). Chỉ API mới giữ mật khẩu DB.

---

## 1. Yêu cầu

| Thành phần | Phiên bản | Kiểm tra |
| :--- | :--- | :--- |
| Windows | 10 (1809+) hoặc 11 | |
| .NET SDK | 8.0 trở lên | `dotnet --list-sdks` |
| PostgreSQL | Supabase (khuyên dùng) hoặc PostgreSQL 15+ có `pgcrypto` | |
| Internet | Lần build đầu (tải NuGet) và khi dùng Supabase | |

---

## 2. Cài database

### 2.1 Chọn tình huống

| Tình huống | Làm gì |
| :--- | :--- |
| Dùng DB Supabase chung của nhóm | **Bỏ qua mục 2**, chỉ cần xin thông tin kết nối từ trưởng nhóm (kênh riêng, không gửi qua nhóm chat công khai) |
| Tạo DB mới (máy chấm, DB riêng) | `schema.sql` → `seed.sql` |
| DB từ giai đoạn giữa kỳ (chưa có bảng `users`) | `migrations/002_final.sql` → `seed.sql` |
| Chỉ muốn đưa dữ liệu demo về ban đầu | `seed.sql` |

Các file nằm trong `catstume/catstume/database/`. Trên Supabase: **SQL Editor → New query → dán toàn bộ file → Run**. Muốn dùng `psql`:

```bash
psql "host=<host> port=5432 dbname=postgres user=<user> sslmode=require" -f catstume/catstume/database/schema.sql
psql "host=<host> port=5432 dbname=postgres user=<user> sslmode=require" -f catstume/catstume/database/seed.sql
```

> ⚠️ `schema.sql` **xóa bảng cũ rồi tạo lại**, nên chạy lại sẽ mất hết dữ liệu. `seed.sql` xóa dữ liệu 7 bảng nghiệp vụ và đặt lại 5 tài khoản demo. Chỉ chạy trên DB demo khi cả nhóm đã đồng ý, và **không chạy lúc có người đang quay video**.

### 2.2 Kết quả đúng

`seed.sql` chạy trong một transaction và tự kiểm tra (tổng tiền, tồn kho, người lập đơn, mật khẩu demo). Nếu sai ở đâu, script báo lỗi và rollback toàn bộ. Chạy xong, kiểm tra bằng:

```sql
SELECT (SELECT count(*) FROM users WHERE username IN ('admin','manager','staff','staff2','warehouse') AND is_active) AS demo_users,
       (SELECT count(*) FROM categories)       AS categories,
       (SELECT count(*) FROM products)         AS products,
       (SELECT count(*) FROM product_variants) AS variants,
       (SELECT count(*) FROM customers)        AS customers,
       (SELECT count(*) FROM orders)           AS orders,
       (SELECT count(*) FROM order_items)      AS order_items;
```

| demo_users | categories | products | variants | customers | orders | order_items |
| :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| 5 | 10 | 25 | 175 | 14 | 25 | 50 |

### 2.3 Lấy thông tin kết nối (Supabase)

Nút **Connect** → **Session pooler** (host `aws-0-...pooler.supabase.com`, port `5432`, user dạng `postgres.<project-ref>`). Không dùng *Direct connection*: kiểu này dùng IPv6, nhiều mạng không kết nối được.

---

## 3. Tạo file `.env`

Đặt **một** file `.env` ở **thư mục gốc repo** (ngang hàng `README.md`). Cả API lẫn WinUI đều tìm file này từ thư mục chạy rồi đi ngược lên các thư mục cha.

```powershell
copy .env.example .env
```

| Biến | Bắt buộc | Dùng bởi | Ý nghĩa |
| :--- | :---: | :--- | :--- |
| `DB_HOST` | Có | API | Host Session pooler |
| `DB_PORT` | | API | Mặc định `5432` |
| `DB_NAME` | Có | API | `postgres` |
| `DB_USER` | Có | API | `postgres.<project-ref>` |
| `DB_PASSWORD` | Có | API | Mật khẩu DB |
| `DB_TIMEOUT` | | API | Giây, mặc định 10 |
| `DB_CONNECTION_STRING` | | API | Nếu có thì **thay thế** toàn bộ các biến `DB_*` ở trên |
| `JWT_SECRET_KEY` | **Nên có** | API | Khóa ký token, xem mục 4 |
| `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRE_MINUTES` | | API | Mặc định `CatstumeApi`, `CatstumeClient`, `480` |
| `API_BASE_URL` | | WinUI | Mặc định `http://localhost:5000/api` |
| `LLM_PROVIDER` | | API | `openai-compatible` (Gemini) hoặc `mock` (chạy offline, không cần khóa) |
| `LLM_API_KEY` | Khi dùng Gemini | API | Khóa riêng của từng người, **không chia sẻ** |
| `LLM_BASE_URL`, `LLM_MODEL`, `LLM_TIMEOUT_SECONDS`, `LLM_MAX_TOOL_ITERATIONS` | | API | Giữ như `.env.example` |

Quy tắc:

- Biến môi trường Windows (nếu đã đặt) được **ưu tiên** hơn `.env`.
- Không để dấu ngoặc kép thừa, không để khoảng trắng quanh dấu `=`.
- Sửa `.env` xong phải tắt rồi chạy lại API.
- `.env` đã nằm trong `.gitignore`. **Tuyệt đối không commit**, không dán vào issue, PR hay ảnh chụp màn hình.

---

## 4. Đặt khóa ký JWT riêng

Nếu thiếu `JWT_SECRET_KEY`, API dùng khóa mặc định đang nằm công khai trong mã nguồn. Khi đó ai có repo cũng tự ký được token Admin giả. Lúc khởi động, API sẽ in cảnh báo:

```
warn: JWT_SECRET_KEY chưa được đặt trong .env, API đang dùng khóa mặc định công khai...
```

Cách tạo khóa (PowerShell), rồi dán vào `.env`:

```powershell
[Convert]::ToBase64String((1..48 | % { Get-Random -Max 256 }))
```

```
JWT_SECRET_KEY=<chuỗi vừa tạo>
```

Mỗi máy chạy API dùng một khóa riêng. Khóa không lưu trong DB nên đổi lúc nào cũng được: token cũ hết hiệu lực, chỉ cần đăng nhập lại.

---

## 5. Chạy Web API

```bash
cd catstume
dotnet run --project catstume.Api
```

Đợi đến khi thấy dòng `Now listening on: http://localhost:5000`. Để nguyên terminal này mở, tắt API bằng `Ctrl + C`.

| Kiểm tra | Kết quả đúng |
| :--- | :--- |
| `http://localhost:5000/api/health` | `{"status":"Healthy",...}` (không cần đăng nhập) |
| `http://localhost:5000/swagger` | Trang Swagger, có nút **Authorize** |
| Swagger: `POST /api/auth/login` với `admin` / `Admin@123` | `200` kèm `token` |
| Cùng request, sai mật khẩu | `401` |
| `GET /api/customers` không gửi token | `401` |

Kiểm tra nhanh bằng PowerShell:

```powershell
Invoke-RestMethod http://localhost:5000/api/health
Invoke-RestMethod http://localhost:5000/api/auth/login -Method Post -ContentType 'application/json' -Body '{"username":"admin","password":"Admin@123"}'
```

Muốn đổi cổng: `dotnet run --project catstume.Api --urls http://localhost:5050`, rồi sửa `API_BASE_URL=http://localhost:5050/api` trong `.env`.

---

## 6. Chạy ứng dụng WinUI

Mở terminal **thứ hai** (API vẫn đang chạy ở terminal thứ nhất):

```bash
dotnet run --project catstume/catstume/catstume.csproj -p:Platform=x64
```

Hoặc mở `catstume/catstume.sln` bằng Visual Studio 2022, đặt `catstume` làm startup project, chọn nền tảng x64 rồi bấm F5.

### Tài khoản demo

| Tài khoản | Mật khẩu | Vai trò | Dùng để demo |
| :--- | :--- | :--- | :--- |
| `admin` | `Admin@123` | Admin | Quản lý người dùng, toàn quyền |
| `manager` | `Manager@123` | Manager | Báo cáo toàn hệ thống, danh mục, sản phẩm |
| `staff` | `Staff@123` | Sales | Chỉ thấy đơn và doanh số của mình (9 đơn) |
| `staff2` | `Staff2@123` | Sales | Sales thứ hai (7 đơn), để so sánh với `staff` |
| `warehouse` | `Warehouse@123` | Warehouse | Kho, bị chặn ở Khách hàng/Báo cáo |

Nếu ai đó đổi mật khẩu hoặc khóa các tài khoản này, chạy lại `seed.sql` để đưa chúng về mặc định.

---

## 7. Chạy test (không cần bật API)

```bash
cd catstume
dotnet test catstume.Api.Tests
```

Test tự khởi động API trong bộ nhớ và ghi vào DB trong `.env`, rồi tự dọn dữ liệu test. Nếu đang chạy API bằng `dotnet run` thì phải **tắt trước**, vì API giữ file `.dll` nên build test sẽ lỗi.

---

## 8. Lỗi thường gặp

| Hiện tượng | Nguyên nhân / cách xử lý |
| :--- | :--- |
| App báo không kết nối được server | Chưa bật API, hoặc `API_BASE_URL` sai cổng |
| API: `password authentication failed` | Sai `DB_PASSWORD`, hoặc `DB_USER` thiếu phần `postgres.<project-ref>` |
| API: timeout khi kết nối DB | Dùng Session pooler, kiểm tra mạng, tăng `DB_TIMEOUT` |
| Project Supabase báo "Paused" | Gói free tự dừng sau 7 ngày không dùng: vào dashboard bấm **Restore** |
| `relation "users" does not exist` | Chưa chạy `schema.sql` (DB mới) hoặc `002_final.sql` (DB giữa kỳ) |
| `seed.sql` báo "Thiếu bảng users hoặc cột orders.created_by" | Chạy `migrations/002_final.sql` trước |
| Đăng nhập demo bị `401` | Tài khoản đã bị đổi mật khẩu/khóa: chạy lại `seed.sql` |
| Tất cả request bị `401` sau khi sửa `.env` | Đã đổi `JWT_SECRET_KEY`: đăng nhập lại để lấy token mới |
| `Address already in use` (cổng 5000) | Một API khác đang chạy: tắt nó đi hoặc dùng `--urls` |
| Chat AI trả `503` | Thiếu hoặc sai `LLM_API_KEY`, hoặc hết quota: đặt `LLM_PROVIDER=mock` để demo offline |
| `dotnet test` build lỗi vì file bị khóa | Tắt API đang chạy bằng `dotnet run` |
