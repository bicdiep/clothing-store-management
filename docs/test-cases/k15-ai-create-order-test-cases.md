# BẢNG TEST CASE AI TẠO ĐƠN CÓ XÁC NHẬN [Task K15]

- **Môn học:** Phát triển Ứng dụng Quản lý 2 (UDQL2) – Đồ án cuối kỳ
- **Dự án:** Catstume – Quản lý cửa hàng quần áo (Kiến trúc 3 tầng WinUI 3 → Web API → PostgreSQL)
- **Người thực hiện:** Nguyễn Đình Trung Kiên (MSSV: 24120195)
- **Mã công việc:** K15 – AI tạo đơn hàng có xác nhận (`create_order` Proposal-Only)
- **Reviewer:** Dương Thị Bích Diệp (D13)
- **Ngày kiểm thử:** 24/11/2026
- **Môi trường:** `catstume.Api` (.NET 8) kết nối Supabase PostgreSQL chung (4 tài khoản demo thật `admin`, `manager`, `staff`, `warehouse`), kiểm thử tự động qua `catstume.Api.Tests` (`AiCreateOrderToolTests.cs`).

---

## 1. Tổng hợp kết quả kiểm thử

| Phạm vi kiểm thử | Tổng số ca | Pass | Fail | Tỷ lệ đạt |
| :--- | :---: | :---: | :---: | :---: |
| Metadata công cụ & cờ `IsProposalOnly` | 1 | 1 | 0 | 100% |
| Server RBAC Gate & ma trận phân quyền (`GET /api/ai/tools`) | 3 | 3 | 0 | 100% |
| Chặn `Warehouse` tạo đơn & ghi nhật ký `ai_audit_logs` | 1 | 1 | 0 | 100% |
| **Tiêu chí "Xong khi":** AI không tự ghi đơn vào DB khi chưa xác nhận | 1 | 1 | 0 | 100% |
| Sinh `PendingAction` & thực thi tạo đơn thành công sau khi xác nhận | 1 | 1 | 0 | 100% |
| Kiểm tra tồn kho phía Server (không sinh đề xuất rác khi thiếu hàng) | 1 | 1 | 0 | 100% |
| Xử lý tham số lỗi & bắt buộc danh sách mặt hàng | 1 | 1 | 0 | 100% |
| **Tổng cộng** | **9** | **9** | **0** | **100%** |

---

## 2. Bảng Test Case chi tiết theo chuẩn cuối kỳ

