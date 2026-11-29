# QUY ƯỚC API CONTRACT & MA TRẬN PHÂN QUYỀN 4 VAI TRÒ
> **Dự án:** Catstume - Quản lý cửa hàng thời trang (Kiến trúc 3 tầng)  
> **Áp dụng:** Giai đoạn Cuối kỳ (09/11 – 01/12/2026)  
> **Người biên soạn:** Lê Huỳnh Anh Thư (Leader) - Task T12  

---

## 1. TỔNG QUAN KIẾN TRÚC 3 TẦNG
Hệ thống chuyển đổi từ kiến trúc 2 tầng sang 3 tầng phân định rạch ròi:
1. **Tầng 1 - Presentation Layer (`catstume`):** Ứng dụng Desktop WinUI 3. Đóng vai trò Thin Client, tuyệt đối không kết nối trực tiếp CSDL Supabase, giao tiếp 100% qua HTTP RESTful API.
2. **Tầng 2 - Application Layer (`catstume.Api`):** Máy chủ ASP.NET Core Web API 8.0. Là cổng kiểm soát bảo mật duy nhất, chịu trách nhiệm xác thực JWT, phân quyền RBAC, bọc Database Transaction, kiểm tra tính hợp lệ dữ liệu và xử lý nghiệp vụ trước khi ghi xuống CSDL.
3. **Tầng 3 - Data Layer (PostgreSQL - Supabase):** CSDL đám mây lưu trữ dữ liệu. Chỉ API Server có chuỗi kết nối an toàn (được bảo vệ trong `.env`).
* **Dự án dùng chung (`catstume.Core`):** Chứa các DTO, ViewModel Request/Response, Enum dùng chung giữa Client WinUI và Web API.

---

## 2. MA TRẬN PHÂN QUYỀN 4 VAI TRÒ (RBAC)

Hệ thống định nghĩa 4 vai trò độc lập theo đúng yêu cầu đề bài:
* **Admin (Quản trị viên):** Toàn quyền hệ thống, quản lý tài khoản nhân viên.
* **Manager (Cửa hàng trưởng):** Quản lý vận hành hàng hóa, danh mục, đơn hàng và báo cáo doanh thu toàn hệ thống.
* **Sales (Nhân viên bán hàng):** Lập đơn tại quầy, quản lý khách hàng, chỉ được xem đơn và doanh số của chính mình.
* **Warehouse (Thủ kho):** Quản lý tồn kho, nhập hàng, điều chỉnh kho, chỉ xem danh mục/sản phẩm/đơn hàng.

| Nghiệp vụ / Quyền hạn | Admin | Manager | Sales Staff | Warehouse Staff | Ghi chú kỹ thuật |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **Quản lý người dùng** (thêm, khóa, phân vai trò) |  **Có** |  Không |  Không |  Không | Uyên phụ trách (U13). Không phải Admin $\rightarrow$ `403 Forbidden`. Admin không được tự khóa chính mình. |
| **Sản phẩm & Danh mục** (thêm, sửa, xóa) |  **Có** |  **Có** |  Chỉ xem |  Chỉ xem | Kiên (K13) & Diệp (D10). |
| **Tồn kho & Trạng thái SP** (nhập kho, điều chỉnh) |  **Có** |  **Có** |  Chỉ xem |  **Có** | Kiên phụ trách (K13). |
| **Khách hàng** (thêm, sửa, xóa, tìm kiếm) |  **Có** |  **Có** |  **Có** |  Không | Uyên phụ trách (U12). Thủ kho truy cập $\rightarrow$ `403 Forbidden`. |
| **Khách hàng: Lịch sử mua & tổng chi tiêu** | **Tất cả** | **Tất cả** | **Chỉ đơn mình tạo** | Không | U12. Sales lọc theo `created_by = current_user_id` (giống phạm vi xem đơn). |
| **Đơn hàng: Tạo mới & Chuyển trạng thái** |  **Có** |  **Có** |  **Có** |  Không | Thư phụ trách (T16). Tạo trong 1 Transaction an toàn. |
| **Đơn hàng: Phạm vi tra cứu / Xem danh sách** | **Tất cả** | **Tất cả** | **Chỉ đơn mình tạo** | **Tất cả** (chỉ xem) | Sales lọc theo `created_by = current_user_id`. |
| **Hủy đơn hàng & Hoàn tồn kho** |  **Có** |  **Có** |  Không |  Không | Thư phụ trách (T17). Khóa dòng `FOR UPDATE` chống Race Condition. |
| **Báo cáo doanh thu toàn hệ thống** |  **Có** |  **Có** |  Không |  Không | Diệp phụ trách (D12). Sales gọi API này $\rightarrow$ `403 Forbidden`. |
| **Báo cáo doanh số cá nhân** |  **Có** |  **Có** |  **Có** |  Không | Diệp phụ trách (D12). Sales chỉ xem doanh thu do chính mình bán. |
| **Hỏi đáp AI & Gọi Tools** | Theo quyền | Theo quyền | Theo quyền | Theo quyền | Kiên, Uyên, Diệp. AI tuyệt đối không vượt quyền người đang hỏi. |
| **AI đề xuất tạo đơn (Xác nhận)** |  **Có** |  **Có** |  **Có** |  Không | AI chỉ sinh bản nháp (draft), người dùng bấm Xác nhận mới gọi API tạo đơn. |

