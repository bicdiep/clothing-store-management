# U13 – Quản lý người dùng (chỉ Admin)

> **Người phụ trách:** Uyên · **Phụ thuộc:** T15 (RBAC) · **Hạn:** 16/11 – 18/11/2026
> **Xong khi:** Tài khoản bị khóa không đăng nhập được; người không phải Admin nhận 403.

## 1. Tóm tắt

| Phần | File |
| :--- | :--- |
| API | `catstume.Api/Controllers/UsersController.cs` (`[Authorize(Policy = AdminOnly)]`) |
| Kiểm tra dữ liệu | `catstume.Api/Services/UserValidator.cs` (khớp ràng buộc CHECK của bảng `users`) |
| Truy cập DB | `catstume.Api/Data/UserRepository.cs` (thêm `SearchAsync`, `InsertAsync`, `SetActiveAsync`, `SetRoleAsync`) |
| Chặn token cũ | `catstume.Api/Authorization/UserSessionValidator.cs` + `OnTokenValidated` trong `Program.cs` |
| DTO dùng chung | `catstume.Core/DTOs/Users/UserManagementDtos.cs` (response dùng lại `UserDto`) |
| Giao diện | `catstume/Users/UsersPage.xaml(.cs)`, `UserService.cs`, `UserRow.cs`; menu **Người dùng** trong `MainWindow` |

Không cần migration mới: bảng `users` của U11 (`002_final.sql`) đã có đủ cột `role`, `is_active`, `password_hash`.

## 2. Endpoints

| Method | Đường dẫn | Body | Thành công | Lỗi |
| :--- | :--- | :--- | :--- | :--- |
| GET | `/api/users?keyword=&role=&isActive=` | – | 200 `UserDto[]` | 400 role sai |
| GET | `/api/users/{id}` | – | 200 `UserDto` | 404 |
| POST | `/api/users` | `{ username, fullName, email?, password, role }` | 201 `UserDto` | 400 dữ liệu sai · 409 trùng tên đăng nhập / email |
| PUT | `/api/users/{id}/status` | `{ isActive: true \| false }` | 200 `UserDto` | 400 tự khóa mình / thiếu `isActive` · 404 |
| PUT | `/api/users/{id}/role` | `{ role }` | 200 `UserDto` | 400 role sai / tự đổi vai trò mình · 404 |
| POST | `/api/users/{id}/reset-password` | `{ newPassword }` | 200 `{ message }` | 400 mật khẩu < 6 ký tự / tự đặt lại cho mình · 404 |

Mọi endpoint: không có token → **401**; Manager / Sales / Warehouse → **403**.

Quy tắc dữ liệu: tên đăng nhập 3–50 ký tự `[A-Za-z0-9._-]`, không phân biệt hoa thường khi kiểm trùng; họ tên ≤ 100 ký tự; email không bắt buộc; mật khẩu 6–72 ký tự, băm BCrypt cost 11 (giống T14); role nhận cả chữ thường (`sales` → `Sales`).

## 3. Quy tắc nghiệp vụ

1. **Admin không tự khóa, tự đổi vai trò, hay tự đặt lại mật khẩu của chính mình.** Đổi mật khẩu của mình dùng `POST /api/auth/change-password` (cần mật khẩu hiện tại). Vì Admin không tự hạ quyền hay tự khóa được, hệ thống luôn còn ít nhất một Admin hoạt động.
2. **Khóa có hiệu lực ngay, kể cả với token đang dùng.** JWT sống 8 giờ, nên nếu chỉ chặn lúc đăng nhập thì người bị khóa vẫn dùng token cũ được. `UserSessionValidator` kiểm tra lại tài khoản ở mỗi request có token:
   - tài khoản không còn / `is_active = false` → 401 *"Tài khoản của bạn đã bị khóa bởi Quản trị viên."*
   - vai trò trong token khác vai trò hiện tại trong DB → 401 *"Vai trò của bạn vừa được thay đổi. Vui lòng đăng nhập lại."*
   - Kết quả được cache 30 giây; `UsersController` xóa cache ngay khi khóa / đổi vai trò nên thay đổi có hiệu lực tức thì (trên cùng một tiến trình API).
   - Nếu DB lỗi tạm thời thì không đá người dùng ra (controller phía sau sẽ trả 500).
3. Không có xóa tài khoản: đơn hàng và `ai_audit_logs` tham chiếu `users(id)`, nên chỉ khóa.

### Giới hạn đã biết (chưa xử lý trong U13)

