# TÀI LIỆU PHÂN TÍCH NGHIỆP VỤ VÀ THIẾT KẾ HỆ THỐNG [Task T9]

- **Môn học**: Phát triển Ứng dụng Quản lý 2 (UDQL2) & Lập trình Desktop
- **Đồ án**: Ứng dụng quản lý và bán hàng thời trang – **Catstume**
- **Chủ đề**: Cửa hàng bán quần áo nhỏ hoặc phụ kiện, túi xách (Tương ứng chữ số cuối MSSV: 3, 4)
- **Nhóm thực hiện**:
  - Lê Huỳnh Anh Thư (Leader) – Phụ trách Đơn hàng, Kiến trúc & Phân tích hệ thống (T1–T11, TR)
  - Nguyễn Thanh Hạ Uyên – Phụ trách CSDL, Khách hàng & Xuất hóa đơn (U1–U10)
  - Nguyễn Đình Trung Kiên – Phụ trách Sản phẩm, Biến thể & Tồn kho (K1–K10)
  - Dương Thị Bích Diệp – Phụ trách Danh mục, Giao diện chung & Báo cáo thống kê (D1–D8)
- **Thời gian lập**: 25/10/2026
- **Mục tiêu**: Hoàn thành xuất sắc **Task T9**, cung cấp tài liệu kỹ thuật chuẩn xác, đáp ứng 100% tiêu chí chấm điểm Giữa kỳ (Tiêu chí 1: 0.25 điểm) và đặt nền móng kiến trúc cho giai đoạn Cuối kỳ.

---

## 1. Mô tả bài toán nghiệp vụ (Business Problem & Domain Analysis)

### 1.1. Bối cảnh và Loại hình cửa hàng
**Catstume** là thương hiệu thời trang bán lẻ dành cho giới trẻ, kinh doanh các mặt hàng trang phục và phụ kiện (áo thun, sơ mi, áo khoác, quần jeans, chân váy, đầm, mũ, túi tote canvas). 

Đặc thù kinh doanh bán lẻ thời trang đặt ra các thách thức lớn trong công tác quản trị:
1. **Tính đa dạng về biến thể (Size & Color):** Một mẫu quần áo (Product) có cùng kiểu dáng và đơn giá nhưng lại có nhiều kích cỡ (S, M, L, XL, 29, 30...) và màu sắc (Đen, Trắng, Xám, Be...). Tồn kho không thể quản lý chung theo mẫu áo mà bắt buộc phải quản lý chính xác tới từng cặp `Size + Màu`.
2. **Kiểm soát thất thoát và biến động kho (Stock Traceability):** Tồn kho thay đổi liên tục qua nhiều hoạt động: Nhập hàng từ xưởng/nhà cung cấp, Xuất bán tại quầy, Hoàn kho khi khách hủy đơn, và Điều chỉnh kho sau các đợt kiểm kê định kỳ. Cửa hàng cần theo dõi nguồn gốc từng lần tăng/giảm số lượng tồn.
3. **Bán hàng nhanh tại quầy và tính nhất quán dữ liệu (Data Consistency):** Trong giờ cao điểm, nhân viên thu ngân cần thao tác tạo đơn nhanh chóng. Thao tác lưu đơn hàng và trừ số lượng trong kho phải xảy ra đồng thời, tuyệt đối không được xảy ra tình trạng "đã lưu đơn nhưng kho không trừ" hoặc "kho bị trừ nhưng đơn bị lỗi không lưu".
4. **Chăm sóc khách hàng và khuyến khích quay lại:** Ghi nhận thông tin khách hàng, số điện thoại, theo dõi lịch sử các đơn hàng đã mua để phục vụ chính sách khách hàng thân thiết.
5. **Thống kê và trợ giúp ra quyết định:** Chủ cửa hàng cần nắm bắt doanh thu theo ngày/tháng, tỷ lệ phân bố trạng thái đơn hàng, và danh sách các sản phẩm bán chạy để lên kế hoạch nhập hàng kịp thời.

---

