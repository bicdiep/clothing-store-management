# 1. Tên đồ án và loại cửa hàng

**Tên đồ án:** Ứng dụng quản lý và bán hàng

**Loại cửa hàng:** Cửa hàng bán quần áo

**Môn học:** UDQL2 và Lập trình Desktop – Trường Đại học Khoa học Tự nhiên, ĐHQG-HCM

---

# 2. Mô tả ngắn về ứng dụng

Ứng dụng giúp chủ cửa hàng quần áo quản lý sản phẩm (theo size và màu), danh mục, khách hàng, đơn hàng và tồn kho, đồng thời xem thống kê doanh thu cơ bản.

> _(Điền thêm 2 đến 3 câu mô tả: ai dùng ứng dụng, giải quyết vấn đề gì của cửa hàng.)_

---

# 3. Danh sách chức năng chính

**Giai đoạn giữa kỳ (một admin, kết nối trực tiếp database server):**

- [ ] Quản lý sản phẩm (thêm, sửa, xóa, tìm kiếm, lọc), biến thể size/màu, ảnh sản phẩm
- [ ] Quản lý danh mục sản phẩm
- [ ] Quản lý khách hàng, xem lịch sử mua hàng
- [ ] Tạo và quản lý đơn hàng, theo dõi trạng thái đơn, tự tính tổng tiền, trừ tồn kho
- [ ] Quản lý tồn kho (nhập hàng, điều chỉnh, cảnh báo sắp hết hàng)
- [ ] Thống kê cơ bản: doanh thu, sản phẩm bán chạy, số đơn theo trạng thái

**Giai đoạn cuối kỳ (dự kiến):**

- [ ] API server, đăng nhập và xác thực
- [ ] Phân quyền theo vai trò (Admin, Quản lý, Nhân viên bán hàng, Nhân viên kho)
- [ ] Kiểm thử chức năng, API và phân quyền
- [ ] Tích hợp AI (tùy chọn)

> _Đánh dấu `[x]` khi chức năng đã hoàn thành._

---

# 4. Kiến trúc hệ thống

**Giữa kỳ:**

```
Ứng dụng  -->  Database Server
```

**Cuối kỳ (dự kiến):**

```
Ứng dụng (Client)  -->  API Server  -->  Database Server
```

Ở phiên bản cuối kỳ, client không truy cập trực tiếp database, mọi thao tác dữ liệu đi qua API server.

**Cấu trúc thư mục:**

```
src/
  Core/         Kết nối database, cấu hình
  Shared/       Thành phần giao diện dùng chung, kiểm tra nhập liệu
  Orders/       Đơn hàng
  Customers/    Khách hàng
  Products/     Sản phẩm và tồn kho
  Categories/   Danh mục
  Reports/      Thống kê, dashboard
database/
  schema.sql    Tạo cấu trúc bảng
  seed.sql      Dữ liệu demo
docs/           Tài liệu phân tích, sơ đồ
```

---

# 5. Công nghệ sử dụng

| Thành phần | Công nghệ |
| --- | --- |
| Ngôn ngữ / Framework | _(điền sau khi nhóm chốt)_ |
| Giao diện | _(điền)_ |
| Database server | _(điền, ví dụ MySQL / SQL Server / PostgreSQL)_ |
| Quản lý mã nguồn | Git, GitHub |
| Công cụ khác | _(điền)_ |

---

# 6. Hướng dẫn cài đặt và chạy chương trình

**Yêu cầu:**

- _(điền: phiên bản ngôn ngữ, IDE, database server cần cài)_

**Các bước:**

1. Clone repository:
   ```bash
   git clone https://github.com/<tên-tài-khoản>/clothing-store-management.git
   cd clothing-store-management
   ```
2. Tạo database và nạp dữ liệu (xem mục 7).
3. Tạo file cấu hình từ file mẫu và điền thông tin của bạn (không commit file này):
   ```bash
   cp .env.example .env
   ```
4. _(điền: cách build và chạy ứng dụng)_

---

# 7. Cấu hình database / API server

**Database:**

1. Tạo database mới trên server.
2. Chạy `database/schema.sql` để tạo bảng.
3. Chạy `database/seed.sql` để nạp dữ liệu demo.

**Biến cấu hình** (đặt trong file `.env`, xem mẫu ở `.env.example`):

| Biến | Ý nghĩa |
| --- | --- |
| _(điền tên biến)_ | Địa chỉ database server |
| _(điền tên biến)_ | Tên database |
| _(điền tên biến)_ | Tên đăng nhập database |
| _(điền tên biến)_ | Mật khẩu database |

> **Lưu ý:** không commit file `.env` hoặc bất kỳ thông tin đăng nhập thật nào lên Git.

**API server (cuối kỳ):** _(bổ sung sau)_

---

# 8. Tài khoản demo và vai trò tương ứng

**Giữa kỳ:** ứng dụng dùng mô hình một admin. _(Ghi rõ nếu có màn hình đăng nhập và tài khoản demo.)_

**Cuối kỳ (dự kiến):**

| Vai trò | Tài khoản | Mật khẩu | Mục đích |
| --- | --- | --- | --- |
| Admin | `admin` | _(điền)_ | Quản lý toàn hệ thống |
| Quản lý | `manager` | _(điền)_ | Xem báo cáo, thống kê |
| Nhân viên bán hàng | `staff` | _(điền)_ | Lập đơn hàng, bán hàng |
| Nhân viên kho | `warehouse` | _(điền)_ | Quản lý tồn kho |

---

# 9. Thông tin thành viên nhóm

| Họ tên | GitHub | Phụ trách |
| --- | --- | --- |
| Lê Huỳnh Anh Thư (leader) | _(điền username)_ | Nền tảng, Đơn hàng, tài liệu |
| Nguyễn Thanh Hạ Uyên | _(điền username)_ | Database, Khách hàng |
| Nguyễn Đình Trung Kiên | _(điền username)_ | Sản phẩm, Tồn kho |
| Dương Thị Bích Diệp | _(điền username)_ | Giao diện chung, Danh mục, Thống kê |

_(Có thể thêm MSSV của từng thành viên nếu giảng viên yêu cầu.)_

---

Quy ước làm việc nhóm (nhánh, commit, Pull Request) xem trong [CONTRIBUTING.md](CONTRIBUTING.md).
