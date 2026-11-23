-- ============================================================
-- catstume - Migration 002_final (U11) - phần cuối kỳ
-- PostgreSQL 15+ / Supabase
--
-- Nội dung:
--   1. Bảng users (đăng nhập, phân quyền 4 vai trò, khóa/mở tài khoản)
--   2. orders.created_by -> users.id (đơn cũ gán cho admin)
--   3. Bảng ai_audit_logs (nhật ký lệnh AI được phép / bị từ chối)
--   4. RLS + thu hồi quyền anon/authenticated (chỉ API được truy cập DB)
--   5. 4 tài khoản demo tối thiểu (seed.sql - U15 - tạo đủ 5 tài khoản và đặt lại mật khẩu)
--
-- Idempotent: chạy lại nhiều lần không lỗi, không mất dữ liệu.
-- Không chứa secret: connection string nằm trong .env của API.
-- ============================================================

BEGIN;

-- 0. Extension pgcrypto (crypt, gen_salt) ---------------------
-- Supabase cài extension vào schema "extensions" (đã có sẵn pgcrypto).
-- Postgres thường: tạo schema "extensions" nếu chưa có cho đồng nhất.
-- Nếu pgcrypto đã nằm ở schema khác (vd public), lệnh dưới là no-op;
-- search_path bên dưới có cả public và extensions nên vẫn gọi được crypt().
CREATE SCHEMA IF NOT EXISTS extensions;
CREATE EXTENSION IF NOT EXISTS pgcrypto WITH SCHEMA extensions;

-- Chỉ có hiệu lực trong transaction này (SET LOCAL)
SET LOCAL search_path = public, extensions;

-- 1. Bảng users -----------------------------------------------
-- role dùng CHECK thay vì ENUM vì:
--   * thêm/bớt vai trò chỉ cần DROP/ADD constraint trong transaction
--     (ENUM không xóa được giá trị, ALTER TYPE ... ADD VALUE khó rollback);
--   * Npgsql/Dapper map thẳng sang string -> Enum.Parse<UserRole>, không
--     cần đăng ký kiểu enum riêng;
--   * đồng nhất với các bảng cũ (products.status, orders.status đều dùng CHECK).
-- Giá trị khớp enum C# catstume.Core.Enums.UserRole (phân biệt hoa thường).
CREATE TABLE IF NOT EXISTS users (
    id             UUID         NOT NULL DEFAULT gen_random_uuid(),
    username       VARCHAR(50)  NOT NULL,
    full_name      VARCHAR(100) NOT NULL,
    email          VARCHAR(100),
    password_hash  VARCHAR(100) NOT NULL,
    role           VARCHAR(20)  NOT NULL,
    is_active      BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at     TIMESTAMP    NOT NULL DEFAULT (NOW() AT TIME ZONE 'Asia/Ho_Chi_Minh'),
    updated_at     TIMESTAMP    NOT NULL DEFAULT (NOW() AT TIME ZONE 'Asia/Ho_Chi_Minh'),
    last_login_at  TIMESTAMP,

    CONSTRAINT pk_users PRIMARY KEY (id),
    -- 3-50 ký tự: chữ, số, dấu chấm, gạch dưới, gạch ngang
    CONSTRAINT ck_users_username_format
        CHECK (username ~ '^[A-Za-z0-9._-]{3,50}$'),
    CONSTRAINT ck_users_full_name_not_blank
        CHECK (LENGTH(TRIM(full_name)) > 0),
    CONSTRAINT ck_users_email_format
        CHECK (email IS NULL OR email ~ '^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$'),
    -- Hash BCrypt chuẩn: $2a$/$2b$/$2y$ + cost 2 chữ số + 53 ký tự = 60 ký tự
    CONSTRAINT ck_users_password_hash_bcrypt
        CHECK (password_hash ~ '^\$2[aby]\$[0-9]{2}\$[./A-Za-z0-9]{53}$'),
    CONSTRAINT ck_users_role
        CHECK (role IN ('Admin', 'Manager', 'Sales', 'Warehouse'))
);

-- username duy nhất, không phân biệt hoa thường ("Admin" trùng "admin").
-- API khi đăng nhập nên tra: WHERE LOWER(username) = LOWER(@username)
CREATE UNIQUE INDEX IF NOT EXISTS ux_users_username_lower ON users (LOWER(username));
-- email duy nhất nếu có (NULL không tính trùng)
CREATE UNIQUE INDEX IF NOT EXISTS ux_users_email_lower    ON users (LOWER(email)) WHERE email IS NOT NULL;
-- lọc danh sách theo vai trò / trạng thái ở màn hình quản lý tài khoản
CREATE INDEX        IF NOT EXISTS ix_users_role_active    ON users (role, is_active);

