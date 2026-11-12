# HƯỚNG DẪN XÁC THỰC, ĐĂNG NHẬP JWT & PHÂN HỆ AUTH (TASK T14)
> **Dự án:** Catstume - Quản lý cửa hàng thời trang (Kiến trúc 3 tầng)  
> **Áp dụng:** Giai đoạn Cuối kỳ (09/11 – 01/12/2026)  
> **Người thực hiện:** Lê Huỳnh Anh Thư (Leader) - Task T14  
> **Thời gian:** 12/11/2026  
> **Dành cho:** Toàn bộ thành viên trong nhóm (Uyên, Kiên, Diệp, Thư)

---

## 1. TỔNG QUAN TÍNH NĂNG ĐÃ HOÀN THÀNH (TASK T14)

Task T14 hiện thực hóa trọn vẹn luồng xác thực và quản lý phiên làm việc full-stack từ Web API đến Client WinUI 3:

```
[WinUI 3 Client]                                     [ASP.NET Core Web API]                [Supabase PostgreSQL]
  LoginPage.xaml                                       AuthController.cs                     users table
    |-- Input (username, password)                       |-- POST /api/auth/login              |-- LOWER(username)
    |-- Quick Demo Buttons                               |-- BCrypt.Verify ($2a$11$)           |-- is_active = true
    |-- Remember Me (DPAPI)                              |-- Issue JWT (8 hours)               |-- last_login_at (VN Time)
    |                                                    |-- RFC 7807 ProblemDetails
  AuthService.cs <==========(Bearer JWT)===============> TokenService / JwtBearer
    |-- ApiClient.Instance.SetToken()                    |-- [Authorize] /api/auth/me
    |-- CredentialStorage (DPAPI)                        |-- [Authorize] /api/auth/change-password
    |-- ChangePasswordDialog.xaml
```

### Các thành phần chính đã hoàn thành:
1. **Hệ thống Web API (`catstume.Api`):**
   * **Băm & kiểm tra mật khẩu BCrypt chuẩn:** Sử dụng `BCrypt.Net-Next` với workFactor = 11 (khớp định dạng `$2a$11$` được tạo từ pgcrypto migration `002_final.sql`). Tuyệt đối không dùng `EnhancedVerify`.
   * **Truy vấn an toàn CSDL PostgreSQL:** Tra cứu `WHERE LOWER(username) = LOWER(@username)` để hỗ trợ đăng nhập không phân biệt hoa thường; kiểm tra cờ `is_active = true`; tự động cập nhật `last_login_at` theo giờ Việt Nam.
   * **Cấp phát & kiểm tra JWT Bearer Token:** Token có thời hạn (mặc định 480 phút / 8 tiếng), gắn kèm đầy đủ thông tin danh tính (UserId, Username, Role, Email, FullName).
   * **Chuẩn hóa lỗi RFC 7807 (ProblemDetails):** Mọi phản hồi lỗi 400 Bad Request, 401 Unauthorized (khi thiếu token hoặc sai token) đều được định dạng `application/problem+json` đồng nhất.
   * **Endpoints:**
     - `POST /api/auth/login` (Public) - Đăng nhập, nhận JWT token và thông tin User.
     - `POST /api/auth/change-password` (Authenticated) - Đổi mật khẩu tài khoản đang đăng nhập.
     - `GET  /api/auth/me` (Authenticated) - Lấy thông tin tài khoản đang đăng nhập.

2. **Tầng lõi chia sẻ (`catstume.Core`):**
   * `LoginRequest`: Nhận `Username` và `Password`.
   * `LoginResponse`: Chứa `Token`, `TokenType` ("Bearer"), `ExpiresIn` (giây), `UserDto`.
   * `UserDto`: Chứa `Id`, `Username`, `FullName`, `Email`, `Role`, `IsActive`, `CreatedAt`, `LastLoginAt` (tuyệt đối không để lộ `password_hash`).
   * `ChangePasswordRequest`: Nhận `CurrentPassword`, `NewPassword`, `ConfirmPassword`.
   * `RoleNames`: Các hằng số định danh 4 vai trò chuẩn CSDL (`Admin`, `Manager`, `Sales`, `Warehouse`).