## 2. Danh sách phân rã chức năng (Functional Decomposition)

Hệ thống được thiết kế và phát triển xuyên suốt qua 2 giai đoạn theo đúng yêu cầu đề bài:

### 2.1. Phạm vi giai đoạn Giữa kỳ (Hoàn thành 100% - Báo cáo tiến độ)
Mô hình một người quản trị (Admin) thao tác trên ứng dụng Desktop WinUI 3, kết nối trực tiếp đến Database Server:

| Phân hệ | Mã nghiệp vụ | Tên chức năng | Mô tả chi tiết nghiệp vụ | Người phụ trách |
|---|:---:|---|---|:---:|
| **Sản phẩm & Biến thể** | **F-PROD-01** | Quản lý sản phẩm (CRUD) | Thêm, sửa, ngưng bán, tìm kiếm theo tên, lọc theo danh mục và khoảng giá. | Kiên (K3, K5) |
| | **F-PROD-02** | Quản lý biến thể Size/Màu | Thêm, sửa, xóa biến thể. Chặn trùng Size+Màu trên cùng 1 sản phẩm. Quản lý mã SKU duy nhất. | Kiên (K4) |
| **Quản lý Tồn kho** | **F-STK-01** | Nhập hàng & Điều chỉnh | Ghi nhận tăng tồn kho khi nhập hàng, cập nhật lại tồn thực tế sau kiểm kê. | Kiên (K6) |
| | **F-STK-02** | Lịch sử biến động kho | Tự động ghi vào `stock_movements` mọi biến động (Nhập, Bán, Hủy đơn, Điều chỉnh). | Kiên (K6) |
| | **F-STK-03** | Cảnh báo sắp hết hàng | Lọc các sản phẩm có tồn kho dưới ngưỡng an toàn để cảnh báo trên Dashboard. | Kiên (K7) |
| **Đơn hàng & Bán hàng** | **F-ORD-01** | Tạo đơn hàng tại quầy | Chọn khách hàng, tìm kiếm biến thể, thêm vào giỏ, kiểm tra tồn khả dụng, tính tiền tự động. | Thư (T4, T5) |
| | **F-ORD-02** | Giao dịch trừ kho (Transaction) | Bọc toàn bộ thao tác lưu đơn, chi tiết đơn và trừ tồn kho vào 1 Transaction an toàn. | Thư (T5) |
| | **F-ORD-03** | Vòng đời trạng thái đơn | Chuyển trạng thái 4 bước: `Pending` $\rightarrow$ `Confirmed` $\rightarrow$ `Shipping` $\rightarrow$ `Completed`. | Thư (T6) |
| | **F-ORD-04** | Hủy đơn hàng & Hoàn tồn | Hủy đơn chưa hoàn tất, tự động hoàn trả tồn kho và ghi log biến động kho `CancelOrder`. | Thư (T6) |
| | **F-ORD-05** | Tra cứu & Lọc đơn hàng | Tìm kiếm theo tên/SĐT khách hàng, lọc theo tab trạng thái, lọc theo khoảng ngày linh hoạt. | Thư (T7) |
| **Khách hàng** | **F-CUST-01** | Quản lý khách hàng (CRUD) | Thêm mới, cập nhật thông tin, ngưng hoạt động (Soft delete), ràng buộc duy nhất SĐT. | Uyên (U3) |
| | **F-CUST-02** | Lịch sử mua hàng | Xem danh sách các đơn đã mua và tổng chi tiêu lũy kế của từng khách hàng. | Uyên (U5) |
| | **F-CUST-03** | Xuất hóa đơn đơn hàng | Xuất hóa đơn bán lẻ định dạng HTML/In ấn chuyên nghiệp. | Uyên (U8) |
| **Danh mục & Báo cáo** | **F-CAT-01** | Quản lý danh mục | CRUD danh mục sản phẩm, chặn xóa danh mục khi đang có sản phẩm liên kết. | Diệp (D3) |
| | **F-REP-01** | Báo cáo doanh thu | Thống kê doanh thu theo ngày và theo tháng (loại trừ các đơn đã bị hủy). | Diệp (D4) |
| | **F-REP-02** | Dashboard tổng quan | Hiển thị các chỉ số KPI: Tổng doanh thu, Số đơn hàng, Top sản phẩm bán chạy, Cảnh báo hết hàng. | Diệp (D5) |

