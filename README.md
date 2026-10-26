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

### Giai đoạn cuối kỳ (Lộ trình phát triển mở rộng):

- [ ] **Kiến trúc 3 tầng (3-Tier):** Tách riêng API Server (ASP.NET Core RESTful Web API), đảm bảo Client không truy cập trực tiếp Database.
- [ ] **Đăng nhập & Xác thực:** Xác thực người dùng qua JWT (JSON Web Token), mã hóa mật khẩu an toàn.
- [ ] **Phân quyền theo vai trò (RBAC):** Kiểm tra quyền hạn chặt chẽ ở phía Server cho 4 vai trò: Admin, Quản lý, Nhân viên bán hàng, Nhân viên kho.
- [ ] **Quy trình Đổi/Trả hàng:** Tiếp nhận và xử lý đổi/trả cho các đơn hàng đã hoàn tất.
- [ ] **Kiểm thử tự động (Automated Testing):** Bổ sung Unit Test, Integration Test và API Test cho các luồng nghiệp vụ trọng yếu.
- [ ] **Tích hợp Trí tuệ nhân tạo (AI Integration):** AI hỗ trợ Quản lý phân tích doanh thu qua API; AI hỗ trợ Nhân viên tư vấn chọn đồ theo ngân sách của khách.

---

## 4. Kiến trúc hệ thống

### Giai đoạn Báo cáo tiến độ Giữa kỳ (Mô hình 2 Tầng):
```
Ứng dụng WinUI 3 Desktop (Client)  ──[Npgsql TCP/SSL]──>  PostgreSQL Database Server (Supabase Cloud)
```
* Client kết nối trực tiếp đến PostgreSQL Server thông qua thư viện Npgsql.
* Cấu hình kết nối được tách biệt trong biến môi trường hoặc file `.env` (bảo vệ bằng `.gitignore`).
* Chi tiết thiết kế xem tại: [`docs/system-analysis-and-design.md`](docs/system-analysis-and-design.md) *(Lưu ý: Tài liệu hoàn thành ở Task T9, đồng bộ sau khi merge PR T9)*.

### Giai đoạn Cuối kỳ (Mô hình 3 Tầng hoàn chỉnh):
```
Ứng dụng Client (WinUI 3)  ──[HTTPS / JSON / JWT]──>  API Server (ASP.NET Core)  ──>  Database Server
```

### Cấu trúc thư mục mã nguồn:
```
clothing-store-management/
├── catstume/                      # Solution và mã nguồn ứng dụng desktop
│   ├── catstume/
│   │   ├── Core/                  # Cấu hình AppConfig, kết nối Database, Theme
│   │   ├── Shared/                # Thành phần UI dùng chung, DialogHelper, Validation
│   │   ├── Products/              # Nghiệp vụ Sản phẩm, Biến thể và Quản lý Kho (Kiên)
│   │   ├── Categories/            # Quản lý Danh mục sản phẩm (Diệp)
│   │   ├── Customers/             # Quản lý Khách hàng và Lịch sử mua hàng (Uyên)
│   │   ├── Orders/                # Quản lý Đơn hàng, Bán hàng, Trạng thái (Thư)
│   │   ├── Reports/               # Thống kê doanh thu, Báo cáo và Dashboard (Diệp)
│   │   └── database/              # Scripts CSDL (schema.sql, seed.sql)
│   └── catstume.sln               # Visual Studio Solution
├── database/                      # Bản sao scripts CSDL dùng cho CI/CD và setup
│   ├── schema.sql                 # Cấu trúc 7 bảng, quan hệ, chỉ mục và ràng buộc
│   └── seed.sql                   # Dữ liệu demo chuẩn (24 SP, 10 DM, 14 KH, 20 Đơn)
└── docs/                          # Tài liệu phân tích, đặc tả và test cases
    ├── system-analysis-and-design.md  # Tài liệu phân tích nghiệp vụ & thiết kế hệ thống (T9)
    ├── test-cases/                # Bảng kịch bản kiểm thử (Test cases) của cả 4 phân hệ
    └── use-cases/                 # Đặc tả chi tiết các Use Case chính
```

---

## 5. Công nghệ sử dụng

| Thành phần | Công nghệ / Thư viện | Ghi chú |
|---|---|---|
| **Ngôn ngữ lập trình** | C# 12 / .NET 8.0 | Nền tảng hiện đại, hiệu năng cao |
| **Giao diện Desktop (UI)** | WinUI 3 (Windows App SDK 1.6) | Giao diện Fluent Design chuẩn Windows 11 |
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
   * Mở file `.env` và điền thông số kết nối Database Server Supabase của bạn (xem hướng dẫn ở Mục 7).

3. **Mở dự án và Chạy chương trình:**
   * Mở file solution `catstume/catstume.sln` bằng Visual Studio 2022.
   * Chờ Visual Studio tự động khôi phục các gói NuGet (Npgsql, Windows App SDK...).
   * Chọn project khởi động: **`catstume (Package)`** hoặc **`catstume`**, cấu hình **`Debug`** hoặc **`Release`**, nền tảng **`x64`**.
   * Nhấn phím **`F5`** (hoặc nút **Start Debugging**) để biên dịch và trải nghiệm ứng dụng.

---

## 7. Cấu hình Database