> [!IMPORTANT]
> **Nguyên tắc bất di bất dịch:** Toàn bộ quyền hạn phải được kiểm tra và chặn trực tiếp tại tầng Server (`[Authorize(Roles = "...")]`). Việc ẩn/hiện nút trên giao diện WinUI chỉ nhằm tối ưu trải nghiệm (UX), không được coi là cơ chế bảo mật.

---

## 3. QUY ƯỚC RESTful API & PHÂN CÔNG ENDPOINTS

### a. Quy ước chung:
* **Base URL:** `http://localhost:5000/api`
* **Xác thực:** Gửi kèm header `Authorization: Bearer <jwt_token>` trong mọi request yêu cầu đăng nhập.
* **HTTP Method:**
  * `GET`: Truy vấn/Đọc dữ liệu (Idempotent).
  * `POST`: Tạo mới tài nguyên, hoặc các hành động đặc thù (Login, Cancel).
  * `PUT` / `PATCH`: Cập nhật toàn bộ hoặc một phần dữ liệu.
  * `DELETE`: Xóa tài nguyên (ưu tiên Soft Delete `is_active = false`).

### b. Danh sách Endpoints theo phân công:

#### 1. Module Xác thực & Đơn hàng (Thư - Leader: T14, T15, T16, T17):
* `POST /api/auth/login` (Public) - Đăng nhập, trả về JWT Token và thông tin User.
* `POST /api/auth/change-password` (Authenticated) - Đổi mật khẩu.
* `GET  /api/orders` (Admin, Manager, Warehouse, Sales) - Danh sách đơn (Sales tự động lọc theo đơn của mình).
* `GET  /api/orders/{id}` (Admin, Manager, Warehouse, Sales) - Chi tiết đơn hàng. Cả danh sách và chi tiết có `createdByName`, `createdByUsername` (nhân viên lập đơn, `null` với đơn cũ) dùng cho hóa đơn: `docs/task-u14-invoice-api-guide.md`.
* `POST /api/orders` (Admin, Manager, Sales) - Lập đơn hàng mới tại quầy (bọc transaction).
* `PUT  /api/orders/{id}/status` (Admin, Manager, Sales) - Cập nhật trạng thái đơn (Pending $\rightarrow$ Confirmed $\rightarrow$ Shipping $\rightarrow$ Completed).
* `POST /api/orders/{id}/cancel` (Admin, Manager) - Hủy đơn và hoàn tồn kho.

#### 2. Module Khách hàng & Quản lý Người dùng (Uyên: U12, U13, U14):
* `GET  /api/customers` (Admin, Manager, Sales) - Danh sách khách hàng, tìm kiếm theo tên/SĐT.
* `POST /api/customers` (Admin, Manager, Sales) - Thêm khách hàng mới.
* `PUT  /api/customers/{id}` (Admin, Manager, Sales) - Sửa thông tin khách hàng.
* `DELETE /api/customers/{id}` (Admin, Manager, Sales) - Soft delete khách hàng.
* `GET  /api/customers/{id}`, `GET /api/customers/{id}/orders`, `GET /api/customers/{id}/spending` (Admin, Manager, Sales) - Chi tiết, lịch sử mua, tổng chi tiêu (Sales chỉ thấy đơn do mình lập). Chi tiết: `docs/task-u12-customers-api-guide.md`.
* `GET  /api/users` (Chỉ Admin) - Danh sách nhân viên trong hệ thống (lọc `keyword`, `role`, `isActive`).
* `GET  /api/users/{id}` (Chỉ Admin) - Chi tiết một tài khoản.
* `POST /api/users` (Chỉ Admin) - Thêm tài khoản nhân viên mới.
* `PUT  /api/users/{id}/status` (Chỉ Admin) - Khóa/Mở khóa tài khoản (Admin không tự khóa mình).
* `PUT  /api/users/{id}/role` (Chỉ Admin) - Gán vai trò (Admin không tự đổi vai trò của mình).
* `POST /api/users/{id}/reset-password` (Chỉ Admin) - Đặt lại mật khẩu nhân viên. Chi tiết: `docs/task-u13-user-management-guide.md`.