-- 1b. Trigger tự cập nhật updated_at --------------------------
-- search_path = '' để tránh cảnh báo "function_search_path_mutable" của Supabase
CREATE OR REPLACE FUNCTION public.set_updated_at()
RETURNS TRIGGER
LANGUAGE plpgsql
SET search_path = ''
AS $$
BEGIN
    NEW.updated_at := (pg_catalog.now() AT TIME ZONE 'Asia/Ho_Chi_Minh');
    RETURN NEW;
END;
$$;

DROP TRIGGER IF EXISTS trg_users_set_updated_at ON users;
CREATE TRIGGER trg_users_set_updated_at
    BEFORE UPDATE ON users
    FOR EACH ROW
    EXECUTE FUNCTION public.set_updated_at();

-- 2. Tài khoản demo tối thiểu ----------------------------------
-- Mật khẩu demo, trùng với seed.sql (U15). Chạy seed.sql sau migration này
-- để có thêm staff2 và gán người lập cho toàn bộ đơn demo.
--   admin     / Admin@123      (Admin)
--   manager   / Manager@123    (Manager)
--   staff     / Staff@123      (Sales)
--   warehouse / Warehouse@123  (Warehouse)
-- gen_salt('bf', 11) của pgcrypto sinh hash tiền tố $2a$11$ ->
-- BCrypt.Net-Next BCrypt.Verify() kiểm tra được trực tiếp.
-- ON CONFLICT: tài khoản đã tồn tại thì bỏ qua (không ghi đè mật khẩu đã đổi).
INSERT INTO users (username, full_name, email, password_hash, role)
VALUES
    ('admin',     'Quản trị viên',      'admin@catstume.local',     crypt('Admin@123',     gen_salt('bf', 11)), 'Admin'),
    ('manager',   'Quản lý cửa hàng',   'manager@catstume.local',   crypt('Manager@123',   gen_salt('bf', 11)), 'Manager'),
    ('staff',     'Nhân viên bán hàng', 'staff@catstume.local',     crypt('Staff@123',     gen_salt('bf', 11)), 'Sales'),
    ('warehouse', 'Nhân viên kho',      'warehouse@catstume.local', crypt('Warehouse@123', gen_salt('bf', 11)), 'Warehouse')
ON CONFLICT ((LOWER(username))) DO NOTHING;

-- 3. orders.created_by ----------------------------------------
-- Nullable để không làm hỏng đơn cũ / dữ liệu seed chưa có người tạo.
ALTER TABLE orders ADD COLUMN IF NOT EXISTS created_by UUID;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'fk_orders_created_by'
          AND conrelid = 'public.orders'::regclass
    ) THEN
        -- RESTRICT: không xóa được user đã tạo đơn -> dùng is_active = false để khóa
        ALTER TABLE orders
            ADD CONSTRAINT fk_orders_created_by
            FOREIGN KEY (created_by) REFERENCES users(id) ON DELETE RESTRICT;
    END IF;
END
$$;

-- Sales chỉ xem đơn mình tạo: WHERE created_by = @userId ORDER BY order_date DESC
CREATE INDEX IF NOT EXISTS ix_orders_created_by ON orders (created_by, order_date DESC);

-- Gán các đơn cũ (chưa có người tạo) cho tài khoản admin
UPDATE orders
SET    created_by = (SELECT id FROM users WHERE LOWER(username) = 'admin')
WHERE  created_by IS NULL;

-- 4. Bảng ai_audit_logs ---------------------------------------
-- Ghi mọi lệnh (tool) mà Trợ lý AI định gọi thay người dùng.
-- user_role: chụp vai trò TẠI THỜI ĐIỂM gọi (role của user có thể đổi sau).
CREATE TABLE IF NOT EXISTS ai_audit_logs (
    id           BIGINT       GENERATED BY DEFAULT AS IDENTITY,
    user_id      UUID         NOT NULL,
    user_role    VARCHAR(20)  NOT NULL,
    tool_name    VARCHAR(100) NOT NULL,
    parameters   JSONB        NOT NULL DEFAULT '{}'::jsonb,
    status       VARCHAR(10)  NOT NULL,
    deny_reason  VARCHAR(500),
    created_at   TIMESTAMP    NOT NULL DEFAULT (NOW() AT TIME ZONE 'Asia/Ho_Chi_Minh'),

    CONSTRAINT pk_ai_audit_logs PRIMARY KEY (id),
    -- RESTRICT: giữ nguyên nhật ký, không cho xóa user có log
    CONSTRAINT fk_ai_audit_logs_user
        FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE RESTRICT,
    CONSTRAINT ck_ai_audit_logs_user_role
        CHECK (user_role IN ('Admin', 'Manager', 'Sales', 'Warehouse')),
    CONSTRAINT ck_ai_audit_logs_tool_name_not_blank
        CHECK (LENGTH(TRIM(tool_name)) > 0),
    CONSTRAINT ck_ai_audit_logs_parameters_object
        CHECK (jsonb_typeof(parameters) = 'object'),
    CONSTRAINT ck_ai_audit_logs_status
        CHECK (status IN ('allowed', 'denied')),
    -- denied thì bắt buộc có lý do; allowed thì không có lý do
    CONSTRAINT ck_ai_audit_logs_deny_reason
        CHECK ((status = 'denied'  AND deny_reason IS NOT NULL AND LENGTH(TRIM(deny_reason)) > 0)
            OR (status = 'allowed' AND deny_reason IS NULL))
);

