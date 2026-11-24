# K14 – AI Core (Hướng dẫn cấu hình & tích hợp cho cả nhóm)

> **Người thực hiện:** Nguyễn Đình Trung Kiên (K14)  
> **Dành cho:** Diệp (`D13` – Chat AI UI + tool `get_sales_report`), Uyên (`U16` – ghi `ai_audit_logs` + tool `search_orders`, `get_customer_orders`), Kiên (`K15` – `create_order` có xác nhận), Thư (`T18` – integration test & review).

---

## 1. Kiến trúc AI Core

```text
WinUI Client (D13) ── ApiClient (Bearer JWT) ──► AiController (/api/ai/chat, /api/ai/tools)
                                                     │  [Authorize(Policy = AuthPolicies.AllRoles)]
                                                     ▼
                                               AiChatService (Tool-Calling Loop, max 5 vòng)
                                                ├── ILlmClient (OpenAiCompatibleLlmClient [Gemini] | MockLlmClient)
                                                ├── AiPromptBuilder (System Prompt động theo JWT Role)
                                                ├── AiToolRegistry + Server RBAC Gate (chặn trước khi chạy)
                                                ├── IAiAuditLogger (hook cho U16 ghi bảng ai_audit_logs)
                                                └── IAiTool[] ──► Repository/Service Layer ──► PostgreSQL
```

- **Không có đường tắt vào DB:** Mọi tool AI đều inject `IProductRepository`, `IInventoryRepository` (hoặc repository/service tương ứng của từng phân hệ).
- **Bảo mật vai trò:** `AiUserContext` lấy `UserId` và `Role` trực tiếp từ JWT (`HttpContext.User`), tuyệt đối không đọc vai trò từ body client.
- **Chống lách quyền:** Nếu bất kỳ tool nào bị chặn `denied` tại Server RBAC Gate, vòng lặp sẽ khóa không cho gọi thêm tool khác trong lượt đó và gửi phản hồi `FORBIDDEN` để LLM từ chối lịch sự.

---

## 2. Cấu hình LLM qua `.env` (Mặc định: Google Gemini miễn phí)

Thêm các biến sau vào file `.env` ở thư mục gốc repository (**tuyệt đối không commit file `.env`**):

### 2.1. Chạy với Google Gemini (Mặc định – khuyến nghị khi demo)
1. Truy cập Google AI Studio (`https://aistudio.google.com/apikey`) và tạo miễn phí 1 API key.
2. Điền vào `.env`:
```env
LLM_PROVIDER=openai-compatible
LLM_BASE_URL=https://generativelanguage.googleapis.com/v1beta/openai/chat/completions
LLM_API_KEY=<dán_gemini_api_key_của_bạn>
LLM_MODEL=gemini-2.5-flash-lite
LLM_TIMEOUT_SECONDS=30
LLM_MAX_TOOL_ITERATIONS=5
```

### 2.2. Chạy dự phòng với Groq (nếu Gemini chạm hạn mức)
```env
LLM_PROVIDER=openai-compatible
LLM_BASE_URL=https://api.groq.com/openai/v1/chat/completions
LLM_API_KEY=<dán_groq_api_key>
LLM_MODEL=llama-3.3-70b-versatile
```

### 2.3. Chạy chế độ Mock (không cần mạng / không cần API key – dùng cho test tự động & review nhanh)
```env
LLM_PROVIDER=mock
```
Ở chế độ `mock`, toàn bộ luồng `AiController` → `AiChatService` → **Server RBAC Gate** → `IAiAuditLogger` → **Repository dữ liệu thật** vẫn hoạt động đầy đủ.

---

## 3. API Contract cho WinUI Client (Diệp – D13)

DTO dùng chung nằm tại `catstume.Core/DTOs/Ai/AiDtos.cs`.

### 3.1. `POST /api/ai/chat` (`AllRoles`)
**Request (`AiChatRequest`):**
```json
{
  "message": "Kiểm tra giúp tôi các mặt hàng sắp hết tồn kho dưới 10 cái",
  "history": [
    { "role": "user", "content": "Shop có áo thun màu đen không?" },
    { "role": "assistant", "content": "Hiện shop có..." }
  ]
}
```
> Lưu ý: `history` chỉ chấp nhận role `"user"` hoặc `"assistant"` (tối đa 10 tin gần nhất). Tin nhắn hệ thống (`system`) gửi từ client sẽ tự động bị bỏ qua để chống prompt injection.