#### 3. Module Sản phẩm & Kho hàng (Kiên: K12, K13):
* `GET  /api/products` (`AllRoles` – Admin, Manager, Sales, Warehouse) - Tra cứu, lọc sản phẩm (danh mục, giá, size, màu, trạng thái).
* `GET  /api/products/{id}` (`AllRoles`) - Xem chi tiết sản phẩm và các biến thể.
* `GET  /api/products/categories` (`AllRoles`) - Lấy danh sách danh mục phục vụ chọn/lọc sản phẩm.
* `POST /api/products` (`AdminOrManager` – Admin, Manager) - Thêm sản phẩm mới.
* `PUT  /api/products/{id}` (`AdminOrManager`) - Cập nhật thông tin sản phẩm.
* `DELETE /api/products/{id}` (`AdminOrManager`) - Xóa sản phẩm (Sales và Warehouse nhận `403`).
* `PUT  /api/products/{id}/status` (`InventoryStaff` – Admin, Manager, Warehouse) - Cập nhật tình trạng mở bán / ngưng bán sản phẩm (Sales nhận `403`).
* `GET  /api/products/low-stock` (`InventoryStaff`) - Cảnh báo các mặt hàng sắp hết tồn kho (Sales nhận `403`).
* `GET  /api/products/{productId}/variants` (`AllRoles`) - Danh sách biến thể của sản phẩm.
* `GET  /api/variants/{variantId}` (`AllRoles`) - Chi tiết một biến thể theo ID.
* `POST /api/products/{productId}/variants` (`AdminOrManager`) - Thêm biến thể mới (Sales và Warehouse nhận `403`).
* `PUT  /api/products/{productId}/variants/{variantId}` (`AdminOrManager`) - Cập nhật biến thể (Sales và Warehouse nhận `403`).
* `DELETE /api/products/{productId}/variants/{variantId}` (`AdminOrManager`) - Xóa biến thể (Sales và Warehouse nhận `403`).
* `GET  /api/inventory` (`AllRoles`) - Tra cứu tồn kho các biến thể.
* `GET  /api/inventory/movements` (`AllRoles`) - Tra cứu lịch sử biến động tồn kho.
* `POST /api/inventory/receive` (`InventoryStaff`) - Nhập kho tăng tồn (Sales nhận `403`).
* `POST /api/inventory/adjust` (`InventoryStaff`) - Điều chỉnh tồn kho sau kiểm kê (Sales nhận `403`).

#### 4. Module Danh mục & Báo cáo (Diệp: D10, D12):
* `GET  /api/categories` (Tất cả vai trò) - Lấy danh sách danh mục.
* `POST /api/categories` (Admin, Manager) - Thêm danh mục mới.
* `PUT  /api/categories/{id}` (Admin, Manager) - Sửa tên/mô tả danh mục.
* `DELETE /api/categories/{id}` (Admin, Manager) - Xóa danh mục.
* `GET  /api/reports/dashboard` (Admin, Manager) - Báo cáo tổng quan, doanh thu ngày/tháng toàn hệ thống.
* `GET  /api/reports/best-selling` (Admin, Manager) - Top sản phẩm bán chạy.
* `GET  /api/reports/my-sales` (Admin, Manager, Sales) - Doanh số của chính nhân viên đang đăng nhập.