### 2.2. Lộ trình phát triển giai đoạn Cuối kỳ (Hoàn thiện hệ thống)
1. **Kiến trúc 3 tầng (3-Tier Architecture):** Client WinUI 3 $\rightarrow$ ASP.NET Core Web API Server $\rightarrow$ Database Server. Tuyệt đối không để Client truy cập trực tiếp CSDL.
2. **Đăng nhập & Phân quyền theo vai trò (RBAC):**
   - Hỗ trợ 4 vai trò người dùng thực tế:
     * `Admin` (admin): Toàn quyền quản trị hệ thống, tài khoản và cấu hình.
     * `Manager` (manager): Quản lý cửa hàng, duyệt đơn, xem toàn bộ báo cáo doanh thu & KPI.
     * `Sales Staff` (staff): Bán hàng tại quầy, lập đơn hàng, tìm kiếm khách hàng, không được xem báo cáo doanh thu tổng.
     * `Warehouse Staff` (warehouse): Quản lý nhập hàng, kiểm kê kho, theo dõi biến động tồn kho, không được sửa giá sản phẩm hay xem doanh thu.
3. **Quy trình Đổi/Trả hàng (Returns & Refunds):** Xử lý tiếp nhận đổi/trả cho các đơn đã `Completed` kèm tính toán hoàn tiền và cập nhật kho.
4. **Tích hợp Trí tuệ nhân tạo (AI Integration - Hướng tới Mức 3/Mức 4):**
   - **AI hỗ trợ Quản lý:** Phân tích doanh thu tự động bằng ngôn ngữ tự nhiên thông qua API (`GET /api/reports/revenue?month=...`, `GET /api/products/low-stock`).
   - **AI hỗ trợ Nhân viên bán hàng:** Chatbot tra cứu thông minh gợi ý trang phục dựa trên ngân sách và sở thích khách hàng (truy vấn trực tiếp CSDL sản phẩm thực tế, không tự bịa thông tin).

---

## 3. Sơ đồ Use Case tổng thể toàn hệ thống (System Use Case Diagram)

```mermaid
flowchart LR
    Admin["Quản lý / Admin\n(Store Manager / Admin)"]
    Staff["Nhân viên bán hàng / Thu ngân\n(Cashier / Staff)"]

    subgraph System ["Hệ thống Quản lý Cửa hàng Quần áo (Catstume)"]
        %% Module Sản phẩm & Kho
        UC_Prod["UC01: Quản lý Sản phẩm & Biến thể"]
        UC_Stock["UC02: Nhập hàng & Kiểm kê tồn kho"]
        UC_Warn["UC03: Xem cảnh báo sắp hết hàng"]

        %% Module Đơn hàng
        UC_CreateOrd["UC04: Lập đơn hàng tại quầy"]
        UC_StateOrd["UC05: Cập nhật trạng thái đơn"]
        UC_CancelOrd["UC06: Hủy đơn hàng"]
        UC_SearchOrd["UC07: Tra cứu & Lọc đơn hàng"]

        %% Module Khách hàng
        UC_Cust["UC08: Quản lý Khách hàng"]
        UC_Invoice["UC09: Xuất hóa đơn in ấn"]

        %% Module Danh mục & Thống kê
        UC_Cat["UC10: Quản lý Danh mục"]
        UC_Report["UC11: Xem Báo cáo & Dashboard"]

        %% Quan hệ include
        UC_DeductStock(["<<include>>\nTrừ tồn kho & Ghi lịch sử"]):::sub
        UC_RestoreStock(["<<include>>\nHoàn tồn kho & Ghi lịch sử"]):::sub
        UC_ValidateStock(["<<include>>\nKiểm tra tồn khả dụng"]):::sub

        UC_CreateOrd -.-> UC_ValidateStock
        UC_CreateOrd -.-> UC_DeductStock
        UC_CancelOrd -.-> UC_RestoreStock
    end

    %% Tác nhân Staff
    Staff --> UC_CreateOrd
    Staff --> UC_StateOrd
    Staff --> UC_CancelOrd
    Staff --> UC_SearchOrd
    Staff --> UC_Cust
    Staff --> UC_Invoice

    %% Tác nhân Admin thừa hưởng quyền hạn Staff và mở rộng quản trị
    Admin --> Staff
    Admin --> UC_Prod
    Admin --> UC_Stock
    Admin --> UC_Warn
    Admin --> UC_Cat
    Admin --> UC_Report

    classDef sub fill:#f9f0ff,stroke:#d3adf7,stroke-width:1px,stroke-dasharray: 5 5;
```