- **Đặt lại mật khẩu không thu hồi token đang dùng.** Muốn làm cần thêm cột `password_changed_at` (migration) và so với thời điểm phát hành token. Không dùng được `updated_at` vì trigger cập nhật nó mỗi lần đăng nhập. Cách tạm thời: khóa rồi mở khóa tài khoản, token cũ sẽ bị từ chối ngay.
- **Hai Admin khóa nhau cùng một lúc** về lý thuyết có thể làm hệ thống không còn Admin nào hoạt động. Rất khó xảy ra với quy mô cửa hàng; nếu cần thì thêm transaction `SELECT ... FOR UPDATE` trên các dòng Admin.
- Cache 30 giây nằm trong bộ nhớ của từng tiến trình API: nếu chạy nhiều instance API thì instance khác cần tối đa 30 giây mới thấy tài khoản bị khóa.

## 4. Giao diện

- Menu **Người dùng** chỉ hiện khi người đăng nhập là Admin. Ẩn menu chỉ là UX; nếu vai trò khác mở được trang thì API trả 403 và trang hiện *"Bạn không có quyền truy cập chức năng này"*.
- Bên trái là danh sách (tìm theo tên đăng nhập / họ tên / email, lọc vai trò và trạng thái); tài khoản đang đăng nhập có nhãn **BẠN**.
- Bên phải, khi chưa chọn dòng nào là form **Thêm tài khoản**; khi chọn một tài khoản thì hiện các nút **Lưu vai trò**, **Khóa / Mở khóa**, **Đặt lại mật khẩu**. Các thao tác đều hỏi xác nhận; với tài khoản của chính mình các nút này bị tắt.

## 5. Kết quả kiểm thử API (18/11/2026, Supabase dùng chung)

Script curl chạy với 4 tài khoản demo và một tài khoản test riêng `u13_test_*` (không đụng tài khoản demo). **37/37 PASS.**

| # | Ca kiểm thử | Mong đợi | Thực tế |
| :-: | :--- | :-: | :-: |
| 1 | GET /users không token | 401 | 401 ✅ |
| 2–4 | GET /users bằng Manager / Sales / Warehouse | 403 | 403 ✅ |
| 5 | POST /users bằng Sales | 403 | 403 ✅ |
| 6–7 | Admin GET /users, lọc `role=sales` | 200 | 200 ✅ |
| 8 | Lọc `role=boss` | 400 | 400 ✅ |
| 9–11 | Tạo với body rỗng / username có dấu cách / mật khẩu 3 ký tự | 400 | 400 ✅ |
| 12 | Tạo hợp lệ (`role: "sales"` → `Sales`) | 201 | 201 ✅ |
| 13 | Tạo trùng username khác hoa thường | 409 | 409 ✅ |
| 14 | Tạo trùng email (`ADMIN@catstume.local`) | 409 | 409 ✅ |
| 15–16 | Tài khoản mới đăng nhập và gọi /customers | 200 | 200 ✅ |
| 17 | Admin tự khóa mình | 400 | 400 ✅ |
| 18 | Admin tự đổi vai trò sang Sales | 400 | 400 ✅ |
| 19 | Admin tự đặt lại mật khẩu mình | 400 | 400 ✅ |
| 20 | PUT status với body `{}` | 400 | 400 ✅ |
| 21 | Đổi vai trò không hợp lệ | 400 | 400 ✅ |
| 22 | Đổi vai trò Sales → Warehouse | 200 | 200 ✅ |
| 23 | Token Sales cũ sau khi bị đổi vai trò | 401 | 401 ✅ |
| 24 | Đăng nhập lại (Warehouse) gọi /customers | 403 | 403 ✅ |
| 25 | Khóa tài khoản | 200 | 200 ✅ |
| 26 | Token cũ của tài khoản vừa khóa | 401 | 401 ✅ |
| 27 | Tài khoản bị khóa đăng nhập | 401 | 401 ✅ |
| 28–29 | Mở khóa, đăng nhập lại | 200 | 200 ✅ |
| 30 | Đặt lại mật khẩu 2 ký tự | 400 | 400 ✅ |
| 30b | Đặt lại mật khẩu toàn dấu cách | 400 | 400 ✅ |
| 31 | Đặt lại mật khẩu hợp lệ | 200 | 200 ✅ |
| 32 | Đăng nhập bằng mật khẩu cũ | 401 | 401 ✅ |
| 33 | Đăng nhập bằng mật khẩu mới | 200 | 200 ✅ |
| 34 | Id không tồn tại | 404 | 404 ✅ |
| 35 | Manager khóa tài khoản | 403 | 403 ✅ |
| 36 | Dọn dẹp: khóa lại tài khoản test | 200 | 200 ✅ |

Các tài khoản test (`u13_test_6066`, `u13_test_663`) để lại trong DB ở trạng thái **đã khóa** (không xóa được vì không có API xóa). Có thể xóa tay khi chuẩn bị seed U15:

```sql
DELETE FROM users WHERE username LIKE 'u13\_test\_%' AND NOT EXISTS (SELECT 1 FROM orders o WHERE o.created_by = users.id);
```
