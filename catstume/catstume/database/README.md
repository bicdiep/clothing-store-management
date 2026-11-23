# Hướng dẫn cài đặt Database (Supabase / PostgreSQL)

Ứng dụng kết nối trực tiếp tới một database PostgreSQL đặt trên Supabase.
Thư mục này gồm:

| File | Nội dung |
|---|---|
| `schema.sql` | Tạo 9 bảng (7 bảng nghiệp vụ + `users`, `ai_audit_logs`), khóa chính/ngoại, ràng buộc, index, bật RLS |
| `seed.sql` | Dữ liệu demo: 5 tài khoản, 10 danh mục, 25 sản phẩm, 14 khách hàng, 25 đơn do 4 nhân viên lập |
| `migrations/002_final.sql` | Nâng cấp DB giữa kỳ lên cuối kỳ (chạy trước `seed.sql`) |

## 1. Tạo project Supabase

1. Vào https://supabase.com, đăng nhập (có thể dùng tài khoản GitHub).
2. Chọn **New project**, đặt tên (ví dụ `catstume`), chọn region gần Việt Nam (Singapore).
3. Đặt **Database Password** và **lưu lại ngay** (không xem lại được, chỉ đặt lại được).
4. Đợi project tạo xong (1–2 phút).

## 2. Tạo bảng

1. Vào **SQL Editor** → **New query**.
2. Dán toàn bộ nội dung `database/schema.sql` → **Run**.
3. Vào **Table Editor**, kiểm tra có đủ 9 bảng: `categories`, `products`,
   `product_variants`, `customers`, `orders`, `order_items`, `stock_movements`,
   `users`, `ai_audit_logs`.

Script chạy lại nhiều lần được (xóa bảng cũ rồi tạo lại), nên **chạy lại sẽ mất toàn bộ dữ liệu**.

## 3. Nạp dữ liệu demo

Mở New query, dán `database/seed.sql` → Run. Script xóa dữ liệu 7 bảng nghiệp vụ rồi nạp lại,
và đặt lại 5 tài khoản demo:

| Tài khoản | Mật khẩu | Vai trò |
|---|---|---|
| `admin` | `Admin@123` | Admin |
| `manager` | `Manager@123` | Manager |
| `staff` | `Staff@123` | Sales |
| `staff2` | `Staff2@123` | Sales |
| `warehouse` | `Warehouse@123` | Warehouse |

DB tạo từ giai đoạn giữa kỳ (chưa có bảng `users`): chạy `migrations/002_final.sql` trước, seed sẽ báo lỗi nếu quên.

## 4. Lấy thông tin kết nối

1. Bấm nút **Connect** ở đầu trang project.
2. Chọn kiểu **Session pooler** (host dạng `aws-0-...pooler.supabase.com`, port `5432`).
   Không dùng "Direct connection" vì mặc định dùng IPv6, nhiều mạng không kết nối được.
3. Ghi lại: host, port, database (`postgres`), user (dạng `postgres.<project-ref>`), password.

## 5. Cấu hình ứng dụng

1. Sao chép `.env.example` thành `.env`.
2. Điền thông tin thật vào `.env`:

```
DB_HOST=aws-0-xxx.pooler.supabase.com
DB_PORT=5432
DB_NAME=postgres
DB_USER=postgres.xxxxxxxxxxxx
DB_PASSWORD=your_password_here
```

3. **Không commit file `.env`** (đã nằm trong `.gitignore`). Mật khẩu thật nhận từ trưởng nhóm qua kênh riêng.

Mẫu chuỗi kết nối (C# / Npgsql):

```
Host=aws-0-xxx.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.xxxxxxxxxxxx;Password=your_password_here;SSL Mode=Require;Trust Server Certificate=true
```

## 6. Quy ước làm việc với database

- Mọi thay đổi schema phải sửa `schema.sql` qua Pull Request, Uyên duyệt.
- Không sửa cấu trúc bảng trực tiếp trên giao diện Supabase.
- Trạng thái đơn: `Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled`.
- Trạng thái sản phẩm: `Active`, `Inactive`.
- Lý do biến động tồn kho: `Import`, `Sale`, `CancelOrder`, `Adjustment`.
- Phương thức thanh toán: `Cash`, `Transfer`, `Card`.

## 7. Lỗi thường gặp

| Lỗi | Cách xử lý |
|---|---|
| Không kết nối được / timeout | Dùng Session pooler thay vì Direct connection; kiểm tra mạng |
| `password authentication failed` | Sai mật khẩu hoặc user thiếu phần `postgres.<project-ref>` |
| Project báo "Paused" | Gói free tự tạm dừng sau 7 ngày không dùng; vào dashboard bấm Restore |
| Lỗi trùng khóa khi thêm dòng sau khi seed | `seed.sql` không được tự ghi cột id |
