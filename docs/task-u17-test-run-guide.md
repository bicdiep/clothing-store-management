# U17 – Hướng dẫn chạy test Khách hàng, Người dùng, Database

> **Người phụ trách:** Uyên · **Dành cho:** cả nhóm, Diệp (test chéo), người chấm muốn chạy lại
> **Bảng kết quả:** [test-cases/u17-customers-users-db-test-cases.md](test-cases/u17-customers-users-db-test-cases.md)

Có 2 cách chạy, độc lập với nhau:

| Cách | Dùng khi | Cần bật API? | Thời gian |
| :--- | :--- | :---: | :---: |
| **A. Test tự động (`dotnet test`)** | Kiểm nhanh sau khi sửa code, lấy số liệu cho bảng | Không | ~1 phút |
| **B. Postman collection** | Demo, chụp minh chứng, xem từng request/response | Có | ~1 phút |

---

## 1. Chuẩn bị (làm một lần)

| Việc | Cách kiểm tra |
| :--- | :--- |
| .NET SDK 8.0 trở lên | `dotnet --list-sdks` |
| Mã nguồn mới nhất | `git checkout main` → `git pull` |
| File `.env` ở **thư mục gốc repo** (ngang hàng `README.md`) | Copy từ `.env.example`, điền `DB_HOST`, `DB_USER`, `DB_PASSWORD` do trưởng nhóm gửi qua kênh riêng. **Không commit file này.** |
| DB đã có migration + seed cuối kỳ | Trên DB Supabase chung thì đã có sẵn. DB riêng: chạy `schema.sql` rồi `seed.sql` (xem `instructions.txt` mục 3) |
| 4 tài khoản demo đăng nhập được | `admin/Admin@123`, `manager/Manager@123`, `staff/Staff@123`, `warehouse/Warehouse@123` |
| (Cách B) Postman **Desktop** | Postman bản web không gọi được `localhost` nếu chưa cài Postman Agent |

> **Lưu ý DB dùng chung:** cả hai cách đều ghi dữ liệu test vào DB trong `.env` rồi tự dọn (xem mục 4). Test `TC-CUS-12` xóa mềm khách seed `0900000001` trong khoảng 1 giây rồi khôi phục. Tránh chạy lúc bạn khác đang quay video demo màn hình Khách hàng.

---

## 2. Cách A – Test tự động

```bash
cd catstume
dotnet test catstume.Api.Tests
```

**Kết quả đúng:** `Passed!  - Failed: 0, Passed: 137` (35 test cũ của T18/U16 + 102 test U17).

Chỉ chạy phần U17:

```bash
dotnet test catstume.Api.Tests --filter "FullyQualifiedName~CustomerApiTests|FullyQualifiedName~UserManagementApiTests|FullyQualifiedName~DbConstraintTests"
```

Kết quả đúng: `Passed: 102`. Chạy riêng một test case, ví dụ `TC-CUS-08`:

```bash
dotnet test catstume.Api.Tests --filter "FullyQualifiedName~TC_CUS_08"
```

Xem tên từng test và kết quả: thêm `--logger "console;verbosity=normal"`.

Không cần bật API: test tự khởi động API trong bộ nhớ (`WebApplicationFactory`). Nếu đang bật API bằng `dotnet run` ở terminal khác thì **tắt đi trước** (`Ctrl + C`), vì API đang chạy giữ file `.dll` làm `dotnet test` build lỗi.

---

## 3. Cách B – Postman collection

File: [postman/catstume-u17-customers-users.postman_collection.json](postman/catstume-u17-customers-users.postman_collection.json) (91 request).

### 3.1 Bật API

```bash
cd catstume
dotnet run --project catstume.Api
```

Chờ dòng `Now listening on: http://localhost:5000`. Kiểm tra: mở `http://localhost:5000/api/health` trên trình duyệt (hoặc Swagger: `http://localhost:5000/swagger`). **Để nguyên terminal này** trong lúc test; tắt bằng `Ctrl + C`.

### 3.2 Import

Postman → **Import** → chọn file collection ở trên. Collection có sẵn biến (tab **Variables**), không cần tạo Environment:

