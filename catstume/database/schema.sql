-- ============================================================
-- catstume - Ứng dụng quản lý cửa hàng quần áo
-- schema.sql (PostgreSQL 14+)
-- Chạy lại nhiều lần được: script xóa bảng cũ rồi tạo lại.
-- ============================================================

DROP TABLE IF EXISTS order_items      CASCADE;
DROP TABLE IF EXISTS orders           CASCADE;
DROP TABLE IF EXISTS product_variants CASCADE;
DROP TABLE IF EXISTS products         CASCADE;
DROP TABLE IF EXISTS categories       CASCADE;
DROP TABLE IF EXISTS customers        CASCADE;

-- 1. Danh mục -------------------------------------------------
CREATE TABLE categories (
    category_id   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name          VARCHAR(100) NOT NULL UNIQUE,
    description   VARCHAR(300),
    is_active     BOOLEAN      NOT NULL DEFAULT TRUE
);

-- 2. Sản phẩm (thông tin chung của một mẫu áo/quần) -----------
CREATE TABLE products (
    product_id    INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    category_id   INT           NOT NULL REFERENCES categories(category_id),
    name          VARCHAR(200)  NOT NULL CHECK (length(trim(name)) > 0),
    brand         VARCHAR(100),
    description   VARCHAR(1000),
    price         NUMERIC(12,0) NOT NULL CHECK (price > 0),      -- giá bán (VND)
    image_url     VARCHAR(300),
    status        VARCHAR(20)   NOT NULL DEFAULT 'Active'
                  CHECK (status IN ('Active', 'Inactive')),      -- đang bán / ngừng bán
    created_at    TIMESTAMP     NOT NULL DEFAULT now()
);
CREATE INDEX ix_products_category ON products(category_id);
CREATE INDEX ix_products_name     ON products(name);

-- 3. Biến thể: size + màu, tồn kho tính theo từng biến thể ----
CREATE TABLE product_variants (
    variant_id    INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    product_id    INT         NOT NULL REFERENCES products(product_id) ON DELETE CASCADE,
    sku           VARCHAR(40) NOT NULL UNIQUE,
    size          VARCHAR(10) NOT NULL,                          -- S, M, L, XL, 29, 30 ...
    color         VARCHAR(30) NOT NULL,
    stock_qty     INT         NOT NULL DEFAULT 0 CHECK (stock_qty >= 0),
    UNIQUE (product_id, size, color)
);
CREATE INDEX ix_variants_product ON product_variants(product_id);

-- 4. Khách hàng -----------------------------------------------
CREATE TABLE customers (
    customer_id   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    full_name     VARCHAR(100) NOT NULL CHECK (length(trim(full_name)) > 0),
    phone         VARCHAR(15)  NOT NULL UNIQUE CHECK (phone ~ '^[0-9]{9,11}$'),
    email         VARCHAR(100),
    address       VARCHAR(300),
    created_at    TIMESTAMP    NOT NULL DEFAULT now()
);

-- 5. Đơn hàng ---------------------------------------------------
CREATE TABLE orders (
    order_id        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    customer_id     INT REFERENCES customers(customer_id),      -- NULL = khách vãng lai
    order_date      TIMESTAMP     NOT NULL DEFAULT now(),
    status          VARCHAR(20)   NOT NULL DEFAULT 'Pending'
                    CHECK (status IN ('Pending','Confirmed','Shipping','Completed','Cancelled')),
    payment_method  VARCHAR(20)   NOT NULL DEFAULT 'Cash'
                    CHECK (payment_method IN ('Cash','Transfer','Card')),
    total_amount    NUMERIC(14,0) NOT NULL DEFAULT 0 CHECK (total_amount >= 0),
    note            VARCHAR(300)
);
CREATE INDEX ix_orders_customer ON orders(customer_id);
CREATE INDEX ix_orders_date     ON orders(order_date);
CREATE INDEX ix_orders_status   ON orders(status);

-- 6. Chi tiết đơn hàng ----------------------------------------
CREATE TABLE order_items (
    order_item_id INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    order_id      INT           NOT NULL REFERENCES orders(order_id) ON DELETE CASCADE,
    variant_id    INT           NOT NULL REFERENCES product_variants(variant_id),
    quantity      INT           NOT NULL CHECK (quantity > 0),
    unit_price    NUMERIC(12,0) NOT NULL CHECK (unit_price >= 0), -- chốt giá tại thời điểm bán
    UNIQUE (order_id, variant_id)
);
CREATE INDEX ix_items_order ON order_items(order_id);