3. **Giao diện & Tiện ích Client (`catstume`):**
   * **`LoginPage.xaml` & `LoginPage.xaml.cs`:** Màn hình đăng nhập thiết kế boutique glass theo tone màu chủ đạo dự án. Hỗ trợ phím Enter, hiển thị thông báo lỗi bằng `InfoBar`, có hiệu ứng `ProgressRing`.
   * **Bộ nút điền nhanh 4 tài khoản Demo (1-click fill):** Giúp giảng viên và nhóm kiểm thử chuyển đổi nhanh giữa 4 vai trò mà không cần gõ thủ công.
   * **Ghi nhớ đăng nhập an toàn bằng DPAPI (`CredentialStorage.cs`):** Sử dụng `System.Security.Cryptography.ProtectedData` (Windows Data Protection API) gắn với tài khoản người dùng Windows hiện tại (`CurrentUser`), mã hóa và giải mã an toàn thông tin đăng nhập mà không lưu plain text.
   * **Dịch vụ quản lý phiên (`AuthService.cs`):** Theo dõi `CurrentUser`, `IsAuthenticated`, `CurrentRole`; tự động xóa phiên khi nhận sự kiện 401 Unauthorized từ `ApiClient`.
   * **Hộp thoại đổi mật khẩu (`ChangePasswordDialog.xaml`):** Cho phép người dùng đổi mật khẩu trực tiếp trong app, kiểm tra độ dài tối thiểu và xác nhận mật khẩu.
   * **Tích hợp Header & Profile Flyout (`MainWindow.xaml.cs`):** Hiển thị tên thật, vai trò và chữ cái đại diện (Avatar Initials) của tài khoản đang đăng nhập; menu Flyout cung cấp nút "Đổi mật khẩu" và "Đăng xuất".

---

## 2. DANH SÁCH 4 TÀI KHOẢN DEMO KIỂM THỬ

| Username | Mật khẩu mặc định | Vai trò (Role) | Chức danh hiển thị | Phạm vi quyền hạn chính |
| :--- | :--- | :---: | :--- | :--- |
| **`admin`** | `Admin@123` | **Admin** | Quản trị viên | Toàn quyền quản trị hệ thống, quản lý tài khoản nhân viên (U13). |
| **`manager`** | `Manager@123` | **Manager** | Quản lý cửa hàng | Quản lý sản phẩm, danh mục, đơn hàng, báo cáo doanh thu toàn quán (D12). |
| **`staff`** | `Staff@123` | **Sales** | Nhân viên bán hàng | Lập đơn tại quầy, quản lý khách hàng; chỉ xem đơn của chính mình (T17). |
| **`warehouse`**| `Warehouse@123` | **Warehouse** | Nhân viên kho | Quản lý nhập hàng, điều chỉnh kho (K13); chỉ xem sản phẩm và đơn hàng. |

> [!NOTE]
> * Tên đăng nhập không phân biệt hoa thường (ví dụ: `admin`, `Admin`, `ADMIN` đều hợp lệ).
> * Mật khẩu phân biệt chữ hoa, chữ thường.

---

## 3. THIẾT KẾ CHI TIẾT CÁC ENDPOINT AUTH

### 3.1. Đăng nhập (`POST /api/auth/login`)
* **URL:** `http://localhost:5000/api/auth/login`
* **Quyền:** Public (Không yêu cầu Token).
* **Request Body:**
  ```json
  {
    "username": "admin",
    "password": "Admin@123"
  }
  ```
* **Response `200 OK`:**
  ```json
  {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "tokenType": "Bearer",
    "expiresIn": 28800,
    "user": {
      "id": "11111111-1111-1111-1111-111111111111",
      "username": "admin",
      "fullName": "Quản trị viên",
      "email": "admin@catstume.local",
      "role": "Admin",
      "isActive": true,
      "createdAt": "2026-11-12T14:15:00",
      "lastLoginAt": "2026-11-12T14:25:43"
    }
  }
  ```
* **Response `401 Unauthorized` (Sai thông tin hoặc tài khoản bị khóa):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
    "title": "Xác thực thất bại",
    "status": 401,
    "detail": "Tên đăng nhập hoặc mật khẩu không chính xác.",
    "instance": "/api/auth/login"
  }
  ```
* **Response `400 Bad Request` (Thiếu tham số):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
    "title": "Yêu cầu không hợp lệ",
    "status": 400,
    "detail": "Tên đăng nhập và mật khẩu không được để trống.",
    "instance": "/api/auth/login"
  }
  ```

---

### 3.2. Xem thông tin cá nhân (`GET /api/auth/me`)
* **URL:** `http://localhost:5000/api/auth/me`
* **Quyền:** Yêu cầu header `Authorization: Bearer <token>`
* **Response `200 OK`:**
  Trả về đối tượng `UserDto` tương ứng với tài khoản đang mang mã Token.
* **Response `401 Unauthorized` (Token thiếu hoặc sai):**
  ```json
  {
    "type": "https://httpstatuses.com/401",
    "title": "Chưa xác thực",
    "status": 401,
    "detail": "Bạn cần gửi kèm JWT Bearer Token hợp lệ để truy cập tài nguyên này.",
    "instance": "/api/auth/me"
  }
  ```