| Biến | Giá trị | Ghi chú |
| :--- | :--- | :--- |
| `baseUrl` | `http://localhost:5000` | Sửa nếu API chạy cổng khác |
| `adminToken`, `managerToken`, `salesToken`, `warehouseToken`, `adminId` | (tự điền) | Thư mục `0. Đăng nhập` lưu vào |
| `testPhone`, `customerId`, `testUsername`, `userId`, `testUserToken` | (tự điền) | Sinh ngẫu nhiên / lưu khi chạy |

### 3.3 Chạy

1. Chuột phải collection **Catstume – U17 Khách hàng & Người dùng** → **Run collection**.
2. Giữ **thứ tự mặc định**, tick tất cả request, Iterations = 1 → **Run**.
3. **Kết quả đúng:** 91 request, tất cả test màu xanh, `Failed: 0`.

Thứ tự quan trọng vì các request dùng lại biến của request trước (ví dụ: thêm khách → lưu `customerId` → sửa → xóa). Muốn gửi lẻ một request: chạy thư mục `0. Đăng nhập` trước (token sống 8 giờ).

### 3.4 Chụp minh chứng cho báo cáo

- Màn hình Runner tổng: **91 request, 0 failed**.
- Một vài request tiêu biểu (tab **Body** + **Test Results**): `TC-CUS-08` (409 trùng SĐT), `TC-CUS-16` (403 Warehouse), `TC-USR-08` (401 tài khoản bị khóa), `TC-USR-09` (400 Admin tự khóa mình).

### 3.5 Chạy bằng dòng lệnh (tùy chọn)

```bash
npm install -g newman
newman run docs/postman/catstume-u17-customers-users.postman_collection.json
```

Kết quả đúng: bảng cuối có `requests 91`, cột `failed` = 0.

---

## 4. Dọn dữ liệu sau khi chạy

| Dữ liệu sinh ra | Cách A (`dotnet test`) | Cách B (Postman) |
| :--- | :--- | :--- |
| Khách test (SĐT `098xxxxxxx` ngẫu nhiên) | Tự xóa hẳn trong `finally` của từng test | Tự xóa hẳn ở request cuối thư mục `1.1` |
| Khách seed `0900000001` bị xóa mềm (`TC-CUS-12`) | Tự khôi phục `isActive = true` | Không đụng tới |
| Tài khoản test | `u17test_xxxxxx`: tự xóa hẳn khi lớp test kết thúc | `u17pm_xxxxxx`: chỉ **khóa** (API không có xóa tài khoản) → cần xóa thủ công, xem 4.1 |
| Lệnh SQL kiểm ràng buộc (`TC-DB-xx`) | Luôn `ROLLBACK`, không ghi gì | – |

> Nếu dừng giữa chừng (bấm Stop trong Postman, `Ctrl + C` lúc `dotnet test`), dữ liệu của request đang chạy có thể còn lại. Chạy câu kiểm tra 4.2 rồi xóa theo 4.1.

### 4.1 Xóa tài khoản test

Cách 1 – chạy `dotnet test` (mục 2): khi xong sẽ xóa luôn cả tài khoản `u17pm_` của Postman.

Cách 2 – Supabase → **SQL Editor**:

```sql
DELETE FROM users
WHERE (username LIKE 'u17test\_%' OR username LIKE 'u17pm\_%')
  AND NOT EXISTS (SELECT 1 FROM orders o WHERE o.created_by = users.id)
  AND NOT EXISTS (SELECT 1 FROM ai_audit_logs l WHERE l.user_id = users.id);
```

Chỉ xóa tài khoản test chưa lập đơn và chưa dùng AI, nên không đụng 5 tài khoản demo và không vướng khóa ngoại.

### 4.2 Kiểm tra DB đã sạch

```sql
SELECT
  (SELECT COUNT(*) FROM users
     WHERE username LIKE 'u17test\_%' OR username LIKE 'u17pm\_%')                AS tai_khoan_test_con_lai,   -- phải = 0
  (SELECT COUNT(*) FROM customers
     WHERE full_name IN ('Phạm Thị Lan','Võ Minh Khoa','Test Địa Chỉ Dài','Khách Sửa SĐT')
        OR full_name LIKE 'ỮỮỮ%')                                                  AS khach_test_con_lai,       -- phải = 0
  (SELECT is_active FROM customers WHERE phone = '0900000001')                     AS khach_seed_dang_hoat_dong; -- phải = true
```