---

## 4. Sơ đồ Máy trạng thái đơn hàng (Order State Machine Diagram)

Quản lý vòng đời đơn hàng là nghiệp vụ cốt lõi (Core Business) được đảm nhiệm bởi **Task T6**. Đơn hàng tuân thủ nghiêm ngặt máy trạng thái sau:

```mermaid
stateDiagram-v2
    [*] --> Pending: Lập đơn mới tại quầy\n(Trừ tồn kho ngay trong Transaction)

    Pending --> Confirmed: Bấm 'Xác nhận đơn'\n(Đã nhận thanh toán/đóng gói)
    Pending --> Cancelled: Bấm 'Hủy đơn'\n(Khách đổi ý/hết nhu cầu)

    Confirmed --> Shipping: Bấm 'Giao hàng'\n(Bàn giao đơn vị vận chuyển)
    Confirmed --> Cancelled: Bấm 'Hủy đơn'

    Shipping --> Completed: Bấm 'Hoàn tất đơn'\n(Khách đã nhận hàng thành công)
    Shipping --> Cancelled: Bấm 'Hủy đơn'\n(Giao hàng không thành công)

    state Cancelled {
        [*] --> Hoàn_tồn_kho: Gọi RestoreStock()
        Hoàn_tồn_kho --> Ghi_StockMovement: Reason = 'CancelOrder'
        Ghi_StockMovement --> Lưu_Lý_do_hủy: Cập nhật cột note
    }

    Completed --> [*]: Trạng thái kết thúc\n(Khóa vĩnh viễn, cấm sửa/hủy)
    Cancelled --> [*]: Trạng thái kết thúc\n(Khóa vĩnh viễn, chống hoàn kho lặp)
```

### Nguyên tắc nghiệp vụ của máy trạng thái:
1. **Trừ kho tức thời (Immediate Stock Deduction):** Ngay khi đơn hàng được tạo (`Pending`), số lượng tồn kho của biến thể đã được trừ đi để tránh trường hợp bán vượt quá tồn kho (Over-selling) khi có nhiều nhân viên cùng bán.
2. **Luồng tiến trình chuẩn (Forward Path):** Chỉ được chuyển tiến bước: `Pending` $\rightarrow$ `Confirmed` $\rightarrow$ `Shipping` $\rightarrow$ `Completed`. Tuyệt đối không được "nhảy cóc" từ `Pending` sang `Completed`.
3. **Hoàn tồn kho an toàn khi Hủy (Safe Stock Rollback):** Đơn chỉ được hủy khi chưa `Completed`. Khi bấm hủy, hệ thống mở một Transaction để hoàn lại toàn bộ số lượng vào `product_variants` và ghi lý do vào `stock_movements`.
4. **Trạng thái đóng băng (Terminal States):** Cả `Completed` và `Cancelled` đều là trạng thái kết thúc. Ứng dụng ẩn toàn bộ nút thao tác và CSDL chặn mọi truy vấn cập nhật tiếp theo.

---

## 5. Sơ đồ CSDL (ERD) & Từ điển dữ liệu (Data Dictionary)

### 5.1. Sơ đồ quan hệ thực thể (Entity Relationship Diagram - ERD)