### 1. Khởi tạo cấu trúc và dữ liệu demo trên Database Server:
Ứng dụng kết nối tới CSDL PostgreSQL (Supabase). Để thiết lập CSDL mới:
1. Tạo một dự án (Project) mới trên [Supabase](https://supabase.com) (hoặc máy chủ PostgreSQL cục bộ).
2. Mở công cụ **SQL Editor** trên trang quản trị Supabase.
3. Chạy toàn bộ nội dung file [`database/schema.sql`](database/schema.sql) để tạo 7 bảng quan hệ, ràng buộc và khóa ngoại.
4. Chạy tiếp toàn bộ nội dung file [`database/seed.sql`](database/seed.sql) để nạp bộ dữ liệu mẫu thực tế.

### 2. Bảng biến cấu hình (Tệp `.env`):
Ứng dụng tự động đọc các biến cấu hình sau từ file `.env` đặt tại thư mục gốc:

| Tên biến môi trường | Giá trị mẫu | Ý nghĩa |
|---|---|---|
| `DB_HOST` | `aws-0-ap-southeast-1.pooler.supabase.com` | Địa chỉ máy chủ CSDL (Host) |
| `DB_PORT` | `6543` | Cổng kết nối (Port - thường là 5432 hoặc 6543) |
| `DB_NAME` | `postgres` | Tên CSDL (Database Name) |
| `DB_USER` | `postgres.<project-ref>` | Tên đăng nhập CSDL |
| `DB_PASSWORD` | *(Mật khẩu an toàn của bạn)* | Mật khẩu tài khoản CSDL |
| `DB_SSL_MODE` | `Require` | Chế độ bảo mật SSL (Bắt buộc với Supabase) |

> ⚠️ **CẢNH BÁO BẢO MẬT:** File `.env` chứa mật khẩu thật đã được cấu hình trong `.gitignore`. Tuyệt đối không xóa `.gitignore` hoặc commit file `.env` thật lên GitHub.

---

## 8. Tài khoản demo và vai trò tương ứng

### Giai đoạn Báo cáo tiến độ Giữa kỳ:
* Ứng dụng vận hành theo mô hình **Một Admin (Toàn quyền quản trị)**. Người dùng có thể thao tác trực tiếp mọi phân hệ: Quản lý sản phẩm, Danh mục, Khách hàng, Bán hàng tạo đơn, Quản lý kho và Xem thống kê doanh thu.

### Giai đoạn Cuối kỳ (Kế hoạch phân quyền RBAC 4 vai trò):

| Vai trò (Role) | Tài khoản demo | Mật khẩu | Phạm vi quyền hạn thực tế |
|---|---|---|---|
| **Admin** | `admin` | `Admin@123` | Toàn quyền cấu hình hệ thống, quản lý tài khoản người dùng, xem toàn bộ dữ liệu |
| **Quản lý (Manager)** | `manager` | `Manager@123` | Quản lý bán hàng, duyệt đơn, xem toàn bộ báo cáo doanh thu & Dashboard KPI |
| **Nhân viên bán hàng (Staff)** | `staff` | `Staff@123` | Tạo đơn hàng tại quầy, tra cứu biến thể, quản lý thông tin khách hàng (Không xem doanh thu tổng) |
| **Nhân viên kho (Warehouse)** | `warehouse` | `Warehouse@123` | Nhập hàng, điều chỉnh kiểm kê, theo dõi biến động tồn kho (Không sửa giá sản phẩm) |

---

## 9. Thông tin thành viên nhóm thực hiện

| STT | Họ và tên | MSSV | Username GitHub | Nhóm tính năng phụ trách chính |
|:---:|---|:---:|:---:|---|
| 1 | **Lê Huỳnh Anh Thư** *(Leader)* | **24120226** | [`lehuynhanhhthu`](https://github.com/lehuynhanhhthu) | **Nền tảng & Đơn hàng:** Khung project, Transaction tạo đơn & trừ kho, Vòng đời trạng thái, Hủy đơn hoàn kho, Bộ lọc đơn, Tài liệu phân tích hệ thống (T1–T11, TR) |
| 2 | **Nguyễn Thanh Hạ Uyên** | **24120243** | [`nguyenthanhhuyen`](https://github.com/nguyenthanhhuyen) | **CSDL & Khách hàng:** Thiết kế schema ERD, Dữ liệu demo seed.sql, CRUD Khách hàng, Lịch sử mua sắm, Xuất hóa đơn in ấn (U1–U10) |
| 3 | **Nguyễn Đình Trung Kiên** | **24120195** | [`tkien-ngdinh`](https://github.com/tkien-ngdinh) | **Sản phẩm & Tồn kho:** Quản lý sản phẩm, Biến thể Size/Màu, Nhập hàng, Kiểm kê tồn, Lịch sử biến động kho, Đối chiếu 7 tiêu chí (K1–K10) |
| 4 | **Dương Thị Bích Diệp** | **24120247** | [`bicdiep`](https://github.com/bicdiep) | **Giao diện & Thống kê:** Cửa sổ chính navigation, UI dùng chung, CRUD Danh mục, Thống kê doanh thu theo ngày/tháng, Dashboard KPI, Kịch bản demo (D1–D8) |

---

*Quy ước làm việc nhóm, quy trình rẽ nhánh và kiểm thử xem chi tiết tại [CONTRIBUTING.md](CONTRIBUTING.md).*
