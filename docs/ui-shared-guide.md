# HƯỚNG DẪN SỬ DỤNG THÀNH PHẦN GIAO DIỆN DÙNG CHUNG (D2)
*Tác giả: Dương Thị Bích Diệp | Nhóm Catstume*

Tài liệu này hướng dẫn các thành viên trong nhóm (**Uyên, Kiên, Thư**) sử dụng các thành phần giao diện và kiểm tra dữ liệu dùng chung (nằm trong namespace `catstume.Shared`), giúp giao diện đồng bộ và không phải viết lại code xử lý riêng lẻ.

---

## 1. Hộp thoại thông báo (`DialogHelper`)

Namespace: `catstume.Shared`

### 1.1. Thông báo thành công
Dùng khi hoàn tất thao tác thêm/sửa/xóa thành công.
```csharp
using catstume.Shared;

// Hiển thị thông báo thành công
await DialogHelper.ShowSuccessAsync("Đã lưu thông tin khách hàng thành công!");

// Tùy biến tiêu đề
await DialogHelper.ShowSuccessAsync("Đơn hàng #CAT-0012 đã được duyệt.", "Duyệt đơn hàng");
```

### 1.2. Báo lỗi
Dùng khi gặp lỗi nghiệp vụ hoặc ngoại lệ cơ sở dữ liệu.
```csharp
await DialogHelper.ShowErrorAsync("Không thể xóa danh mục đang có sản phẩm liên kết!");
```

### 1.3. Hộp thoại xác nhận (Có/Không)
Dùng trước khi xóa bản ghi, hủy đơn hàng, hoặc thay đổi trạng thái quan trọng.
```csharp
bool confirmed = await DialogHelper.ShowConfirmAsync(
    "Bạn có chắc chắn muốn xóa sản phẩm này không?",
    title: "Xác nhận xóa sản phẩm",
    confirmText: "Xóa",
    cancelText: "Không"
);

if (confirmed)
{
    // Thực hiện xóa dữ liệu trong Database
}
```

---

## 2. Tiện ích kiểm tra dữ liệu nhập (`ValidationHelper`)

Namespace: `catstume.Shared`

### 2.1. Kiểm tra trường bắt buộc
```csharp
var checkName = ValidationHelper.CheckRequired(txtCustomerName.Text, "Họ và tên khách hàng");
if (!checkName.IsValid)
{
    await DialogHelper.ShowErrorAsync(checkName.ErrorMessage!);
    return;
}
```

### 2.2. Kiểm tra Số điện thoại (9-11 chữ số theo chuẩn schema DB)
```csharp
var checkPhone = ValidationHelper.CheckPhone(txtPhone.Text, "Số điện thoại");
if (!checkPhone.IsValid)
{
    await DialogHelper.ShowErrorAsync(checkPhone.ErrorMessage!);
    return;
}
```

### 2.3. Kiểm tra Email
```csharp
// isRequired = false: nếu người dùng không nhập email thì bỏ qua, nếu nhập thì phải đúng cú pháp
var checkEmail = ValidationHelper.CheckEmail(txtEmail.Text, "Email", isRequired: false);
if (!checkEmail.IsValid)
{
    await DialogHelper.ShowErrorAsync(checkEmail.ErrorMessage!);
    return;
}
```

### 2.4. Kiểm tra Giá bán & Tồn kho
```csharp
// Kiểm tra giá bán (mặc định min = 1đ)
var checkPrice = ValidationHelper.CheckPrice(txtPrice.Text, "Giá bán sản phẩm");
if (!checkPrice.IsValid)
{
    await DialogHelper.ShowErrorAsync(checkPrice.ErrorMessage!);
    return;
}

// Kiểm tra số lượng tồn kho (mặc định min = 0)
var checkStock = ValidationHelper.CheckStock(txtStock.Text, "Số lượng tồn kho");
if (!checkStock.IsValid)
{
    await DialogHelper.ShowErrorAsync(checkStock.ErrorMessage!);
    return;
}
```

### 2.5. Gom nhiều điều kiện kiểm tra một lượt (`Combine`)
```csharp
var result = ValidationHelper.Combine(
    ValidationHelper.CheckRequired(txtName.Text, "Tên sản phẩm"),
    ValidationHelper.CheckLength(txtName.Text, "Tên sản phẩm", minLength: 3, maxLength: 200),
    ValidationHelper.CheckPrice(txtPrice.Text, "Giá bán"),
    ValidationHelper.CheckStock(txtStock.Text, "Số lượng tồn")
);

if (!result.IsValid)
{
    await DialogHelper.ShowErrorAsync(result.ErrorMessage!);
    return;
}

// Dữ liệu hợp lệ, an tâm lưu vào Database
```

---

## 3. Hiệu ứng nút bấm 3D Tactile & Shadow (`ProductCardFactory`)

Để các nút bấm hoặc thẻ card của các bạn có phong cách đồng bộ với giao diện chính:
```csharp
// Gắn hiệu ứng nhấn lún 3D tactile push-button cho Button
ProductCardFactory.AttachTactilePress(myButton, pressOffset: 2.0, shadowDepth: 6f);

// Gắn đổ bóng kính cho Card/Border
ProductCardFactory.AttachGlassElevation(myBorderCard, elevation: 8f);
```
