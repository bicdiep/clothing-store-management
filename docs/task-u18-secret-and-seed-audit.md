# U18 – Soát secret toàn bộ lịch sử commit & kiểm lại seed, tài khoản demo

> **Người phụ trách:** Uyên · **Ngày:** 29/11/2026 · **Phạm vi:** mọi nhánh, 204 commit, 799 blob tính đến `4b1e00f`
> Hướng dẫn cài đặt liên quan: [task-u18-db-api-setup-guide.md](task-u18-db-api-setup-guide.md)

## 1. Soát secret

### 1.1 Cách làm

Script [`tools/scan_secrets.py`](../tools/scan_secrets.py) đọc **từng blob của mọi commit** (`git rev-list --all --objects`), không chỉ bản hiện tại. Script làm hai việc:

1. Dò **giá trị thật** của `DB_PASSWORD`, `DB_USER`, `LLM_API_KEY` trong file `.env` máy người chạy. Script không in các giá trị này ra.
2. Dò theo mẫu: Google/OpenAI/GitHub/AWS key, private key, JWT đã ký, user Supabase pooler, chuỗi kết nối có mật khẩu, `JWT_SECRET_KEY=...`.

Ngoài ra còn kiểm tra danh sách file từng được thêm vào lịch sử: chưa có file `.env` thật, `.pfx`, `.pem` hay `HowToConnectDB.txt` nào bị commit.

Chạy lại (ở thư mục gốc repo, sau mỗi lần merge lớn):

```bash
python -I tools/scan_secrets.py .
```

Kết quả đúng: `Giá trị thật trong .env xuất hiện trong lịch sử: không có`, exit code `0`.

### 1.2 Kết quả

| # | Hạng mục | Kết quả | Xử lý |
| :---: | :--- | :--- | :--- |
| S1 | Mật khẩu DB, user DB, LLM API key thật | **Không có** trong commit nào | |
| S2 | File `.env` thật | Chưa từng bị commit; `.gitignore` chặn `.env` và `.env.*` (trừ `.env.example`) | |
| S3 | Khóa ký JWT | **Lộ.** `TokenService.DefaultSecretKey` được ghi cứng trong mã nguồn làm giá trị dự phòng, và giá trị y hệt nằm trong `catstume.Api/.env.example`. Root `.env.example` không có biến này nên **mọi máy đều đang dùng khóa công khai**. Ai có repo cũng tự ký được token. `UserSessionValidator` có so `id`, trạng thái và vai trò trong token với DB, nên muốn giả token Admin thì phải biết UUID của một tài khoản Admin thật. Đây là lớp chặn duy nhất còn lại, và UUID không được coi là bí mật. | Đã sửa, xem 1.3 |
| S4 | `DB_HOST` (`aws-0-ap-northeast-2.pooler.supabase.com`) | Có trong `.env.example` | Không cần xử lý: đây là host pooler dùng chung cho cả vùng của Supabase, không phải secret |
| S5 | Mật khẩu demo `Admin@123`, ... trong `seed.sql`, `LoginPage.xaml.cs`, test, tài liệu | Có | Chấp nhận: tài khoản demo công bố có chủ đích cho người chấm. **Không dùng các mật khẩu này cho DB thật.** |
| S6 | Thư mục `.vs/` bị commit (từ 12/10/2026) | Không chứa secret, nhưng `DocumentLayout.json` chứa đường dẫn máy cá nhân của một thành viên | Đã bỏ khỏi Git và thêm `.vs/` vào `.gitignore` |
| S7 | Kết quả khớp nhầm | Chuỗi `sk-u12-...` trong tên file tài liệu (`task-u12-...`) bị nhận nhầm là OpenAI key; còn lại là biến `password` trong code và placeholder | Không phải secret |

### 1.3 Sửa S3