---

### 3.3. Đổi mật khẩu (`POST /api/auth/change-password`)
* **URL:** `http://localhost:5000/api/auth/change-password`
* **Quyền:** Yêu cầu header `Authorization: Bearer <token>`
* **Request Body:**
  ```json
  {
    "currentPassword": "Admin@123",
    "newPassword": "Admin@NewPassword456",
    "confirmPassword": "Admin@NewPassword456"
  }
  ```
* **Response `200 OK`:**
  ```json
  {
    "message": "Đổi mật khẩu thành công."
  }
  ```
* **Response `400 Bad Request` (Mật khẩu cũ sai hoặc mật khẩu mới không khớp):**
  ```json
  {
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
    "title": "Đổi mật khẩu thất bại",
    "status": 400,
    "detail": "Mật khẩu hiện tại không chính xác.",
    "instance": "/api/auth/change-password"
  }
  ```

---

## 4. KẾT QUẢ KIỂM THỬ THỰC TẾ (TEST RESULTS)

| STT | Kịch bản kiểm thử | Dữ liệu đầu vào | Kỳ vọng (Expected) | Kết quả thực tế (Actual) | Trạng thái |
| :---: | :--- | :--- | :--- | :--- | :---: |
| 1 | Đăng nhập tài khoản Admin | `admin` / `Admin@123` | HTTP 200, JWT token, Role Admin | HTTP 200, Token 407 ký tự, Role Admin | **PASS** |
| 2 | Đăng nhập tài khoản Manager | `manager` / `Manager@123` | HTTP 200, JWT token, Role Manager | HTTP 200, Token 420 ký tự, Role Manager | **PASS** |
| 3 | Đăng nhập tài khoản Sales | `staff` / `Staff@123` | HTTP 200, JWT token, Role Sales | HTTP 200, Token 412 ký tự, Role Sales | **PASS** |
| 4 | Đăng nhập tài khoản Warehouse | `warehouse` / `Warehouse@123` | HTTP 200, JWT token, Role Warehouse | HTTP 200, Token 419 ký tự, Role Warehouse | **PASS** |
| 5 | Không phân biệt hoa/thường | `ADMIN` / `Admin@123` | HTTP 200, User username = admin | HTTP 200, User: admin | **PASS** |
| 6 | Sai mật khẩu | `admin` / `SaiPass@999` | HTTP 401 ProblemDetails | HTTP 401, detail: "Tên đăng nhập hoặc mật khẩu không chính xác." | **PASS** |
| 7 | Tài khoản không tồn tại | `ghost_user` / `Pass@123` | HTTP 401 ProblemDetails | HTTP 401, detail: "Tên đăng nhập hoặc mật khẩu không chính xác." | **PASS** |
| 8 | Bỏ trống username/password | `""` / `""` | HTTP 400 ProblemDetails | HTTP 400, detail: "Tên đăng nhập và mật khẩu không được để trống." | **PASS** |
| 9 | Gọi endpoint bảo vệ không kèm token | `GET /api/auth/me` (no auth) | HTTP 401 RFC 7807 ProblemDetails | HTTP 401, detail: "Bạn cần gửi kèm JWT Bearer Token hợp lệ..." | **PASS** |
| 10 | Gọi endpoint với token giả mạo | `GET /api/auth/me` (garbage token)| HTTP 401 RFC 7807 ProblemDetails | HTTP 401, detail: "Bạn cần gửi kèm JWT Bearer Token hợp lệ..." | **PASS** |
| 11 | Gọi endpoint với token hợp lệ | `GET /api/auth/me` (valid token) | HTTP 200, thông tin user | HTTP 200, Quản trị viên (Admin) | **PASS** |
| 12 | Đổi mật khẩu: sai pass hiện tại | `current: "Sai"` | HTTP 400, detail lỗi | HTTP 400, "Mật khẩu hiện tại không chính xác." | **PASS** |
| 13 | Đổi mật khẩu: thành công | `new: "Warehouse@Temp456"` | HTTP 200, đăng nhập pass mới được | HTTP 200, đăng nhập pass mới thành công | **PASS** |
| 14 | Hoàn trả mật khẩu gốc demo | Đổi về `Warehouse@123` | HTTP 200, dữ liệu demo nguyên vẹn | HTTP 200, đăng nhập lại thành công | **PASS** |
| 15 | Mã hóa DPAPI lưu thông tin | `SaveCredentials` / `GetSavedCredentials` | Giải mã đúng chuỗi đã lưu | Giải mã chính xác 100% | **PASS** |