**Response `200 OK` (`AiChatResponse`):**
```json
{
  "reply": "Xin lỗi, vai trò Sales không có quyền xem danh sách cảnh báo tồn kho thấp...",
  "toolCalls": [
    {
      "toolName": "get_low_stock",
      "arguments": { "threshold": 10 },
      "status": "denied",
      "denyReason": "Vai trò Sales không có quyền sử dụng công cụ 'get_low_stock' (chỉ dành cho: Admin, Manager, Warehouse).",
      "summary": "Bị từ chối do không đủ quyền."
    }
  ],
  "hasDeniedTools": true,
  "pendingAction": null,
  "model": "gemini-2.5-flash-lite"
}
```

**Gợi ý bind UI trong D13:**
- Hiển thị `reply` trong bong bóng chat của AI.
- Hiển thị danh sách `toolCalls` dạng badge nhỏ: `status == "allowed"` (màu xanh + `summary`), `status == "denied"` (màu đỏ/vàng cảnh báo quyền + `denyReason`).
- Nếu `pendingAction != null` (từ K15 `create_order`): hiển thị thẻ tóm tắt `pendingAction.title`, `pendingAction.summary` kèm nút **Xác nhận tạo đơn** / **Hủy**.
- Bắt lỗi `ApiException`: `400` (câu hỏi rỗng/quá 2000 ký tự), `401` (hết phiên → Login), `503` (thiếu `LLM_API_KEY`, hết quota hoặc mất mạng LLM → hiện `ErrorBanner` với `ex.Detail`).

### 3.2. `GET /api/ai/tools` (`AllRoles`)
Trả về `List<AiToolInfoDto>` gồm `name`, `description`, `allowedRoles`, `isAllowed` (tính theo vai trò đang đăng nhập), `isProposalOnly`.

---

## 4. Danh sách Tool đã tích hợp ở K14

| Tool | Vai trò được phép | Repository tái sử dụng | Ghi chú phân quyền |
| :--- | :--- | :--- | :--- |
| `get_products` | Admin, Manager, Sales, Warehouse (`AllRoles`) | `IProductRepository.SearchAsync`, `GetByIdAsync`, `GetCategoriesAsync` | Hỗ trợ lọc tên/danh mục/giá/size/màu hoặc xem chi tiết biến thể theo `productId` |
| `get_inventory` | Admin, Manager, Sales, Warehouse (`AllRoles`) | `IInventoryRepository.GetItemsAsync` | Tra cứu tồn kho theo sản phẩm/SKU/size/màu |
| `get_low_stock` | Admin, Manager, Warehouse (`InventoryStaff`) | `IInventoryRepository.GetLowStockAsync` | **Sales bị chặn (`status = "denied"`) tại Server RBAC Gate**, khớp `GET /api/products/low-stock` |
| `search_orders` (U16) | Admin, Manager, Sales, Warehouse (`AllRoles`) | `IOrderRepository.SearchAsync`, `GetByIdAsync` | **Sales chỉ thấy đơn do mình lập** (`scope = "own"`), khớp `GET /api/orders` |
| `get_customer_orders` (U16) | Admin, Manager, Sales (`OrderStaff`) | `ICustomerRepository.GetOrdersAsync`, `GetSpendingAsync` | Warehouse bị `denied`; Sales chỉ thấy đơn mình lập, khớp `GET /api/customers/{id}/orders` |
| `create_order` (K15) | Admin, Manager, Sales (`OrderStaff`) | `IDbConnectionFactory`, `IProductRepository`, `IInventoryRepository`, `ICustomerRepository` | **Chỉ đề xuất (`isProposalOnly = true`)**, sinh `pendingAction` để người dùng xác nhận trên UI. **Warehouse bị `denied`**; **AI tuyệt đối không ghi DB nếu chưa xác nhận**. |

---

## 5. Hướng dẫn mở rộng cho đồng đội (U16, D13, K15)

### 5.1. Thêm Tool mới (Uyên `U16`, Diệp `D13`, Kiên `K15`)
Chỉ cần **2 bước**, không cần sửa `AiChatService` hay `AiController`:

1. Tạo class implement `IAiTool` (trong `catstume.Api/Services/Ai/Tools/`):
```csharp
public sealed class GetSalesReportTool : IAiTool
{
    public string Name => "get_sales_report";
    public string Description => "Xem báo cáo doanh thu...";
    public IReadOnlyCollection<UserRole> AllowedRoles => new[] { UserRole.Admin, UserRole.Manager, UserRole.Sales };
    public bool IsProposalOnly => false;
    public object ParametersSchema => new { type = "object", properties = new { ... } };

    public async Task<AiToolExecutionResult> ExecuteAsync(JsonElement arguments, AiUserContext user, CancellationToken ct)
    {
        // Lưu ý: dùng user.Role và user.UserId (từ JWT) để giới hạn dữ liệu (VD: Sales chỉ xem doanh số của chính mình)
        ...
        return AiToolExecutionResult.Ok(data, "Đã lấy báo cáo doanh số.");
    }
}
```
2. Đăng ký thêm 1 dòng trong `catstume.Api/Program.cs`:
```csharp
builder.Services.AddScoped<IAiTool, GetSalesReportTool>();
```

### 5.2. Gắn ghi DB `ai_audit_logs` (Uyên – U16)
`AiAuditEntry` đã đảm bảo sẵn mọi ràng buộc `CHECK` của bảng `ai_audit_logs` trong `002_final.sql`:
- `ParametersJson` luôn là JSON object hợp lệ (`jsonb_typeof(parameters) = 'object'`).
- `Status` chỉ nhận `"allowed"` hoặc `"denied"`.
- `DenyReason` khác rỗng (`<= 500` ký tự) khi `denied` và `null` khi `allowed`.

> **Đã làm xong ở U16:** `PgAiAuditLogger` đã được đăng ký mặc định. Chi tiết và câu SQL xem nhật ký: [`task-u16-ai-audit-order-tools-guide.md`](task-u16-ai-audit-order-tools-guide.md).

### 5.3. Hướng dẫn tích hợp K15 `create_order` cho WinUI Client (Diệp – D13)

Khi người dùng (Admin, Manager, Sales) yêu cầu AI tạo đơn hàng tại quầy:
1. Tool `create_order` được gọi với cờ `isProposalOnly = true`. Hệ thống **KHÔNG** tự ý ghi đơn vào database.
2. `AiChatResponse.PendingAction` sẽ trả về đối tượng có cấu trúc:
```json
{
  "actionType": "create_order",
  "title": "Xác nhận tạo đơn hàng mới",
  "summary": "Tạo đơn cho khách Nguyễn Văn A (0901234567): 1x Túi tote canvas (F/Đen). Tổng tiền tạm tính: 149.000đ (Tiền mặt).",
  "payload": {
    "customerId": 1,
    "customerName": "Nguyễn Văn A",
    "customerPhone": "0901234567",
    "paymentMethod": "Cash",
    "note": "Khách mua tại quầy qua AI",
    "totalAmount": 149000,
    "lines": [
      {
        "variantId": 12,
        "productName": "Túi tote canvas",
        "sku": "PTC-DEN-F",
        "size": "F",
        "color": "Đen",
        "quantity": 1,
        "unitPrice": 149000,
        "subtotal": 149000
      }
    ],
    "createOrderRequest": {
      "customerId": 1,
      "paymentMethod": "Cash",
      "note": "Khách mua tại quầy qua AI",
      "lines": [
        { "variantId": 12, "quantity": 1 }
      ]
    }
  }
}
```
3. **Thao tác trên UI (D13):**
   - Khi `PendingAction != null && PendingAction.ActionType == "create_order"`:
     - Hiển thị thẻ tóm tắt với `PendingAction.Title`, `PendingAction.Summary` kèm 2 nút bấm: **"Xác nhận tạo đơn"** (Primary Button) và **"Hủy"** (Secondary Button).
   - Khi người dùng bấm **"Xác nhận tạo đơn"**:
     - Lấy đối tượng `payload.createOrderRequest` gửi tới endpoint `POST /api/orders` bằng `OrderApiService.CreateOrderAsync(request)`.
     - Nhận `201 Created` trả về `CreateOrderResponse` (gồm `orderId`, `totalAmount`, `status`).
     - Hiển thị thông báo thành công: `await DialogHelper.ShowSuccessAsync($"Đã tạo thành công đơn hàng #{res.OrderId}!", "Thành công", XamlRoot);` và ẩn thẻ đề xuất.
   - Khi người dùng bấm **"Hủy"**:
     - Ẩn thẻ đề xuất, không gọi API tạo đơn.