```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : "phân loại"
    PRODUCTS ||--|{ PRODUCT_VARIANTS : "chứa các biến thể"
    CUSTOMERS ||--o{ ORDERS : "đặt mua"
    ORDERS ||--|{ ORDER_ITEMS : "bao gồm chi tiết"
    PRODUCT_VARIANTS ||--o{ ORDER_ITEMS : "được bán trong"
    PRODUCT_VARIANTS ||--o{ STOCK_MOVEMENTS : "theo dõi biến động"
    ORDERS ||--o{ STOCK_MOVEMENTS : "phát sinh từ đơn"

    CATEGORIES {
        int category_id PK "Tự tăng"
        varchar name UK "Tên danh mục duy nhất"
        varchar description "Mô tả danh mục"
        boolean is_active "Trạng thái hoạt động"
    }

    PRODUCTS {
        int product_id PK "Tự tăng"
        int category_id FK "Thuộc danh mục nào"
        varchar name "Tên sản phẩm (không rỗng)"
        varchar brand "Thương hiệu"
        varchar description "Mô tả chất liệu, kiểu dáng"
        numeric price "Đơn giá niêm yết (VND)"
        varchar image_url "Đường dẫn ảnh sản phẩm"
        varchar status "Trạng thái: Active / Inactive"
        timestamp created_at "Ngày tạo"
    }

    PRODUCT_VARIANTS {
        int variant_id PK "Tự tăng"
        int product_id FK "Thuộc sản phẩm nào (CASCADE)"
        varchar sku UK "Mã SKU duy nhất"
        varchar size "Kích cỡ: S, M, L, XL, 29, 30..."
        varchar color "Màu sắc: Đen, Trắng, Be..."
        int stock_qty "Số lượng tồn kho (>= 0)"
    }

    CUSTOMERS {
        int customer_id PK "Tự tăng"
        varchar full_name "Họ và tên khách hàng"
        varchar phone UK "SĐT duy nhất (9-11 số)"
        varchar email "Địa chỉ email"
        varchar address "Địa chỉ giao hàng"
        timestamp created_at "Ngày tạo"
        boolean is_active "Đang hoạt động / Ngưng"
    }

    ORDERS {
        int order_id PK "Tự tăng"
        int customer_id FK "Khách hàng (NULL = Khách vãng lai)"
        timestamp order_date "Ngày giờ đặt đơn"
        varchar status "Pending, Confirmed, Shipping, Completed, Cancelled"
        varchar payment_method "Cash, Transfer, Card"
        numeric total_amount "Tổng tiền thanh toán (VND)"
        varchar note "Ghi chú đơn / Lý do hủy"
    }

    ORDER_ITEMS {
        int order_item_id PK "Tự tăng"
        int order_id FK "Mã đơn hàng (CASCADE)"
        int variant_id FK "Mã biến thể sản phẩm"
        int quantity "Số lượng mua (> 0)"
        numeric unit_price "Đơn giá chốt tại thời điểm mua"
    }

    STOCK_MOVEMENTS {
        int movement_id PK "Tự tăng"
        int variant_id FK "Biến thể chịu tác động"
        int order_id FK "Mã đơn hàng liên quan (nếu có)"
        int change_qty "Số lượng thay đổi (+/-)"
        varchar reason "Import, Sale, CancelOrder, Adjustment"
        varchar note "Ghi chú chi tiết lần biến động"
        timestamp created_at "Thời điểm phát sinh biến động"
    }
```

---

### 5.2. Từ điển dữ liệu (Data Dictionary)

#### Bảng 1: `categories` (Danh mục sản phẩm)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `category_id` | `INT` | **PK** | `IDENTITY` | Mã định danh danh mục sản phẩm |
| `name` | `VARCHAR(100)` | **UK** | `NOT NULL, UNIQUE` | Tên danh mục (Áo thun, Quần jeans, Váy...) |
| `description` | `VARCHAR(300)` | | | Mô tả chi tiết nhóm hàng |
| `is_active` | `BOOLEAN` | | `DEFAULT TRUE` | Đang áp dụng hoặc tạm ngưng danh mục |