- `Program.cs`: khi khởi động bằng khóa mặc định hoặc khóa placeholder, API in `warn` hướng dẫn đặt khóa riêng. Không bắt buộc ngay để không làm hỏng máy của các bạn đang chạy và bản đóng gói demo.
- Hai file `.env.example`: thay khóa thật bằng `replace_with_random_string_at_least_32_chars`, kèm lệnh PowerShell tạo khóa ngẫu nhiên. Root `.env.example` bổ sung biến `JWT_SECRET_KEY`.
- [Hướng dẫn cài đặt, mục 4](task-u18-db-api-setup-guide.md#4-đặt-khóa-ký-jwt-riêng): mỗi máy chạy API tự đặt khóa riêng.

**Không viết lại lịch sử Git.** Khóa cũ đã nằm trên GitHub nên xóa khỏi lịch sử cũng không thu hồi được. Cách đúng là **không dùng khóa đó nữa**. Khóa JWT chỉ nằm trong `.env` của từng máy, không lưu trong DB, nên đổi khóa xong chỉ cần đăng nhập lại.

**Việc cả nhóm cần làm:** thêm `JWT_SECRET_KEY=<chuỗi ngẫu nhiên>` vào `.env` của mình, đặc biệt trên máy quay video demo và máy chạy bản nộp.

## 2. Kiểm lại migration, seed và tài khoản demo

### 2.1 Trên DB sạch

Chạy bằng PostgreSQL trong bộ nhớ (PGlite, có `pgcrypto`), mỗi kịch bản bắt đầu từ DB trống. Schema giữa kỳ lấy từ Git tại commit trước `f1ef4e5`.

| # | Kịch bản | Kết quả |
| :---: | :--- | :--- |
| 1 | `schema.sql` → `seed.sql` | PASS: users 5, categories 10, products 25, variants 175, customers 14, orders 25, order_items 50, stock_movements 227. Trạng thái: Completed 9, Confirmed 5, Shipping 5, Pending 4, Cancelled 2. Người lập: staff 9, staff2 7, manager 5, admin 4 |
| 2 | Chạy `seed.sql` lần 2 | PASS: số liệu y hệt lần 1 |
| 3 | `002_final.sql` sau khi đã seed | PASS: dữ liệu không đổi, 5 tài khoản vẫn đăng nhập được |
| 4 | Schema giữa kỳ → `seed.sql` (quên migration) | PASS: seed từ chối với thông báo "Thiếu bảng users hoặc cột orders.created_by…", không nạp gì |
| 5 | Schema giữa kỳ → `002_final.sql` → `seed.sql` | PASS: số liệu như kịch bản 1 |
| 6 | Cố ý khóa `admin`; đổi `staff` sang Warehouse, khóa và đổi mật khẩu → chạy `seed.sql` | PASS: cả 5 tài khoản trở lại đúng vai trò, mở khóa, đúng mật khẩu |
| 7 | Chạy lại `schema.sql` rồi `seed.sql` trên DB đã có dữ liệu | PASS |

Ở mọi kịch bản, 5 tài khoản demo đều có hash `$2a$11$` (BCrypt cost 11, khớp `BCrypt.Verify` của API), đang mở và đúng vai trò.

### 2.2 Trên DB Supabase chung, qua API thật

| Kiểm tra | Kết quả |
| :--- | :--- |
| `dotnet test catstume.Api.Tests` (cả 4 tài khoản demo đăng nhập trong test) | `Passed 329 / 329` |
| `dotnet run --project catstume.Api`, `GET /api/health` | `Healthy` |
| `POST /api/auth/login` `admin` / `Admin@123` | 200, có token |
| Cùng request, sai mật khẩu | 401 |
| `GET /api/customers` không có token | 401 |
| Dòng cảnh báo JWT khi khởi động (`.env` chưa có `JWT_SECRET_KEY`) | Có |
| Đối chiếu số liệu seed qua báo cáo (KPI = tổng theo trạng thái = tổng theo nhân viên; Warehouse 0 đơn) | Khớp, xem [báo cáo test chéo](test-cases/u18-cross-test-diep-round2-report.md) |

## 3. Checklist trước khi nộp / quay video

- [ ] `python -I tools/scan_secrets.py .` cho exit code 0
- [ ] `git status` không có `.env`
- [ ] `.env` trên máy demo đã có `JWT_SECRET_KEY` riêng, khởi động API không còn dòng `warn` về JWT
- [ ] Chạy lại `seed.sql` trên DB demo **ngay trước khi quay**, kiểm tra bằng query ở mục 2.2 của hướng dẫn cài đặt
- [ ] Đăng nhập thử đủ 5 tài khoản demo trên app
- [ ] Không quay màn hình lúc đang mở `.env`, Supabase Connect hay Settings
