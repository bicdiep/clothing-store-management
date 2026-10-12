# Quy ước làm việc nhóm

Tài liệu này áp dụng cho cả 4 thành viên. Mục tiêu: code không đè lên nhau, lịch sử Git rõ ràng, không lộ thông tin nhạy cảm.

## 1. Nguyên tắc chung

- **Không ai commit trực tiếp vào nhánh `main`.** Mọi thay đổi đi qua nhánh riêng và Pull Request.
- **Mỗi tính năng (mỗi Issue) là một nhánh và một Pull Request.**
- **Commit mỗi ngày làm việc**, commit nhỏ, không dồn code đến cuối.
- **Không commit** mật khẩu, API key, connection string thật, token. Dùng file `.env` (đã nằm trong `.gitignore`) và cập nhật file mẫu `.env.example`.
- Mỗi người chỉ làm trong thư mục của module mình (xem README mục 4). Muốn sửa phần của người khác thì báo trong nhóm trước.
- **File dùng chung:** `database/schema.sql` chỉ sửa qua PR có Uyên duyệt. Cửa sổ chính và menu do Diệp quản lý. File cấu hình và khung project do Thư quản lý.

## 2. Quy ước đặt tên nhánh

Định dạng: `loại/tên-ngắn-gọn`, viết thường, không dấu, nối bằng dấu gạch ngang.

| Loại | Dùng khi | Ví dụ |
| --- | --- | --- |
| `feature/` | Thêm tính năng mới | `feature/product-crud`, `feature/order-create` |
| `fix/` | Sửa lỗi | `fix/order-total-calculation` |
| `docs/` | Tài liệu, README | `docs/update-readme` |
| `test/` | Test case, test tự động | `test/order-test-cases` |

## 3. Quy ước commit

Message viết **bằng tiếng Anh**, tuân theo chuẩn **Conventional Commits** (có tiền tố phân loại), theo sau là **động từ nguyên mẫu**, ngắn gọn, nói rõ thay đổi gì.

**Cú pháp:** `loại_commit: Mô tả thay đổi` (có thể thêm mã Issue nếu cần, ví dụ: `[T3] feat: ...`)

**Các tiền tố (type) bắt buộc:**
- `feat:` Thêm một tính năng mới cho ứng dụng.
- `fix:` Sửa lỗi (bug).
- `chore:` Cập nhật cấu hình, build process, thư viện, hoặc các việc lặt vặt không tác động đến mã nguồn chính.
- `docs:` Chỉ cập nhật tài liệu (README, comment...).
- `refactor:` Viết lại code nhưng không thêm tính năng mới cũng không sửa lỗi (thường để code sạch và tối ưu hơn).
- `style:` Thay đổi định dạng code (khoảng trắng, dấu phẩy, format code...) không ảnh hưởng đến logic.

**Ví dụ tốt:**

```text
feat: create database schema
feat: implement product list and add form
fix: correct order total calculation
docs: update README with setup guide
chore: add .env.example and ignore local config
```
## 4. Quy trình Pull Request

1. **Lấy `main` mới nhất:**
   ```bash
   git checkout main
   git pull
   ```
2. **Tạo nhánh mới:**
   ```bash
   git checkout -b feature/ten-tinh-nang
   ```
3. **Code, commit nhiều lần.**
4. **Đẩy nhánh lên GitHub:**
   ```bash
   git push -u origin feature/ten-tinh-nang
   ```
5. **Cập nhật nhánh với `main` trước khi tạo PR** (để phát hiện xung đột sớm):
   ```bash
   git checkout main
   git pull
   git checkout feature/ten-tinh-nang
   git merge main
   ```
6. **Tạo Pull Request** trên GitHub:
   - Tiêu đề: `[Mã tính năng] Mô tả ngắn`, ví dụ `[K3] Product CRUD`.
   - Điền mô tả theo mẫu có sẵn, ghi `Closes #số-issue` để Issue tự đóng khi merge.
   - Chọn **Reviewer** theo bảng bên dưới.
7. **Reviewer xem code** trong vòng **1 đến 2 ngày**, để lại nhận xét hoặc bấm **Approve**.
8. **Người tạo PR sửa theo nhận xét** (nếu có), push thêm commit lên cùng nhánh.
9. **Merge** khi đã được Approve. Chọn **Create a merge commit** (không chọn Squash) để giữ nguyên các commit của từng người trong lịch sử.
10. **Xóa nhánh** sau khi merge, rồi `git checkout main` và `git pull` để lấy bản mới.

### Ai review ai

| Người tạo PR | Reviewer |
| --- | --- |
| Uyên, Kiên, Diệp | Thư |
| Thư | Uyên hoặc Kiên |

### Reviewer kiểm tra gì

- Code chạy được, đúng với Issue.
- Không có mật khẩu, connection string, token, file `.env`.
- Đặt tên rõ ràng, không lặp code vô ích.
- Không sửa vào file của người khác khi chưa báo.

## 5. Xử lý xung đột (conflict)

- Giảm xung đột bằng cách: mỗi người làm thư mục riêng, `git pull` thường xuyên, merge `main` vào nhánh trước khi tạo PR.
- Nếu gặp xung đột: mở file có dấu `<<<<<<<`, `=======`, `>>>>>>>`, giữ phần đúng, xóa các dòng đánh dấu, rồi `git add` và `git commit`. Không chắc phần nào đúng thì hỏi người sửa phần đó.

## 6. Issue và phối hợp

- Mỗi việc trong kế hoạch là một **Issue**, gán cho người phụ trách, gắn nhãn (`feature`, `ui`, `database`, `docs`, `test`, `bug`) và milestone **Giữa kỳ 27/10**.
- Lỗi tìm được khi test: tạo Issue nhãn `bug`, ghi bước tái hiện, kết quả mong đợi và kết quả thực tế, gán cho người phụ trách module đó.
- **Họp nhanh 10 phút mỗi hai ngày:** đã xong gì, sắp làm gì, đang kẹt gì. Kẹt quá 2 ngày thì báo để chia lại việc.
- **Đóng băng tính năng vào 24/10:** từ ngày này chỉ sửa lỗi, không thêm chức năng mới.
