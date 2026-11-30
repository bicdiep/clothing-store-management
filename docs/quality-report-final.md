# BÁO CÁO CHẤT LƯỢNG TỔNG HỢP – CUỐI KỲ

> **Dự án:** Catstume · **Người tổng hợp:** Lê Huỳnh Anh Thư (Leader) – Task T20
> **Ngày chạy:** 30/11/2026 · **Nhánh:** `main` tại commit `0d184c4` (sau PR #68)
> **Môi trường:** Windows 11, .NET SDK 9.0.307 (build `net8.0`), PostgreSQL trên Supabase đã nạp `seed.sql`, chế độ AI theo `.env` của máy chạy

## 1. Kết quả test tự động

Lệnh: `dotnet test catstume/catstume.Api.Tests` · thời gian khoảng 6 phút (các test API dùng chung một database nên chạy tuần tự).

**Lần chạy toàn bộ: 364 test, 363 pass, 1 fail.** Test fail là `TC_AI_06_MissingApiKey_Returns503ProblemDetails` (xem mục 2). Sau khi sửa test, chạy lại nhóm `AiCoreAndRbacTests` được 12/12 pass, nên 363 test còn lại giữ nguyên kết quả và test lỗi đã qua. **Chưa chạy lại toàn bộ 364 test sau khi sửa.**

| Nhóm | Lớp test | Số test |
|---|---|---:|
| Tính tiền (unit, không cần DB) | `OrderPricingTests` | 18 |
| Trạng thái đơn (unit, không cần DB) | `OrderStatusRulesTests` | 21 |
| Đăng nhập | `AuthTests` | 22 |
| Phân quyền | `RbacMatrixTests`, `RoleAccessTests` | 33 + 12 |
| Đơn hàng | `OrderValidationTests`, `OrderFlowTests` | 27 + 2 |
| Khách hàng | `CustomerApiTests` | 45 |
| Quản lý người dùng | `UserManagementApiTests` | 38 |
| Sản phẩm, kho | `ProductInventoryApiTests` | 18 |
| Danh mục, báo cáo | `CategoryApiTests`, `ReportApiTests` | 13 + 15 |
| Ràng buộc database | `DbConstraintTests` | 19 |
| Kiểm thử chéo vòng 2 | `U18CrossTestDiepTests` | 35 |
| AI (lõi, công cụ, phạm vi quyền, đề xuất đơn, báo cáo) | `AiCoreAndRbacTests`, `AiOrderToolScopeTests`, `AiCreateOrderToolTests`, `AiAuditAndOrderToolTests`, `AiSalesReportToolTests` | 12 + 16 + 9 + 5 + 4 |
| **Tổng** | | **364** |

Phần lớn là integration test qua `WebApplicationFactory` gọi API thật tới database; chỉ 39 test (tính tiền, trạng thái đơn) là unit test thuần.

## 2. Lỗi tìm thấy trong lần chạy này

| Mã | Mô tả | Nguyên nhân | Xử lý |
|---|---|---|---|
| TC-AI-06 | Test kỳ vọng `503` khi thiếu `LLM_API_KEY`, thực tế nhận `200` | `Program.cs` chọn `ILlmClient` (mock hay thật) từ `.env` lúc khởi động. Test chỉ thay `LlmOptions` trong DI nên không đổi được client. Máy chạy đặt `LLM_PROVIDER=mock` thì client vẫn là mock và trả lời bình thường | **Lỗi ở test, không phải lỗi API.** `AiMissingKeyApiFactory` nay thay luôn `ILlmClient` bằng client thật, nên test không còn phụ thuộc `LLM_PROVIDER` trong `.env` |

## 3. Bộ test case theo bảng chuẩn (Test case, Mục tiêu, Input, Expected, Actual, Status)

| Tài liệu | Phạm vi |
|---|---|
| [t19-auth-rbac-orders-test-cases.md](test-cases/t19-auth-rbac-orders-test-cases.md) | Tính tiền, Đăng nhập, Phân quyền, Đơn hàng (gồm ca biên) |
| [orders-test-cases.md](test-cases/orders-test-cases.md) | Đơn hàng giữa kỳ (26 ca) |
| [customers-db-test-cases.md](test-cases/customers-db-test-cases.md) | Khách hàng và database |
| [product-inventory-test-cases.md](test-cases/product-inventory-test-cases.md), [k13-product-inventory-rbac-test-cases.md](test-cases/k13-product-inventory-rbac-test-cases.md) | Sản phẩm, kho, quyền |
| [categories-reports-ui-test-cases.md](test-cases/categories-reports-ui-test-cases.md) | Danh mục, báo cáo, giao diện |
| [k14-ai-core-test-cases.md](test-cases/k14-ai-core-test-cases.md) | Lõi AI |
| Báo cáo kiểm thử chéo: [cross-test-customer-db-report.md](test-cases/cross-test-customer-db-report.md), [cross-test-product-inventory-report.md](test-cases/cross-test-product-inventory-report.md), [regression-test-report-2026-10-24.md](test-cases/regression-test-report-2026-10-24.md) | Vòng giữa kỳ và hồi quy |

Postman: [Catstume-Auth](postman/Catstume-Auth.postman_collection.json), [Catstume-Orders](postman/Catstume-Orders.postman_collection.json).

## 4. Đối chiếu yêu cầu với bằng chứng

| Yêu cầu | Bằng chứng |
|---|---|
| Client không nối thẳng database | Luồng đi qua `ApiClient`; kiến trúc ở [architecture-3-tier.md](architecture-3-tier.md) |
| Mọi endpoint yêu cầu đăng nhập (trừ login, health) | `FallbackPolicy` trong `AuthPolicies.cs` + `RbacMatrixTests` (endpoint `access-check/no-attribute` có sẵn để thử tay, chưa có test tự động) |
| Sai vai trò nhận 403, sai token nhận 401 | `RbacMatrixTests` (33), `RoleAccessTests` (12), `AuthTests` (22) |
| Sales chỉ thấy đơn của mình | `RoleAccessTests`, `AiOrderToolScopeTests` |
| Tạo đơn: trừ tồn đúng, server tự tính tiền | `OrderFlowTests`, `OrderPricingTests` |
| Khóa tài khoản có hiệu lực ngay | `UserManagementApiTests` |
| AI không vượt quyền, có nhật ký | `AiCoreAndRbacTests`, `AiAuditAndOrderToolTests` |
| Dữ liệu demo đủ ngưỡng (≥20 sản phẩm, ≥5 danh mục, ≥10 khách, ≥20 đơn, 4 vai trò) | `seed.sql`: 25 sản phẩm, 10 danh mục, 14 khách, 25 đơn, 5 tài khoản |
| Không lộ bí mật trong repo | `tools/scan_secrets.py`, [task-u18-secret-and-seed-audit.md](task-u18-secret-and-seed-audit.md); `.env` nằm trong `.gitignore` |

## 4b. Hạn chế đã biết

- **Đổi/Trả hàng chưa làm.**
- **Test cần database thật:** chạy lại cần `.env` kết nối một database đã `seed.sql`. Test ghi dữ liệu (tạo đơn, đổi tồn), nên không chạy trên database dùng chung đang có người thao tác.
- **Giao diện WinUI chưa có test tự động.** Phần giao diện kiểm thủ công theo bảng test case và quay video demo.
- **Chưa chạy trên máy sạch** tại thời điểm viết báo cáo này (xem mục 5).

## 5. Chạy trên máy sạch

Quy trình: clone repo vào thư mục mới, làm đúng theo `README.md` và `instructions.txt` (tạo `.env`, chạy `schema.sql` và `seed.sql`, bật API, chạy WinUI), ghi lại mọi chỗ vướng.

**Trạng thái: chưa thực hiện.** Cần một máy (hoặc tài khoản Windows) chưa từng cài dự án. Kết quả sẽ ghi vào bảng dưới:

| Bước | Kết quả | Ghi chú lỗi / chỗ vướng |
|---|---|---|
| Clone repo | chưa chạy | |
| Tạo `.env` từ `.env.example` | chưa chạy | |
| `schema.sql`, `seed.sql` cho kết quả 10-25-14-25-5 | chưa chạy | |
| `dotnet run --project catstume/catstume.Api`, `/api/health` trả `Healthy` | chưa chạy | |
| Build và chạy WinUI, đăng nhập `admin` | chưa chạy | |
| Đăng nhập đủ 4 vai trò, menu đúng vai trò | chưa chạy | |
| Tạo một đơn, kiểm tồn giảm | chưa chạy | |
| `dotnet test catstume/catstume.Api.Tests` | chưa chạy trên máy sạch | |