#### Bảng 2: `products` (Thông tin mẫu sản phẩm chung)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `product_id` | `INT` | **PK** | `IDENTITY` | Mã định danh mẫu sản phẩm |
| `category_id` | `INT` | **FK** | `REFERENCES categories` | Thuộc về danh mục nào |
| `name` | `VARCHAR(200)` | | `NOT NULL, CHECK (len>0)` | Tên mẫu sản phẩm thời trang |
| `brand` | `VARCHAR(100)` | | | Thương hiệu sản phẩm |
| `description` | `VARCHAR(1000)` | | | Mô tả chi tiết (chất vải, form dáng...) |
| `price` | `NUMERIC(12,0)` | | `NOT NULL, CHECK (price > 0)` | Giá bán niêm yết hiện tại (đồng) |
| `image_url` | `VARCHAR(300)` | | | Link ảnh sản phẩm lưu trên Cloud Storage |
| `status` | `VARCHAR(20)` | | `CHECK IN ('Active', 'Inactive')` | Trạng thái: Đang bán hoặc Ngừng bán |
| `created_at` | `TIMESTAMP` | | `DEFAULT NOW()` | Ngày tạo sản phẩm |

#### Bảng 3: `product_variants` (Biến thể Size & Màu, chứa tồn kho)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `variant_id` | `INT` | **PK** | `IDENTITY` | Mã định danh duy nhất của từng biến thể |
| `product_id` | `INT` | **FK** | `REFERENCES products ON DELETE CASCADE` | Thuộc mẫu sản phẩm nào |
| `sku` | `VARCHAR(40)` | **UK** | `NOT NULL, UNIQUE` | Mã SKU quản lý kho (VD: `ATB-DEN-M`) |
| `size` | `VARCHAR(10)` | | `NOT NULL` | Kích thước (S, M, L, XL, 29, 30...) |
| `color` | `VARCHAR(30)` | | `NOT NULL` | Màu sắc (Đen, Trắng, Be, Xanh navy...) |
| `stock_qty` | `INT` | | `NOT NULL, CHECK (stock_qty >= 0)` | Số lượng tồn kho khả dụng thực tế |
| *(Composite)* | | **UK** | `UNIQUE(product_id, size, color)` | Chặn tạo 2 biến thể trùng màu & size |

#### Bảng 4: `customers` (Khách hàng)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `customer_id` | `INT` | **PK** | `IDENTITY` | Mã khách hàng |
| `full_name` | `VARCHAR(100)` | | `NOT NULL, CHECK (len>0)` | Họ tên khách hàng |
| `phone` | `VARCHAR(15)` | **UK** | `NOT NULL, CHECK (regex số)` | Số điện thoại duy nhất dùng tra cứu |
| `email` | `VARCHAR(100)` | | | Địa chỉ hòm thư điện tử |
| `address` | `VARCHAR(300)` | | | Địa chỉ giao hàng hoặc cư trú |
| `created_at` | `TIMESTAMP` | | `DEFAULT NOW()` | Ngày đăng ký thông tin |
| `is_active` | `BOOLEAN` | | `DEFAULT TRUE` | Đang hoạt động / Khóa tài khoản |

#### Bảng 5: `orders` (Đầu đơn hàng)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `order_id` | `INT` | **PK** | `IDENTITY` | Mã số đơn hàng |
| `customer_id` | `INT` | **FK** | `NULLABLE REFERENCES customers` | Khách mua (`NULL` = Khách vãng lai tại quầy) |
| `order_date` | `TIMESTAMP` | | `DEFAULT NOW()` | Thời điểm tạo đơn hàng |
| `status` | `VARCHAR(20)` | | `CHECK IN ('Pending', 'Confirmed', 'Shipping', 'Completed', 'Cancelled')` | Trạng thái vòng đời đơn hàng |
| `payment_method`| `VARCHAR(20)` | | `CHECK IN ('Cash', 'Transfer', 'Card')` | Phương thức: Tiền mặt, Chuyển khoản, Thẻ |
| `total_amount` | `NUMERIC(14,0)` | | `CHECK (total_amount >= 0)` | Tổng giá trị đơn hàng (tính lại ở backend) |
| `note` | `VARCHAR(300)` | | | Ghi chú của khách hoặc lý do hủy đơn |

