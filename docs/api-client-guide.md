# HƯỚNG DẪN SỬ DỤNG APICLIENT DÙNG CHUNG (WINUI 3)
> **Dự án:** Catstume - Quản lý cửa hàng thời trang (Kiến trúc 3 tầng)  
> **Áp dụng:** Giai đoạn Cuối kỳ (09/11 – 01/12/2026)  
> **Người thực hiện:** Lê Huỳnh Anh Thư (Leader) - Task T13  
> **Dành cho:** Toàn bộ thành viên trong nhóm (Uyên, Kiên, Diệp, Thư)

---

## 1. TỔNG QUAN VÀ VAI TRÒ CỦA APICLIENT

Ở giai đoạn Cuối kỳ, hệ thống chuyển từ kiến trúc 2 tầng sang **kiến trúc 3 tầng**:
```
Giao diện WinUI 3  <---(ApiClient)--->  ASP.NET Core Web API (Port 5000)  <--->  PostgreSQL (Supabase)
```
* **Quy tắc tuyệt đối:** Tầng WinUI không kết nối trực tiếp vào Database Supabase bằng `NpgsqlConnection` nữa.
* **Giải pháp:** Mọi module giao diện (Khách hàng, Sản phẩm, Đơn hàng, Danh mục, Báo cáo) đều giao tiếp với Web API thông qua lớp tiện ích dùng chung **`ApiClient.Instance`**.

---

## 2. CÁC TÍNH NĂNG TỰ ĐỘNG CỦA APICLIENT