#### 5. Module AI Integration (Kiên, Uyên, Diệp: K14, K15, U16, D13):
* `POST /api/ai/chat` (`AllRoles` – Admin, Manager, Sales, Warehouse) - Gửi câu hỏi (kèm lịch sử `user`/`assistant`) tới Trợ lý AI; nhận phản hồi, danh sách `toolCalls` (`allowed`/`denied`/`error`), cờ `hasDeniedTools` và `pendingAction` (dự phòng cho K15). Thiếu token trả `401`, câu hỏi rỗng/quá dài trả `400`, lỗi dịch vụ LLM trả `503`.
* `GET  /api/ai/tools` (`AllRoles`) - Liệt kê các công cụ AI đã đăng ký kèm trạng thái `isAllowed` theo vai trò hiện tại.
* **Cơ chế phân quyền & công cụ K14:** Server trích xuất vai trò từ JWT (`AiUserContext`), kiểm tra `AllowedRoles` tại **Server RBAC Gate** trước khi chạy tool, ghi dấu vết qua `IAiAuditLogger` (hook cho bảng `ai_audit_logs` ở U16):
  * `get_products` (`AllRoles`) - Tra cứu/lọc sản phẩm và chi tiết biến thể qua `IProductRepository`.
  * `get_inventory` (`AllRoles`) - Tra cứu tồn kho biến thể qua `IInventoryRepository`.
  * `get_low_stock` (`InventoryStaff` – Admin, Manager, Warehouse; **Sales bị từ chối `denied`**) - Cảnh báo mặt hàng sắp hết tồn kho qua `IInventoryRepository`.
  * `search_orders` (`AllRoles`; **Sales chỉ thấy đơn do mình lập**) - Tra cứu/xem chi tiết đơn hàng qua `IOrderRepository` (U16).
  * `get_customer_orders` (`OrderStaff` – Admin, Manager, Sales; **Warehouse bị từ chối `denied`**) - Lịch sử mua và tổng chi tiêu của khách qua `ICustomerRepository`; Sales chỉ thấy đơn mình lập (U16).
  * `create_order` (`OrderStaff` – Admin, Manager, Sales; **Warehouse bị từ chối `denied`**) - **Chỉ đề xuất (`isProposalOnly = true`)**, tạo bản thảo và sinh `pendingAction` để người dùng xác nhận trên UI; **AI tuyệt đối không ghi DB khi chưa xác nhận** (K15).
  * Mọi lần gọi tool (allowed/denied) được ghi vào bảng `ai_audit_logs` qua `PgAiAuditLogger` (U16). Chi tiết: `docs/task-u16-ai-audit-order-tools-guide.md` và `docs/test-cases/k15-ai-create-order-test-cases.md`.
* Hướng dẫn cấu hình `.env` (Gemini / Mock) và cách gắn tool mới (U16, D13, K15): xem `docs/ai-core-guide.md`.

---

## 4. ĐỊNH DẠNG XỬ LÝ LỖI CHUẨN RFC 7807 (ProblemDetails)

Mọi phản hồi lỗi từ Server Web API đều tuân thủ định dạng `application/problem+json`:

```json
{
  "type": "https://httpstatuses.com/400",
  "title": "Yêu cầu không hợp lệ",
  "status": 400,
  "detail": "Số lượng sản phẩm trong kho không đủ (chỉ còn 2 sản phẩm).",
  "instance": "/api/orders",
  "traceId": "0HN123456789:00000001"
}
```

### Bảng tra cứu mã phản hồi HTTP chuẩn:
| Mã HTTP | Ý nghĩa | Khi nào trả về? | Phía WinUI Client xử lý |
| :---: | :--- | :--- | :--- |
| **`200 OK`** | Thành công | Đọc dữ liệu, cập nhật dữ liệu thành công. | Hiển thị dữ liệu. |
| **`201 Created`**| Tạo thành công | Đã lưu mới đơn hàng, sản phẩm, khách hàng. | Thông báo thành công, tải lại danh sách. |
| **`400 Bad Request`**| Dữ liệu không hợp lệ | Số lượng âm, vượt tồn kho, thiếu trường bắt buộc. | `ErrorBanner` hiển thị chi tiết lỗi từ `detail`. |
| **`401 Unauthorized`**| Chưa xác thực | Không gửi kèm Token, token sai hoặc token đã hết hạn. | Điều hướng người dùng về màn hình Đăng nhập. |
| **`403 Forbidden`**| Bị từ chối quyền | Nhân viên Sales cố tình xem báo cáo doanh thu toàn quán. | Hiển thị thông báo: *"Bạn không có quyền truy cập chức năng này"*. |
| **`404 Not Found`**| Không tìm thấy | ID đơn hàng, khách hàng hoặc sản phẩm không tồn tại. | Thông báo không tìm thấy bản ghi. |
| **`500 Internal Error`**| Lỗi hệ thống | Mất mạng CSDL, crash code máy chủ chưa bắt kịp. | Thông báo: *"Lỗi máy chủ, vui lòng thử lại sau"*. |

---

## 5. HƯỚNG DẪN KHỞI CHẠY WEB API & SWAGGER UI

Mọi thành viên trong nhóm sau khi pull nhánh về có thể khởi động Web API local theo các bước sau:

1. **Chuẩn bị cấu hình:**
   * Tạo file `.env` ở thư mục gốc của repository (nội dung sao chép từ `catstume/catstume.Api/.env.example`).
   * Điền chuỗi kết nối CSDL Supabase vào biến `DB_CONNECTION_STRING`.

2. **Chạy Web API:**
   Mở PowerShell tại thư mục gốc và gõ:
   ```powershell
   dotnet run --project catstume/catstume.Api
   ```

3. **Mở Swagger UI:**
   * Mở trình duyệt web và truy cập địa chỉ: **`http://localhost:5000/swagger`**
   * Bạn sẽ thấy giao diện Swagger liệt kê các API hiện có và nút **`Authorize`** ở góc trên bên phải để dán mã JWT Bearer Token khi kiểm thử.