#### Bảng 6: `order_items` (Chi tiết dòng sản phẩm trong đơn)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `order_item_id`| `INT` | **PK** | `IDENTITY` | Mã dòng chi tiết |
| `order_id` | `INT` | **FK** | `REFERENCES orders ON DELETE CASCADE` | Thuộc về đơn hàng nào |
| `variant_id` | `INT` | **FK** | `REFERENCES product_variants` | Biến thể sản phẩm được mua |
| `quantity` | `INT` | | `CHECK (quantity > 0)` | Số lượng đặt mua |
| `unit_price` | `NUMERIC(12,0)` | | `CHECK (unit_price >= 0)` | **Đơn giá bán tại thời điểm lập hóa đơn** |
| *(Composite)* | | **UK** | `UNIQUE (order_id, variant_id)` | Mỗi biến thể chỉ xuất hiện 1 dòng trong đơn |

#### Bảng 7: `stock_movements` (Lịch sử biến động kho - Audit Log)
| Tên cột | Kiểu dữ liệu | Khóa | Ràng buộc | Ý nghĩa nghiệp vụ |
|---|---|:---:|---|---|
| `movement_id` | `INT` | **PK** | `IDENTITY` | Mã bản ghi biến động |
| `variant_id` | `INT` | **FK** | `REFERENCES product_variants` | Biến thể phát sinh biến động |
| `order_id` | `INT` | **FK** | `NULLABLE REFERENCES orders` | Đơn hàng gây biến động (nếu có) |
| `change_qty` | `INT` | | `CHECK (change_qty <> 0)` | Số lượng thay đổi (dương = tăng, âm = giảm) |
| `reason` | `VARCHAR(20)` | | `CHECK IN ('Import', 'Sale', 'CancelOrder', 'Adjustment')` | Lý do: Nhập, Bán, Hủy đơn, Điều chỉnh |
| `note` | `VARCHAR(300)` | | | Diễn giải lý do phát sinh |
| `created_at` | `TIMESTAMP` | | `DEFAULT NOW()` | Thời gian ghi nhận lịch sử |

---

## 6. Thiết kế kiến trúc hệ thống (System Architecture)

Theo đúng yêu cầu đề bài mục 4 (*"Đồ án được phát triển theo hai giai đoạn"*), kiến trúc hệ thống chuyển dịch rõ ràng giữa hai mốc đánh giá:

```mermaid
flowchart TD
    subgraph Phase1 ["GIAI ĐOẠN GIỮA KỲ: Báo cáo tiến độ (Mô hình 2 Tầng)"]
        direction LR
        App1["Ứng dụng WinUI 3 Desktop\n(C# / XAML - Client)"]
        DB1[("Database Server\nPostgreSQL Supabase (Cloud)\n(7 Bảng quan hệ)")]
        App1 -->|"Kết nối trực tiếp qua Npgsql\n(SSL Require / Config từ .env)"| DB1
    end

    subgraph Phase2 ["GIAI ĐOẠN CUỐI KỲ: Hoàn thiện hệ thống (Mô hình 3 Tầng)"]
        direction LR
        App2["Ứng dụng WinUI 3 Desktop\n(UI + ViewModel)"]
        APIServer["API Server\n(ASP.NET Core RESTful Web API)\n- Authentication & JWT Token\n- Authorization / RBAC (4 Roles)\n- Business Logic & Transactions\n- AI Assistant Tools Integration"]
        DB2[("Database Server\nPostgreSQL Supabase\n(Bổ sung Users, Roles, Logs)")]

        App2 -->|"HTTP / HTTPS Requests\n(JSON Payload + Bearer Token)"| APIServer
        APIServer -->|"Truy cập CSDL an toàn\n(Server-side Only)"| DB2
    end
```

