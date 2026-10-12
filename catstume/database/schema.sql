CREATE DATABASE ClothingStore;
-- ============================================================
-- catstume - Ứng dụng quản lý cửa hàng quần áo
-- schema.sql (SQL Server / T-SQL)
-- Chạy lại nhiều lần được: script xóa bảng cũ rồi tạo lại.
-- ============================================================

-- Xóa bảng theo thứ tự (Bảng con xóa trước, bảng cha xóa sau)
DROP TABLE IF EXISTS order_items;
DROP TABLE IF EXISTS orders;
DROP TABLE IF EXISTS product_variants;
DROP TABLE IF EXISTS products;
DROP TABLE IF EXISTS customers;
DROP TABLE IF EXISTS categories;

-- 1. Danh mục -------------------------------------------------
CREATE TABLE categories (
    category_id   INT IDENTITY(1,1) PRIMARY KEY,
    name          NVARCHAR(100) NOT NULL UNIQUE,
    description   NVARCHAR(300),
    is_active     BIT           NOT NULL DEFAULT 1
);

-- 2. Sản phẩm (thông tin chung của một mẫu áo/quần) -----------
CREATE TABLE products (
    product_id    INT IDENTITY(1,1) PRIMARY KEY,
    category_id   INT           NOT NULL REFERENCES categories(category_id),
    name          NVARCHAR(200) NOT NULL CHECK (LEN(TRIM(name)) > 0),
    brand         NVARCHAR(100),
    description   NVARCHAR(1000),
    price         NUMERIC(12,0) NOT NULL CHECK (price > 0),      -- giá bán (VND)
    image_url     VARCHAR(300),
    status        VARCHAR(20)   NOT NULL DEFAULT 'Active'
                  CHECK (status IN ('Active', 'Inactive')),      -- đang bán / ngừng bán
    created_at    DATETIME      NOT NULL DEFAULT GETDATE()
);

CREATE INDEX ix_products_category ON products(category_id);
CREATE INDEX ix_products_name     ON products(name);

-- 3. Biến thể: size + màu, tồn kho tính theo từng biến thể ----
CREATE TABLE product_variants (
    variant_id    INT IDENTITY(1,1) PRIMARY KEY,
    product_id    INT         NOT NULL REFERENCES products(product_id) ON DELETE CASCADE,
    sku           VARCHAR(40) NOT NULL UNIQUE,
    size          VARCHAR(10) NOT NULL,                          -- S, M, L, XL, 29, 30 ...
    color         NVARCHAR(30) NOT NULL,
    stock_qty     INT         NOT NULL DEFAULT 0 CHECK (stock_qty >= 0),
    UNIQUE (product_id, size, color)
);

CREATE INDEX ix_variants_product ON product_variants(product_id);

-- 4. Khách hàng -----------------------------------------------
CREATE TABLE customers (
    customer_id   INT IDENTITY(1,1) PRIMARY KEY,
    full_name     NVARCHAR(100) NOT NULL CHECK (LEN(TRIM(full_name)) > 0),
    phone         VARCHAR(15)  NOT NULL UNIQUE CHECK (phone NOT LIKE '%[^0-9]%' AND LEN(phone) BETWEEN 9 AND 11),
    email         VARCHAR(100),
    address       NVARCHAR(300),
    created_at    DATETIME     NOT NULL DEFAULT GETDATE()
);

-- 5. Đơn hàng ---------------------------------------------------
CREATE TABLE orders (
    order_id        INT IDENTITY(1,1) PRIMARY KEY,
    customer_id     INT REFERENCES customers(customer_id),      -- NULL = khách vãng lai
    order_date      DATETIME      NOT NULL DEFAULT GETDATE(),
    status          VARCHAR(20)   NOT NULL DEFAULT 'Pending'
                    CHECK (status IN ('Pending','Confirmed','Shipping','Completed','Cancelled')),
    payment_method  VARCHAR(20)   NOT NULL DEFAULT 'Cash'
                    CHECK (payment_method IN ('Cash','Transfer','Card')),
    total_amount    NUMERIC(14,0) NOT NULL DEFAULT 0 CHECK (total_amount >= 0),
    note            NVARCHAR(300)
);

CREATE INDEX ix_orders_customer ON orders(customer_id);
CREATE INDEX ix_orders_date     ON orders(order_date);
CREATE INDEX ix_orders_status   ON orders(status);

-- 6. Chi tiết đơn hàng ----------------------------------------
CREATE TABLE order_items (
    order_item_id INT IDENTITY(1,1) PRIMARY KEY,
    order_id      INT           NOT NULL REFERENCES orders(order_id) ON DELETE CASCADE,
    variant_id    INT           NOT NULL REFERENCES product_variants(variant_id),
    quantity      INT           NOT NULL CHECK (quantity > 0),
    unit_price    NUMERIC(12,0) NOT NULL CHECK (unit_price >= 0), -- chốt giá tại thời điểm bán
    UNIQUE (order_id, variant_id)
);

CREATE INDEX ix_items_order ON order_items(order_id);