`ApiClient` đã được cấu hình sẵn để làm thay bạn toàn bộ các công việc phức tạp:
1. **Tự động nhận Base URL:** Tự đọc từ file `.env` (`API_BASE_URL`), mặc định là `http://localhost:5000/api`.
2. **Tự động kẹp Token JWT:** Khi nhân viên đã đăng nhập, `ApiClient` tự động gắn header `Authorization: Bearer <token>` vào mọi yêu cầu.
3. **Tự động chuyển đổi JSON:** Tự parse request/response theo chuẩn `camelCase` (C# `CustomerId` $\leftrightarrow$ JSON `customerId`).
4. **Bóc tách lỗi chuẩn RFC 7807 (ProblemDetails):** Khi server báo lỗi (400, 401, 403, 404, 500), `ApiClient` tự giải mã thông báo lỗi chi tiết của server và ném ra ngoại lệ `ApiException`.
5. **Xử lý mất mạng / Server chưa bật:** Nếu máy chủ API chưa bật hoặc mất mạng, ném ra thông báo tiếng Việt rõ ràng, không làm crash ứng dụng.
6. **Sự kiện toàn cục 401/403:**
   * Khi token hết hạn (401), sự kiện `UnauthorizedOccurred` tự động kích hoạt để giao diện chuyển về màn hình Đăng nhập.
   * Khi truy cập trái quyền (403), sự kiện `ForbiddenOccurred` tự động thông báo.

---

## 3. CÁCH SỬ DỤNG CƠ BẢN (CODE MẪU TỪNG PHƯƠNG THỨC)

Để sử dụng trong các class Service / ViewModel / Code-behind của bạn, chỉ cần thêm namespace:
```csharp
using catstume.Services;
using catstume.Core.DTOs;
```

### a. Lấy dữ liệu danh sách hoặc chi tiết (GET)
```csharp
// 1. Lấy danh sách (Ví dụ: danh sách khách hàng)
List<CustomerDto>? customers = await ApiClient.Instance.GetAsync<List<CustomerDto>>("customers");

// 2. Lấy chi tiết theo ID (Ví dụ: xem đơn hàng số 5)
OrderDto? order = await ApiClient.Instance.GetAsync<OrderDto>($"orders/{orderId}");

// 3. Tìm kiếm kèm query string
var results = await ApiClient.Instance.GetAsync<List<ProductDto>>($"products?search={Uri.EscapeDataString(keyword)}");
```

### b. Tạo mới dữ liệu (POST)
```csharp
// 1. Tạo mới và nhận lại dữ liệu phản hồi từ server
var newCustomer = new CreateCustomerRequest
{
    FullName = "Nguyễn Văn A",
    Phone = "0901234567"
};
CustomerDto? created = await ApiClient.Instance.PostAsync<CreateCustomerRequest, CustomerDto>("customers", newCustomer);

// 2. Gửi lệnh POST không cần nhận dữ liệu trả về (chỉ cần biết thành công)
await ApiClient.Instance.PostAsync($"orders/{orderId}/cancel", new { reason = "Khách đổi ý" });
```

### c. Cập nhật dữ liệu (PUT)
```csharp
// 1. Cập nhật và nhận lại đối tượng sau khi sửa
var updateData = new UpdateProductRequest { Name = "Áo Thun Catstume", Price = 250000 };
ProductDto? updated = await ApiClient.Instance.PutAsync<UpdateProductRequest, ProductDto>($"products/{productId}", updateData);

// 2. Cập nhật trạng thái không cần trả về
await ApiClient.Instance.PutAsync($"orders/{orderId}/status", new { status = "Confirmed" });
```

### d. Xóa dữ liệu (DELETE)
```csharp
// Xóa mềm khách hàng / xóa sản phẩm
await ApiClient.Instance.DeleteAsync($"customers/{customerId}");
```

### e. Kiểm tra kết nối máy chủ (Ping / Health Check)
```csharp
bool isApiAlive = await ApiClient.Instance.PingAsync();
if (!isApiAlive)
{
    // Hiển thị thông báo: "Máy chủ API chưa được khởi chạy!"
}
```

---

## 4. QUẢN LÝ ĐĂNG NHẬP VÀ TOKEN (JWT)

Khi làm màn hình Đăng nhập (T14):
```csharp
// Khi đăng nhập thành công và nhận được JWT token từ /api/auth/login:
ApiClient.Instance.SetToken(loginResponse.Token);

// Kiểm tra xem đã đăng nhập chưa:
if (ApiClient.Instance.IsAuthenticated)
{
    // Đã có token hợp lệ
}

// Khi người dùng bấm Đăng xuất:
ApiClient.Instance.ClearToken();
```

---

## 5. XỬ LÝ LỖI CHUẨN VÀ HIỂN THỊ LÊN GIAO DIỆN (ErrorBanner)

Mọi lỗi từ mạng hoặc phản hồi lỗi từ server đều được bọc trong lớp **`ApiException`**.  
Các bạn (đặc biệt là Diệp D9 khi làm `ErrorBanner`) chỉ cần bắt ngoại lệ này:

```csharp
try
{
    var products = await ApiClient.Instance.GetAsync<List<ProductDto>>("products");
}
catch (ApiException ex)
{
    if (ex.IsNetworkError)
    {
        // Lỗi mất mạng hoặc máy chủ API chưa bật
        errorBanner.ShowError("Không thể kết nối đến máy chủ. Vui lòng kiểm tra kết nối mạng!");
    }
    else if (ex.StatusCode == 400)
    {
        // Lỗi vi phạm nghiệp vụ (VD: hết tồn kho, trùng SĐT, thiếu trường bắt buộc)
        // Thông báo chi tiết chính xác do Server gửi về nằm ở ex.Detail
        errorBanner.ShowError(ex.Detail);
    }
    else if (ex.StatusCode == 403)
    {
        // Lỗi bị từ chối quyền (VD: Nhân viên Sales cố tình xem báo cáo doanh thu)
        errorBanner.ShowError("Bạn không có quyền thực hiện thao tác này!");
    }
    else if (ex.StatusCode == 404)
    {
        errorBanner.ShowError("Không tìm thấy dữ liệu yêu cầu!");
    }
    else
    {
        // Lỗi 500 hoặc lỗi khác
        errorBanner.ShowError($"Lỗi hệ thống ({ex.StatusCode}): {ex.Detail}");
    }
}
catch (Exception ex)
{
    errorBanner.ShowError($"Đã xảy ra lỗi ngoài ý muốn: {ex.Message}");
}
```

---

## 6. LẮNG NGHE SỰ KIỆN PHIÊN ĐĂNG NHẬP HẾT HẠN (401)

Tại `App.xaml.cs` hoặc `MainWindow.xaml.cs`, đăng ký sự kiện để tự động chuyển màn hình khi token hết hạn:

```csharp
// Đăng ký một lần lúc ứng dụng khởi động
ApiClient.Instance.UnauthorizedOccurred += () =>
{
    // Đang chạy trên UI Thread, điều hướng về trang Login
    DispatcherQueue.TryEnqueue(() =>
    {
        // Điều hướng Frame về LoginPage và thông báo phiên làm việc kết thúc
        Frame.Navigate(typeof(LoginPage));
    });
};
```

---

## 7. CẤU HÌNH BIẾN MÔI TRƯỜNG (.env)

Tất cả các bạn tạo hoặc cập nhật file `.env` ở thư mục gốc của repository:
```env
# Địa chỉ Web API cục bộ
API_BASE_URL=http://localhost:5000/api
```

Khi chạy kiểm thử:
1. Mở Terminal 1, chạy Web API:
   ```powershell
   dotnet run --project catstume/catstume.Api
   ```
2. Mở Visual Studio hoặc Terminal 2, chạy ứng dụng WinUI `catstume`. Mọi thao tác sẽ thông suốt qua `ApiClient`!