-- Xem log của 1 user / 1 tool, mới nhất trước; và xem toàn bộ log mới nhất
CREATE INDEX IF NOT EXISTS ix_ai_audit_logs_user_created ON ai_audit_logs (user_id, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_ai_audit_logs_tool_created ON ai_audit_logs (tool_name, created_at DESC);
CREATE INDEX IF NOT EXISTS ix_ai_audit_logs_created      ON ai_audit_logs (created_at DESC);

-- 5. RLS + chặn truy cập qua PostgREST ------------------------
-- Bật RLS và KHÔNG tạo policy nào -> anon/authenticated không thấy dòng nào.
-- Chủ bảng (postgres - role mà API dùng) KHÔNG bị RLS chặn vì không FORCE RLS.
ALTER TABLE users            ENABLE ROW LEVEL SECURITY;
ALTER TABLE ai_audit_logs    ENABLE ROW LEVEL SECURITY;
ALTER TABLE categories       ENABLE ROW LEVEL SECURITY;
ALTER TABLE products         ENABLE ROW LEVEL SECURITY;
ALTER TABLE product_variants ENABLE ROW LEVEL SECURITY;
ALTER TABLE customers        ENABLE ROW LEVEL SECURITY;
ALTER TABLE orders           ENABLE ROW LEVEL SECURITY;
ALTER TABLE order_items      ENABLE ROW LEVEL SECURITY;
ALTER TABLE stock_movements  ENABLE ROW LEVEL SECURITY;

-- Thu hồi quyền của anon/authenticated (lớp chặn thứ 2, ngoài RLS).
-- Bọc DO để file vẫn chạy được trên Postgres thường (không có 2 role này).
DO $$
DECLARE
    r TEXT;
BEGIN
    FOREACH r IN ARRAY ARRAY['anon', 'authenticated'] LOOP
        IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = r) THEN
            EXECUTE format(
                'REVOKE ALL ON TABLE public.users, public.ai_audit_logs, public.categories, '
                'public.products, public.product_variants, public.customers, public.orders, '
                'public.order_items, public.stock_movements FROM %I', r);
            EXECUTE format('REVOKE ALL ON ALL SEQUENCES IN SCHEMA public FROM %I', r);
            EXECUTE format('REVOKE EXECUTE ON FUNCTION public.set_updated_at() FROM %I', r);
            -- Bảng/sequence do postgres tạo SAU NÀY trong public cũng không tự cấp quyền
            EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE ALL ON TABLES FROM %I', r);
            EXECUTE format('ALTER DEFAULT PRIVILEGES IN SCHEMA public REVOKE ALL ON SEQUENCES FROM %I', r);
        END IF;
    END LOOP;
END
$$;

COMMIT;


-- ============================================================
-- ROLLBACK (hoàn tác 002) - bỏ comment rồi chạy riêng khi cần.
-- CẢNH BÁO: mất toàn bộ tài khoản, nhật ký AI và thông tin người tạo đơn.
-- Không gỡ pgcrypto (Supabase dùng chung). Không cấp lại quyền cho
-- anon/authenticated (giữ chặn PostgREST là trạng thái an toàn).
-- ============================================================
-- BEGIN;
-- DROP TABLE IF EXISTS ai_audit_logs;
-- DROP INDEX IF EXISTS ix_orders_created_by;
-- ALTER TABLE orders DROP CONSTRAINT IF EXISTS fk_orders_created_by;
-- ALTER TABLE orders DROP COLUMN     IF EXISTS created_by;
-- DROP TRIGGER  IF EXISTS trg_users_set_updated_at ON users;
-- DROP TABLE    IF EXISTS users;
-- DROP FUNCTION IF EXISTS public.set_updated_at();
-- COMMIT;