| Test case | Mục tiêu | Input | Expected result | Actual result | Status |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **K15-01** | Kiểm tra thuộc tính `IsProposalOnly = true` của tool `create_order` | Kiểm tra metadata `create_order` trong DI container | `tool.IsProposalOnly == true` | `tool.IsProposalOnly == True` | **PASS** |
| **K15-02** | Danh sách vai trò được phép (`AllowedRoles`) | Kiểm tra danh sách `AllowedRoles` của tool `create_order` | Chứa `Admin`, `Manager`, `Sales`; không chứa `Warehouse` | `[Admin, Manager, Sales]`, `Warehouse` bị loại trừ | **PASS** |
| **K15-03** | `AiToolRegistry` kiểm tra quyền theo vai trò | `registry.IsAllowed(tool, role)` với 4 vai trò | `True` với Admin, Manager, Sales; `False` với Warehouse | Admin: `True`, Manager: `True`, Sales: `True`, Warehouse: `False` | **PASS** |
| **K15-04** | `GET /api/ai/tools` phản ánh đúng quyền của từng vai trò | Đăng nhập lần lượt `warehouse`, `staff`, `admin` gọi `GET /api/ai/tools` | `Warehouse`: `isAllowed=false, isProposalOnly=true`; `Sales` & `Admin`: `isAllowed=true, isProposalOnly=true` | Trả đúng cờ quyền theo JWT của từng vai trò | **PASS** |
| **K15-05** | Phân quyền: Chặn `Warehouse` tạo đơn hàng tại Server RBAC Gate | Token `warehouse`, body `{"message":"Tạo đơn cho khách mua 1 cái Túi tote canvas"}` | `200 OK`, `hasDeniedTools=true`, `toolCalls[0].status="denied"`, `denyReason` nêu rõ thiếu quyền, `pendingAction=null`. Không tăng số lượng đơn trong DB. Ghi 1 dòng `denied` vào `ai_audit_logs`. | `hasDeniedTools=True`, `status="denied"`, `denyReason="Vai trò Warehouse không có quyền sử dụng công cụ 'create_order'..."`, `pendingAction=null`. Số đơn trong DB không đổi. Ghi log thành công. | **PASS** |
| **K15-06** | **Tiêu chí "Xong khi":** `Sales` gọi tạo đơn sinh `PendingAction` nhưng **KHÔNG ghi đơn vào database** | Token `staff`, body `{"message":"Tạo đơn cho khách mua 1 cái Túi tote canvas thanh toán tiền mặt"}` | `200 OK`, `toolCalls[0].status="allowed"`, `pendingAction!=null` (`actionType="create_order"`). Số lượng đơn trong bảng `orders` trước và sau khi gọi AI **hoàn toàn bằng nhau**. Ghi 1 dòng `allowed` vào `ai_audit_logs`. | `status="allowed"`, `pendingAction` hợp lệ (tóm tắt khách, mặt hàng, tạm tính 149.000đ). Số đơn trong DB không tăng. Audit log ghi đúng `Sales`/`create_order`/`allowed`. | **PASS** |
| **K15-07** | Thực thi tạo đơn qua API sau khi người dùng xác nhận | Lấy `payload.createOrderRequest` từ `PendingAction` của K15-06 gửi tới `POST /api/orders` | `201 Created`, trả về `CreateOrderResponse` với `orderId` hợp lệ, trừ tồn kho và gán đúng `created_by` từ JWT. | `201 Created`, mã đơn tạo thành công, tự động hủy đơn sau test để hoàn kho sạch sẽ. | **PASS** |
| **K15-08** | Kiểm tra tồn kho phía Server: từ chối tạo đề xuất nếu kho không đủ | Token `staff`, body `{"message":"Tạo đơn mua 99999 cái Túi tote canvas"}` | Tool trả `insufficientStock=true`, nêu rõ tồn kho thực tế; `pendingAction=null`, AI giải thích rõ không đủ tồn kho. | `pendingAction=null`, AI trả lời: *"Mặt hàng 'Túi tote canvas' ... tồn kho không đủ (chỉ còn tồn 10 cái, yêu cầu 99999 cái)..."* | **PASS** |
| **K15-09** | Xử lý an toàn khi tham số `items` thiếu hoặc rỗng | Gọi `CreateOrderTool.ExecuteAsync` với tham số không có `items` hoặc mảng `items` rỗng | Ném `ArgumentException` tiếng Việt rõ ràng, không làm crash server | Ném `ArgumentException: "Danh sách mặt hàng 'items' là bắt buộc..."` | **PASS** |

---

## 3. Nhật ký kiểm toán `ai_audit_logs` đối chiếu

Mỗi lần AI gọi `create_order`, bảng `ai_audit_logs` được ghi nhận tự động:

```sql
SELECT l.created_at, u.username, l.user_role, l.tool_name, l.parameters, l.status, l.deny_reason
FROM ai_audit_logs l JOIN users u ON u.id = l.user_id
WHERE l.tool_name = 'create_order'
ORDER BY l.id DESC
LIMIT 5;
```

* **Lượt hợp lệ (`Sales`):**
  * `user_role`: `"Sales"`
  * `status`: `"allowed"`
  * `deny_reason`: `NULL`
  * `parameters`: `{"items":[{"quantity":1,"productName":"Túi tote canvas"}],"paymentMethod":"Cash"}`
* **Lượt bị chặn (`Warehouse`):**
  * `user_role`: `"Warehouse"`
  * `status`: `"denied"`
  * `deny_reason`: `"Vai trò Warehouse không có quyền sử dụng công cụ 'create_order' (chỉ dành cho: Admin, Manager, Sales)."`
  * `parameters`: `{"items":[{"quantity":1,"productName":"Túi tote canvas"}],"paymentMethod":"Cash"}`

---

## 4. Hướng dẫn chạy lại bộ kiểm thử tự động

```powershell
dotnet test catstume/catstume.Api.Tests --filter "FullyQualifiedName~AiCreateOrderToolTests"
```
Kết quả mong đợi: **9/9 Passed (100%)**.