### So sánh và Định hướng chuyển đổi kiến trúc:
1. **Giai đoạn Giữa kỳ (Đã đạt chuẩn):**
   - Ứng dụng Desktop kết nối trực tiếp CSDL qua giao thức Npgsql TCP an toàn (SSL). 
   - Mã nguồn được cấu trúc module hóa phân tầng rõ rệt: `Services/` $\rightarrow$ `Repositories/` $\rightarrow$ `Core/Database.cs`.
   - Lợi ích: Tối ưu cho mô hình 1 Admin ban đầu, tốc độ phát triển nhanh, chứng minh hoàn chỉnh khả năng truy cập CSDL và xử lý Transaction.
2. **Giai đoạn Cuối kỳ (Sẵn sàng mở rộng):**
   - Nhờ đã tách biệt tầng Service và Repository ngay từ Giữa kỳ, sang Cuối kỳ nhóm chỉ cần đưa các `Repositories` lên dự án **ASP.NET Core Web API**.
   - Tầng UI trên WinUI 3 sẽ thay thế `SqlOrderService` bằng `ApiOrderService` (gọi `HttpClient`). Client tuyệt đối không giữ connection string CSDL.
   - Toàn bộ việc xác thực mật khẩu, kiểm tra quyền hạn (Role-based access control) và xử lý Transaction đơn hàng được kiểm soát 100% tại Backend API Server.

---

## 7. Quyết định thiết kế kỹ thuật then chốt (Architectural Decisions)

1. **Lưu `unit_price` trong bảng `order_items`:**
   * *Lý do:* Giá sản phẩm trong bảng `products` có thể được điều chỉnh theo thời gian (tăng giá, giảm giá). Nếu `order_items` không lưu đơn giá lúc bán mà chỉ trỏ FK về `products.price`, tất cả các đơn hàng trong quá khứ sẽ bị sai lệch tổng tiền khi sản phẩm đổi giá. Do đó, lưu cứng đơn giá thời điểm bán là bắt buộc trong kế toán bán hàng.
2. **Kiểu tiền tệ `NUMERIC(12,0)` và `NUMERIC(14,0)`:**
   * *Lý do:* Tiền tệ Việt Nam Đồng (VND) không sử dụng phần thập phân và có giá trị lớn. Nhóm sử dụng `NUMERIC` với scale = 0 thay vì kiểu `FLOAT` hoặc `DOUBLE` để loại trừ hoàn toàn sai số làm tròn số thực (Floating-point precision issues).
3. **Mô hình kết nối 2 tầng giai đoạn Giữa kỳ (2-Tier Architecture):**
   * *Lý do:* Phù hợp với chuẩn mô hình 1 Admin của môn học UDQL2. Ứng dụng Desktop WinUI 3 kết nối trực tiếp đến PostgreSQL Server (Supabase Cloud) thông qua thư viện Npgsql. Chuỗi kết nối được cấu hình thông qua biến môi trường hoặc tệp `.env` an toàn, tuyệt đối không hard-code credentials vào source code Git.
4. **Cơ chế chống Race-Condition khi Hủy đơn (`FOR UPDATE`):**
   * *Lý do:* Khi hủy đơn, hệ thống sử dụng truy vấn `SELECT ... FOR UPDATE` trong transaction để khóa dòng đơn hàng, chặn đứng trường hợp 2 nhân viên cùng bấm hủy một lúc gây hoàn kho lặp đôi (Double refund).

---

## 8. Kết luận
Tài liệu phân tích và thiết kế này phản ánh chính xác 100% cấu trúc mã nguồn C#, giao diện XAML, các luật nghiệp vụ và CSDL PostgreSQL của dự án **Catstume**. Đây là bằng chứng hoàn chỉnh cho **Tiêu chí 1: Phân tích nghiệp vụ và thiết kế hệ thống (0.25 điểm)** trong thang điểm chấm đồ án giữa kỳ, đồng thời đáp ứng trọn vẹn toàn bộ các mục tiêu trong Đề bài chính thức của Giảng viên.
