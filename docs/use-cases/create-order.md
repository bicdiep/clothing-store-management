# Sơ đồ và Đặc tả Use Case: Tạo đơn hàng [Task T9]

## 1. Sơ đồ Use Case (Use Case Diagram)

```mermaid
flowchart LR
    Staff["Nhân viên bán hàng / Thu ngân"]
    Admin["Quản lý / Admin"]

    subgraph System ["Hệ thống Quản lý Cửa hàng Quần áo (Catstume)"]
        UC1(["UC01: Tìm kiếm & Chọn khách hàng"])
        UC2(["UC02: Tìm kiếm biến thể sản phẩm"])
        UC3(["UC03: Thêm sản phẩm vào giỏ"])
        UC4(["UC04: Điều chỉnh số lượng & Kiểm tra tồn kho"])
        UC5(["UC05: Xóa sản phẩm khỏi đơn"])
        UC6(["UC06: Chọn hình thức thanh toán & Ghi chú"])
        UC7(["UC07: Lưu đơn hàng (Tạo hóa đơn)"])
        UC8(["UC08: Hủy đơn đang soạn"])

        UC7 -.->|include: Kiểm tra tồn kho| UC4
        UC7 -.->|include: Cập nhật trừ tồn kho| UC9(["Cập nhật biến động kho (stock_movements)"])
    end

    Staff --> UC1
    Staff --> UC2
    Staff --> UC3
    Staff --> UC4
    Staff --> UC5
    Staff --> UC6
    Staff --> UC7
    Staff --> UC8

    Admin --> Staff
```

---

## 2. Đặc tả Use Case chi tiết: Tạo đơn hàng

| Mục | Nội dung |
|---|---|
| **Mã Use Case** | **UC-ORDER-01** |
| **Tên Use Case** | **Tạo đơn hàng tại quầy (Create Order)** |
| **Tác nhân chính (Actor)** | Nhân viên bán hàng (Staff), Thu ngân, Quản lý (Admin) |
| **Mô tả tóm tắt** | Cho phép nhân viên tạo đơn hàng mới khi khách mua sắm tại cửa hàng, chọn khách hàng, chọn các biến thể quần áo (size, màu), kiểm tra tồn kho tự động, tính thành tiền và lưu đơn hàng vào hệ thống CSDL. |
| **Tiền điều kiện (Preconditions)** | 1. Ứng dụng đã kết nối thành công tới Database Server.<br>2. Dữ liệu danh mục, sản phẩm và biến thể size/màu đã có trong hệ thống. |
| **Hậu điều kiện (Postconditions)** | 1. Một đơn hàng mới được tạo trong bảng `orders`.<br>2. Chi tiết các món hàng được lưu trong bảng `order_items`.<br>3. Số lượng tồn kho của các biến thể tương ứng trong bảng `product_variants` bị trừ đi.<br>4. Lịch sử biến động xuất kho được ghi nhận vào bảng `stock_movements` (reason: `Sale`). |

---

## 3. Luồng sự kiện chính (Main Flow)

1. **Khởi động màn hình:** Nhân viên mở màn hình "Tạo đơn hàng". Hệ thống tải sẵn danh sách sản phẩm mẫu và đặt tổng tiền mặc định là `0 đ`.
2. **Chọn khách hàng:** 
   - Nhân viên nhập tên hoặc số điện thoại vào ô tìm kiếm khách hàng.
   - Hệ thống lọc và gợi ý các khách hàng đang hoạt động (`is_active = TRUE`).
   - Nhân viên bấm chọn khách hàng từ danh sách gợi ý.
3. **Tìm kiếm sản phẩm:**
   - Nhân viên nhập tên sản phẩm, size, màu hoặc mã SKU vào ô tìm kiếm.
   - Hệ thống hiển thị danh sách các biến thể phù hợp kèm đơn giá và số lượng tồn kho thực tế.
4. **Thêm sản phẩm vào đơn:**
   - Nhân viên bấm nút **"Thêm"** tại dòng biến thể mong muốn.
   - Hệ thống kiểm tra: nếu sản phẩm còn hàng (`stock_qty > 0`) và đang bán (`status = 'Active'`), hệ thống thêm sản phẩm vào bảng chi tiết đơn hàng với số lượng mặc định là `1`.
   - Nếu sản phẩm đã có sẵn trong giỏ, hệ thống tự động tăng số lượng lên `1`.
5. **Điều chỉnh số lượng & kiểm tra tồn kho:**
   - Nhân viên có thể tăng/giảm số lượng bằng ô nhập số lượng (`NumberBox`).
   - Hệ thống tự động tính lại **Thành tiền** của từng dòng (`Đơn giá * Số lượng`) và **Tổng tiền** toàn bộ đơn hàng.
   - Nếu số lượng vượt quá số lượng tồn kho khả dụng, hệ thống hiển thị cảnh báo đỏ (`Vượt tồn kho`).
6. **Xác nhận thanh toán:**
   - Nhân viên chọn hình thức thanh toán: `Tiền mặt` (Cash), `Chuyển khoản` (Transfer), hoặc `Thẻ` (Card).
   - Nhân viên nhập ghi chú cho đơn hàng (nếu có).
7. **Lưu đơn hàng:**
   - Nhân viên bấm nút **"Lưu đơn"** (chỉ sáng khi giỏ hàng có từ 1 sản phẩm trở lên).
   - Hệ thống thực thi **Database Transaction**:
     - Khóa dòng (`FOR UPDATE`) kiểm tra lại tồn kho lần cuối.
     - Tạo bản ghi trong bảng `orders`.
     - Tạo các bản ghi chi tiết trong bảng `order_items`.
     - Cập nhật trừ tồn kho trong bảng `product_variants`.
     - Ghi nhận nhật ký xuất kho vào `stock_movements`.
     - Xác nhận (Commit) transaction.
8. **Hoàn tất:** Hệ thống hiển thị hộp thoại thông báo thành công kèm mã đơn hàng mới và tự động làm mới form để sẵn sàng tạo đơn tiếp theo.

---

## 4. Các luồng phụ và luồng ngoại lệ (Alternative & Exception Flows)

* **A1 - Khách vãng lai:** Khách không có thông tin thành viên ➔ Nhân viên để trống ô khách hàng ➔ Hệ thống lưu đơn với `customer_id = NULL`.
* **A2 - Xóa dòng sản phẩm:** Nhân viên bấm nút `✕` tại dòng sản phẩm ➔ Hệ thống loại bỏ dòng đó khỏi giỏ và cập nhật lại tổng tiền.
* **A3 - Hủy đơn đang soạn:** Nhân viên bấm nút **"Hủy"** ➔ Hệ thống hiển thị hộp thoại xác nhận hủy ➔ Nếu đồng ý, giỏ hàng được làm trống hoàn toàn.
* **E1 - Sản phẩm hết hàng hoặc ngưng bán:** Khi nhân viên bấm "Thêm", hệ thống hiển thị thông báo lỗi và từ chối thêm vào giỏ hàng.
* **E2 - Số lượng mua vượt tồn kho khi lưu:** Khi nhân viên bấm "Lưu đơn", nếu tồn kho không đủ để đáp ứng, hệ thống hủy bỏ (Rollback) transaction và thông báo rõ tên sản phẩm thiếu hàng.
* **E3 - Lỗi mất kết nối CSDL:** Nếu xảy ra đứt mạng hoặc lỗi kết nối, hệ thống hủy bỏ transaction và hiển thị thông báo lỗi thân thiện cho người dùng mà không làm mất thông tin đơn đang soạn.