Nếu `khach_test_con_lai` > 0: xóa trên màn hình Khách hàng hoặc

```sql
DELETE FROM customers c
WHERE (c.full_name IN ('Phạm Thị Lan','Võ Minh Khoa','Test Địa Chỉ Dài','Khách Sửa SĐT') OR c.full_name LIKE 'ỮỮỮ%')
  AND c.phone LIKE '098%'
  AND NOT EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.customer_id);
```

Nếu `khach_seed_dang_hoat_dong` = false:

```sql
UPDATE customers SET is_active = TRUE WHERE phone = '0900000001';
```

Muốn đưa DB về đúng dữ liệu demo ban đầu: chạy lại `seed.sql` (**xóa sạch dữ liệu nghiệp vụ**, chỉ làm khi cả nhóm đồng ý – xem cảnh báo trong `instructions.txt` mục 3.3).

---

## 5. Lỗi thường gặp

| Hiện tượng | Nguyên nhân | Cách sửa |
| :--- | :--- | :--- |
| Postman: `Error: connect ECONNREFUSED 127.0.0.1:5000` | API chưa chạy / chạy cổng khác | Bật API (3.1); sửa biến `baseUrl` |
| Postman: request nào cũng `401` | Chưa chạy thư mục `0. Đăng nhập` hoặc token hết hạn (8 giờ) | Chạy lại thư mục `0` |
| Postman: đăng nhập `401` "Tên đăng nhập hoặc mật khẩu không chính xác" | Mật khẩu demo đã bị đổi | Chạy lại `seed.sql` (đặt lại 5 tài khoản demo) hoặc nhờ Admin đặt lại mật khẩu |
| Postman bản web gọi `localhost` lỗi | Trình duyệt không gọi được máy cục bộ | Dùng Postman Desktop hoặc cài Postman Agent |
| `dotnet test`: `Failed to connect to 127.0.0.1:5432` | Không tìm thấy `.env` → rơi về localhost | Đặt `.env` ở thư mục gốc repo, kiểm tra tên file đúng `.env` (không phải `.env.txt`) |
| `dotnet test`: lỗi timeout / `No such host` | Mạng chặn Supabase, hoặc dùng Direct connection (IPv6) | Dùng host **Session pooler** (`aws-0-...pooler.supabase.com`, cổng 5432) |
| `TC-CUS-11` fail `Assert.Single()`; `TC-CUS-12` fail "Sequence contains no elements" | DB không có khách seed `0900000001` | Chạy `seed.sql` |
| `TC-CUS-13a` / `13b` fail ở dòng kiểm điều kiện dữ liệu ("phải có đơn của staff và của người khác", "phải có đơn Cancelled") | Đơn của khách `0900000003` / `0900000002` khác seed U15 | Chạy `seed.sql`. Nếu fail ở dòng so sánh Admin/Sales thì đó là **lỗi thật** của lọc `created_by` |
| `TC-DB-10` fail | DB chưa seed cuối kỳ (U15) | Chạy `seed.sql` |
| `TC-USR-05` / `TC-DB-07` fail | Email `admin@catstume.local` / `staff@catstume.local` bị đổi | Chạy lại `seed.sql` |
| Postman `TC-CUS-09` / `TC-CUS-13` lỗi `Cannot read properties of undefined`, hoặc URL thành `/api/customers//orders` | Không tìm thấy khách `0900000003` / `0900000002` nên chưa lưu được `mixedCustomerId` / `noOwnCustomerId` | Chạy `seed.sql`; chạy thư mục `1.1` trước `1.2` |
| Build lỗi "file is being used by another process" | API đang chạy giữ file `.dll` | Tắt API (`Ctrl + C`) rồi chạy lại `dotnet test` |

---

## 6. Checklist trước khi nộp

- [ ] `dotnet test catstume.Api.Tests` → `Passed: 137, Failed: 0`
- [ ] Postman Run collection → 91 request pass, có ảnh chụp màn hình
- [ ] Câu kiểm tra 4.2 → `0`, `0`, `true`
- [ ] Không commit `.env` (`git status` không có `.env`)
