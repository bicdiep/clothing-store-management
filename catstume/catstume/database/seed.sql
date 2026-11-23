-- seed.sql – Catstume: dữ liệu demo cuối kỳ (U15), giữ nguyên schema.
-- MỖI LẦN CHẠY SẼ XÓA TOÀN BỘ DỮ LIỆU trong 7 bảng nghiệp vụ rồi nạp lại,
-- đồng thời ĐẶT LẠI 5 tài khoản demo về mật khẩu mặc định (tài khoản khác giữ nguyên).
-- Chỉ chạy trên database demo sau khi cả nhóm đồng ý; KHÔNG chạy schema.sql ở đây.
-- Yêu cầu: đã có bảng users (schema.sql bản cuối kỳ, hoặc DB giữa kỳ đã chạy migrations/002_final.sql).
-- Chạy trong Supabase: SQL Editor -> New query -> dán toàn bộ -> Run.
--
-- Tài khoản demo (mật khẩu băm BCrypt cost 11 = $2a$11$, khớp BCrypt.Verify của API - T14):
--   admin     / Admin@123      Admin
--   manager   / Manager@123    Manager
--   staff     / Staff@123      Sales
--   staff2    / Staff2@123     Sales      (nhân viên bán hàng thứ 2 để demo "Sales chỉ thấy đơn mình")
--   warehouse / Warehouse@123  Warehouse  (không lập đơn)

BEGIN;
-- crypt()/gen_salt() của pgcrypto: Supabase đặt ở schema "extensions"
SET LOCAL search_path = public, extensions;

DO $$ BEGIN
 IF to_regclass('public.users') IS NULL OR NOT EXISTS (
   SELECT 1 FROM information_schema.columns
   WHERE table_schema='public' AND table_name='orders' AND column_name='created_by'
 ) THEN
   RAISE EXCEPTION 'Thiếu bảng users hoặc cột orders.created_by: chạy schema.sql (DB mới) hoặc migrations/002_final.sql (DB giữa kỳ) trước';
 END IF;
END $$;

TRUNCATE TABLE stock_movements, order_items, orders, product_variants, products, customers, categories RESTART IDENTITY;

-- 0) Tài khoản demo: tạo mới hoặc đặt lại mật khẩu/vai trò/trạng thái về mặc định.
-- Không TRUNCATE users vì ai_audit_logs tham chiếu users (RESTRICT) và để giữ tài khoản nhóm tự tạo.
INSERT INTO users (username, full_name, email, password_hash, role, is_active)
VALUES
  ('admin',     'Quản trị viên',        'admin@catstume.local',     crypt('Admin@123',     gen_salt('bf', 11)), 'Admin',     true),
  ('manager',   'Quản lý cửa hàng',     'manager@catstume.local',   crypt('Manager@123',   gen_salt('bf', 11)), 'Manager',   true),
  ('staff',     'Nhân viên bán hàng',   'staff@catstume.local',     crypt('Staff@123',     gen_salt('bf', 11)), 'Sales',     true),
  ('staff2',    'Nhân viên bán hàng 2', 'staff2@catstume.local',    crypt('Staff2@123',    gen_salt('bf', 11)), 'Sales',     true),
  ('warehouse', 'Nhân viên kho',        'warehouse@catstume.local', crypt('Warehouse@123', gen_salt('bf', 11)), 'Warehouse', true)
ON CONFLICT ((LOWER(username))) DO UPDATE
SET full_name     = EXCLUDED.full_name,
    email         = EXCLUDED.email,
    password_hash = EXCLUDED.password_hash,
    role          = EXCLUDED.role,
    is_active     = true;

-- Dọn tài khoản test còn sót lại từ U13 (orders đã bị TRUNCATE; giữ lại nếu đã có nhật ký AI)
DELETE FROM users u
WHERE u.username LIKE 'u13\_test\_%'
  AND NOT EXISTS (SELECT 1 FROM ai_audit_logs a WHERE a.user_id = u.id);

-- 1) Danh mục (name là unique)
INSERT INTO categories (name, is_active)
VALUES
  ('Áo thun', true),
  ('Áo sơ mi', true),
  ('Áo khoác', true),
  ('Áo len', true),
  ('Quần jeans', true),
  ('Quần short', true),
  ('Quần tây', true),
  ('Váy', true),
  ('Đầm', true),
  ('Phụ kiện', true)
ON CONFLICT (name) DO NOTHING;

-- 2) Sản phẩm: tự tra category_id theo tên danh mục
INSERT INTO products (category_id, name, brand, description, price, image_url, status, created_at)
SELECT c.category_id, v.name, v.brand, v.description, v.price, v.image_url, v.status, NOW()
FROM (VALUES
  ('Áo thun', 'Áo thun Basic Cotton', 'Catstume', 'Cotton 100%, form regular', 159000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/atb.png', 'Active'),
  ('Áo thun', 'Áo thun Oversize Graphic', 'Catstume', 'Cotton dày, in hình, form oversize', 219000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/ato.png', 'Active'),
  ('Áo thun', 'Áo polo Pique', 'Catstume', 'Vải cá sấu thoáng khí, form regular', 249000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/app.png', 'Active'),
  ('Áo sơ mi', 'Áo sơ mi Oxford dài tay', 'Catstume', 'Vải Oxford, form slim', 349000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/smo.png', 'Active'),
  ('Áo sơ mi', 'Áo sơ mi Linen ngắn tay', 'Catstume', 'Linen mềm mát, form relaxed', 299000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/sml.png', 'Active'),
  ('Áo sơ mi', 'Áo sơ mi kẻ sọc', 'Catstume', 'Cotton pha, kẻ sọc nhỏ', 329000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/smk.png', 'Active'),
  ('Áo khoác', 'Áo khoác Bomber', 'Catstume', 'Dù hai lớp, lót lưới', 599000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/kbb.png', 'Active'),
  ('Áo khoác', 'Áo khoác gió chống nước', 'Catstume', 'Vải dù chống nước nhẹ, có mũ', 499000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/kgw.png', 'Active'),
  ('Áo khoác', 'Áo khoác Denim', 'Catstume', 'Denim cotton, form boxy', 549000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/kdn.png', 'Active'),
  ('Áo len', 'Áo len cổ tròn', 'Catstume', 'Len acrylic mềm, ấm', 399000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/lct.png', 'Active'),
  ('Áo len', 'Áo cardigan len', 'Catstume', 'Len dệt kim, cài cúc', 459000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/lcd.png', 'Active'),
  ('Quần jeans', 'Quần jeans Slim Fit', 'Catstume', 'Denim co giãn nhẹ, form slim', 449000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/jsf.png', 'Active'),
  ('Quần jeans', 'Quần jeans ống rộng', 'Catstume', 'Denim dày, ống rộng', 479000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/jor.png', 'Active'),
  ('Quần jeans', 'Quần jeans rách gối', 'Catstume', 'Denim wash, rách gối', 499000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/jrg.png', 'Inactive'),
  ('Quần short', 'Quần short Kaki', 'Catstume', 'Kaki co giãn, dài trên gối', 249000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/skk.png', 'Active'),
  ('Quần short', 'Quần short thể thao', 'Catstume', 'Vải gió, lưng thun, có túi khóa', 199000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/spt.png', 'Active'),
  ('Quần short', 'Quần short Jean', 'Catstume', 'Denim mềm, lai tua rua', 299000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/sjn.png', 'Active'),
  ('Quần tây', 'Quần tây Slim Cropped', 'Catstume', 'Vải tuyết mưa, form slim, dài 9 tấc', 429000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/qts.png', 'Active'),
  ('Quần tây', 'Quần tây ống suông', 'Catstume', 'Vải tuyết mưa, ống suông, lưng cao', 449000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/qto.png', 'Active'),
  ('Váy', 'Chân váy chữ A', 'Catstume', 'Kaki mềm, dáng chữ A, có lót', 279000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/vca.png', 'Active'),
  ('Váy', 'Chân váy xếp ly', 'Catstume', 'Voan lót, xếp ly, dài qua gối', 319000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/vxl.png', 'Active'),
  ('Đầm', 'Đầm suông cotton', 'Catstume', 'Cotton thoáng, dáng suông', 399000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/dsc.png', 'Active'),
  ('Đầm', 'Đầm midi hoa nhí', 'Catstume', 'Voan hoa nhí, cổ vuông, dài midi', 459000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/dmh.png', 'Active'),
  ('Phụ kiện', 'Mũ lưỡi trai Catstume', 'Catstume', 'Kaki, thêu logo, khóa chỉnh size', 129000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/pml.png', 'Active'),
  ('Phụ kiện', 'Túi tote canvas', 'Catstume', 'Canvas dày, in logo, có khóa kéo', 149000, 'https://lgytpdnuxfbvpasownus.supabase.co/storage/v1/object/public/item-pic/ptc.png', 'Active')
) AS v(category_name, name, brand, description, price, image_url, status)
JOIN categories c ON c.name = v.category_name
WHERE NOT EXISTS (SELECT 1 FROM products p WHERE p.name = v.name);

-- 3) Biến thể: tự tra product_id theo tên sản phẩm (sku là unique)
INSERT INTO product_variants (product_id, sku, size, color, stock_qty)
SELECT p.product_id, v.sku, v.size, v.color, v.stock_qty
FROM (VALUES
  ('Áo thun Basic Cotton', 'ATB-DEN-S', 'S', 'Đen', 22),
  ('Áo thun Basic Cotton', 'ATB-DEN-M', 'M', 'Đen', 12),
  ('Áo thun Basic Cotton', 'ATB-DEN-L', 'L', 'Đen', 26),
  ('Áo thun Basic Cotton', 'ATB-TRANG-S', 'S', 'Trắng', 18),
  ('Áo thun Basic Cotton', 'ATB-TRANG-M', 'M', 'Trắng', 5),
  ('Áo thun Basic Cotton', 'ATB-TRANG-L', 'L', 'Trắng', 6),
  ('Áo thun Basic Cotton', 'ATB-XAM-S', 'S', 'Xám', 5),
  ('Áo thun Basic Cotton', 'ATB-XAM-M', 'M', 'Xám', 6),
  ('Áo thun Basic Cotton', 'ATB-XAM-L', 'L', 'Xám', 5),
  ('Áo thun Oversize Graphic', 'ATO-DEN-S', 'S', 'Đen', 21),
  ('Áo thun Oversize Graphic', 'ATO-DEN-M', 'M', 'Đen', 21),
  ('Áo thun Oversize Graphic', 'ATO-DEN-L', 'L', 'Đen', 2),
  ('Áo thun Oversize Graphic', 'ATO-DEN-XL', 'XL', 'Đen', 22),
  ('Áo thun Oversize Graphic', 'ATO-BE-S', 'S', 'Be', 24),
  ('Áo thun Oversize Graphic', 'ATO-BE-M', 'M', 'Be', 4),
  ('Áo thun Oversize Graphic', 'ATO-BE-L', 'L', 'Be', 25),
  ('Áo thun Oversize Graphic', 'ATO-BE-XL', 'XL', 'Be', 22),
  ('Áo polo Pique', 'APP-TRANG-S', 'S', 'Trắng', 9),
  ('Áo polo Pique', 'APP-TRANG-M', 'M', 'Trắng', 23),
  ('Áo polo Pique', 'APP-TRANG-L', 'L', 'Trắng', 29),
  ('Áo polo Pique', 'APP-TRANG-XL', 'XL', 'Trắng', 24),
  ('Áo polo Pique', 'APP-NAVY-S', 'S', 'Xanh navy', 0),
  ('Áo polo Pique', 'APP-NAVY-M', 'M', 'Xanh navy', 14),
  ('Áo polo Pique', 'APP-NAVY-L', 'L', 'Xanh navy', 14),
  ('Áo polo Pique', 'APP-NAVY-XL', 'XL', 'Xanh navy', 27),
  ('Áo sơ mi Oxford dài tay', 'SMO-TRANG-S', 'S', 'Trắng', 23),
  ('Áo sơ mi Oxford dài tay', 'SMO-TRANG-M', 'M', 'Trắng', 20),
  ('Áo sơ mi Oxford dài tay', 'SMO-TRANG-L', 'L', 'Trắng', 3),
  ('Áo sơ mi Oxford dài tay', 'SMO-TRANG-XL', 'XL', 'Trắng', 0),
  ('Áo sơ mi Oxford dài tay', 'SMO-XDUONG-S', 'S', 'Xanh dương', 16),
  ('Áo sơ mi Oxford dài tay', 'SMO-XDUONG-M', 'M', 'Xanh dương', 5),
  ('Áo sơ mi Oxford dài tay', 'SMO-XDUONG-L', 'L', 'Xanh dương', 30),
  ('Áo sơ mi Oxford dài tay', 'SMO-XDUONG-XL', 'XL', 'Xanh dương', 15),
  ('Áo sơ mi Linen ngắn tay', 'SML-BE-S', 'S', 'Be', 23),
  ('Áo sơ mi Linen ngắn tay', 'SML-BE-M', 'M', 'Be', 27),
  ('Áo sơ mi Linen ngắn tay', 'SML-BE-L', 'L', 'Be', 14),
  ('Áo sơ mi Linen ngắn tay', 'SML-TRANG-S', 'S', 'Trắng', 21),
  ('Áo sơ mi Linen ngắn tay', 'SML-TRANG-M', 'M', 'Trắng', 9),
  ('Áo sơ mi Linen ngắn tay', 'SML-TRANG-L', 'L', 'Trắng', 15),
  ('Áo sơ mi kẻ sọc', 'SMK-XDUONG-S', 'S', 'Xanh dương', 30),
  ('Áo sơ mi kẻ sọc', 'SMK-XDUONG-M', 'M', 'Xanh dương', 2),
  ('Áo sơ mi kẻ sọc', 'SMK-XDUONG-L', 'L', 'Xanh dương', 21),
  ('Áo sơ mi kẻ sọc', 'SMK-XAM-S', 'S', 'Xám', 24),
  ('Áo sơ mi kẻ sọc', 'SMK-XAM-M', 'M', 'Xám', 8),
  ('Áo sơ mi kẻ sọc', 'SMK-XAM-L', 'L', 'Xám', 26),
  ('Áo khoác Bomber', 'KBB-DEN-S', 'S', 'Đen', 19),
  ('Áo khoác Bomber', 'KBB-DEN-M', 'M', 'Đen', 5),
  ('Áo khoác Bomber', 'KBB-DEN-L', 'L', 'Đen', 21),
  ('Áo khoác Bomber', 'KBB-DEN-XL', 'XL', 'Đen', 10),
  ('Áo khoác Bomber', 'KBB-NAVY-S', 'S', 'Xanh navy', 30),
  ('Áo khoác Bomber', 'KBB-NAVY-M', 'M', 'Xanh navy', 9),
  ('Áo khoác Bomber', 'KBB-NAVY-L', 'L', 'Xanh navy', 2),
  ('Áo khoác Bomber', 'KBB-NAVY-XL', 'XL', 'Xanh navy', 17),
  ('Áo khoác gió chống nước', 'KGW-DEN-S', 'S', 'Đen', 20),
  ('Áo khoác gió chống nước', 'KGW-DEN-M', 'M', 'Đen', 11),
  ('Áo khoác gió chống nước', 'KGW-DEN-L', 'L', 'Đen', 21),
  ('Áo khoác gió chống nước', 'KGW-DEN-XL', 'XL', 'Đen', 28),
  ('Áo khoác gió chống nước', 'KGW-XAM-S', 'S', 'Xám', 1),
  ('Áo khoác gió chống nước', 'KGW-XAM-M', 'M', 'Xám', 29),
  ('Áo khoác gió chống nước', 'KGW-XAM-L', 'L', 'Xám', 6),
  ('Áo khoác gió chống nước', 'KGW-XAM-XL', 'XL', 'Xám', 10),
  ('Áo khoác Denim', 'KDN-XDUONG-S', 'S', 'Xanh dương', 10),
  ('Áo khoác Denim', 'KDN-XDUONG-M', 'M', 'Xanh dương', 28),
  ('Áo khoác Denim', 'KDN-XDUONG-L', 'L', 'Xanh dương', 23),
  ('Áo khoác Denim', 'KDN-DEN-S', 'S', 'Đen', 2),
  ('Áo khoác Denim', 'KDN-DEN-M', 'M', 'Đen', 9),
  ('Áo khoác Denim', 'KDN-DEN-L', 'L', 'Đen', 3),
  ('Áo len cổ tròn', 'LCT-BE-S', 'S', 'Be', 7),
  ('Áo len cổ tròn', 'LCT-BE-M', 'M', 'Be', 21),
  ('Áo len cổ tròn', 'LCT-BE-L', 'L', 'Be', 19),
  ('Áo len cổ tròn', 'LCT-NAU-S', 'S', 'Nâu', 25),
  ('Áo len cổ tròn', 'LCT-NAU-M', 'M', 'Nâu', 4),
  ('Áo len cổ tròn', 'LCT-NAU-L', 'L', 'Nâu', 26),
  ('Áo len cổ tròn', 'LCT-XAM-S', 'S', 'Xám', 27),
  ('Áo len cổ tròn', 'LCT-XAM-M', 'M', 'Xám', 15),
  ('Áo len cổ tròn', 'LCT-XAM-L', 'L', 'Xám', 27),
  ('Áo cardigan len', 'LCD-BE-S', 'S', 'Be', 9),
  ('Áo cardigan len', 'LCD-BE-M', 'M', 'Be', 8),
  ('Áo cardigan len', 'LCD-BE-L', 'L', 'Be', 17),
  ('Áo cardigan len', 'LCD-XAM-S', 'S', 'Xám', 23),
  ('Áo cardigan len', 'LCD-XAM-M', 'M', 'Xám', 8),
  ('Áo cardigan len', 'LCD-XAM-L', 'L', 'Xám', 29),
  ('Quần jeans Slim Fit', 'JSF-XDUONG-29', '29', 'Xanh dương', 6),
  ('Quần jeans Slim Fit', 'JSF-XDUONG-30', '30', 'Xanh dương', 2),
  ('Quần jeans Slim Fit', 'JSF-XDUONG-31', '31', 'Xanh dương', 18),
  ('Quần jeans Slim Fit', 'JSF-XDUONG-32', '32', 'Xanh dương', 15),
  ('Quần jeans Slim Fit', 'JSF-DEN-29', '29', 'Đen', 25),
  ('Quần jeans Slim Fit', 'JSF-DEN-30', '30', 'Đen', 4),
  ('Quần jeans Slim Fit', 'JSF-DEN-31', '31', 'Đen', 20),
  ('Quần jeans Slim Fit', 'JSF-DEN-32', '32', 'Đen', 4),
  ('Quần jeans ống rộng', 'JOR-XDUONG-29', '29', 'Xanh dương', 10),
  ('Quần jeans ống rộng', 'JOR-XDUONG-30', '30', 'Xanh dương', 15),
  ('Quần jeans ống rộng', 'JOR-XDUONG-31', '31', 'Xanh dương', 6),
  ('Quần jeans ống rộng', 'JOR-XDUONG-32', '32', 'Xanh dương', 21),
  ('Quần jeans ống rộng', 'JOR-XAM-29', '29', 'Xám', 19),
  ('Quần jeans ống rộng', 'JOR-XAM-30', '30', 'Xám', 25),
  ('Quần jeans ống rộng', 'JOR-XAM-31', '31', 'Xám', 4),
  ('Quần jeans ống rộng', 'JOR-XAM-32', '32', 'Xám', 15),
  ('Quần jeans rách gối', 'JRG-XDUONG-29', '29', 'Xanh dương', 16),
  ('Quần jeans rách gối', 'JRG-XDUONG-30', '30', 'Xanh dương', 8),
  ('Quần jeans rách gối', 'JRG-XDUONG-31', '31', 'Xanh dương', 16),
  ('Quần jeans rách gối', 'JRG-XDUONG-32', '32', 'Xanh dương', 24),
  ('Quần jeans rách gối', 'JRG-DEN-29', '29', 'Đen', 7),
  ('Quần jeans rách gối', 'JRG-DEN-30', '30', 'Đen', 17),
  ('Quần jeans rách gối', 'JRG-DEN-31', '31', 'Đen', 25),
  ('Quần jeans rách gối', 'JRG-DEN-32', '32', 'Đen', 7),
  ('Quần short Kaki', 'SKK-BE-29', '29', 'Be', 2),
  ('Quần short Kaki', 'SKK-BE-30', '30', 'Be', 20),
  ('Quần short Kaki', 'SKK-BE-31', '31', 'Be', 4),
  ('Quần short Kaki', 'SKK-BE-32', '32', 'Be', 8),
  ('Quần short Kaki', 'SKK-NAVY-29', '29', 'Xanh navy', 10),
  ('Quần short Kaki', 'SKK-NAVY-30', '30', 'Xanh navy', 20),
  ('Quần short Kaki', 'SKK-NAVY-31', '31', 'Xanh navy', 17),
  ('Quần short Kaki', 'SKK-NAVY-32', '32', 'Xanh navy', 20),
  ('Quần short thể thao', 'SPT-DEN-S', 'S', 'Đen', 7),
  ('Quần short thể thao', 'SPT-DEN-M', 'M', 'Đen', 12),
  ('Quần short thể thao', 'SPT-DEN-L', 'L', 'Đen', 6),
  ('Quần short thể thao', 'SPT-DEN-XL', 'XL', 'Đen', 25),
  ('Quần short thể thao', 'SPT-XAM-S', 'S', 'Xám', 9),
  ('Quần short thể thao', 'SPT-XAM-M', 'M', 'Xám', 12),
  ('Quần short thể thao', 'SPT-XAM-L', 'L', 'Xám', 2),
  ('Quần short thể thao', 'SPT-XAM-XL', 'XL', 'Xám', 15),
  ('Quần short Jean', 'SJN-XDUONG-29', '29', 'Xanh dương', 11),
  ('Quần short Jean', 'SJN-XDUONG-30', '30', 'Xanh dương', 26),
  ('Quần short Jean', 'SJN-XDUONG-31', '31', 'Xanh dương', 10),
  ('Quần short Jean', 'SJN-XDUONG-32', '32', 'Xanh dương', 8),
  ('Quần short Jean', 'SJN-TRANG-29', '29', 'Trắng', 24),
  ('Quần short Jean', 'SJN-TRANG-30', '30', 'Trắng', 5),
  ('Quần short Jean', 'SJN-TRANG-31', '31', 'Trắng', 23),
  ('Quần short Jean', 'SJN-TRANG-32', '32', 'Trắng', 18),
  ('Quần tây Slim Cropped', 'QTS-DEN-29', '29', 'Đen', 26),
  ('Quần tây Slim Cropped', 'QTS-DEN-30', '30', 'Đen', 13),
  ('Quần tây Slim Cropped', 'QTS-DEN-31', '31', 'Đen', 10),
  ('Quần tây Slim Cropped', 'QTS-DEN-32', '32', 'Đen', 27),
  ('Quần tây Slim Cropped', 'QTS-XAM-29', '29', 'Xám', 28),
  ('Quần tây Slim Cropped', 'QTS-XAM-30', '30', 'Xám', 7),
  ('Quần tây Slim Cropped', 'QTS-XAM-31', '31', 'Xám', 28),
  ('Quần tây Slim Cropped', 'QTS-XAM-32', '32', 'Xám', 11),
  ('Quần tây ống suông', 'QTO-DEN-29', '29', 'Đen', 1),
  ('Quần tây ống suông', 'QTO-DEN-30', '30', 'Đen', 1),
  ('Quần tây ống suông', 'QTO-DEN-31', '31', 'Đen', 27),
  ('Quần tây ống suông', 'QTO-DEN-32', '32', 'Đen', 14),
  ('Quần tây ống suông', 'QTO-BE-29', '29', 'Be', 22),
  ('Quần tây ống suông', 'QTO-BE-30', '30', 'Be', 10),
  ('Quần tây ống suông', 'QTO-BE-31', '31', 'Be', 14),
  ('Quần tây ống suông', 'QTO-BE-32', '32', 'Be', 14),
  ('Chân váy chữ A', 'VCA-DEN-S', 'S', 'Đen', 25),
  ('Chân váy chữ A', 'VCA-DEN-M', 'M', 'Đen', 24),
  ('Chân váy chữ A', 'VCA-DEN-L', 'L', 'Đen', 2),
  ('Chân váy chữ A', 'VCA-BE-S', 'S', 'Be', 1),
  ('Chân váy chữ A', 'VCA-BE-M', 'M', 'Be', 2),
  ('Chân váy chữ A', 'VCA-BE-L', 'L', 'Be', 10),
  ('Chân váy xếp ly', 'VXL-DEN-S', 'S', 'Đen', 22),
  ('Chân váy xếp ly', 'VXL-DEN-M', 'M', 'Đen', 13),
  ('Chân váy xếp ly', 'VXL-DEN-L', 'L', 'Đen', 25),
  ('Chân váy xếp ly', 'VXL-HONG-S', 'S', 'Hồng', 12),
  ('Chân váy xếp ly', 'VXL-HONG-M', 'M', 'Hồng', 17),
  ('Chân váy xếp ly', 'VXL-HONG-L', 'L', 'Hồng', 15),
  ('Đầm suông cotton', 'DSC-TRANG-S', 'S', 'Trắng', 18),
  ('Đầm suông cotton', 'DSC-TRANG-M', 'M', 'Trắng', 16),
  ('Đầm suông cotton', 'DSC-TRANG-L', 'L', 'Trắng', 13),
  ('Đầm suông cotton', 'DSC-HONG-S', 'S', 'Hồng', 27),
  ('Đầm suông cotton', 'DSC-HONG-M', 'M', 'Hồng', 12),
  ('Đầm suông cotton', 'DSC-HONG-L', 'L', 'Hồng', 26),
  ('Đầm midi hoa nhí', 'DMH-TRANG-S', 'S', 'Trắng', 7),
  ('Đầm midi hoa nhí', 'DMH-TRANG-M', 'M', 'Trắng', 9),
  ('Đầm midi hoa nhí', 'DMH-TRANG-L', 'L', 'Trắng', 9),
  ('Đầm midi hoa nhí', 'DMH-XDUONG-S', 'S', 'Xanh dương', 11),
  ('Đầm midi hoa nhí', 'DMH-XDUONG-M', 'M', 'Xanh dương', 9),
  ('Đầm midi hoa nhí', 'DMH-XDUONG-L', 'L', 'Xanh dương', 4),
  ('Mũ lưỡi trai Catstume', 'PML-DEN-FREESIZE', 'Free size', 'Đen', 10),
  ('Mũ lưỡi trai Catstume', 'PML-BE-FREESIZE', 'Free size', 'Be', 23),
  ('Mũ lưỡi trai Catstume', 'PML-NAVY-FREESIZE', 'Free size', 'Xanh navy', 29),
  ('Túi tote canvas', 'PTC-BE-FREESIZE', 'Free size', 'Be', 2),
  ('Túi tote canvas', 'PTC-DEN-FREESIZE', 'Free size', 'Đen', 25)
) AS v(product_name, sku, size, color, stock_qty)
JOIN products p ON p.name = v.product_name
ON CONFLICT DO NOTHING;  -- bỏ qua dòng vi phạm bất kỳ unique nào (sku, hoặc product_id+size+color)

-- 3b) Kiểm tra: mọi SKU khai báo ở trên phải vào được DB. Nếu thiếu thì báo lỗi và rollback toàn bộ.
DO $$ BEGIN IF EXISTS (
SELECT 1
FROM (VALUES
  ('ATB-DEN-S'),
  ('ATB-DEN-M'),
  ('ATB-DEN-L'),
  ('ATB-TRANG-S'),
  ('ATB-TRANG-M'),
  ('ATB-TRANG-L'),
  ('ATB-XAM-S'),
  ('ATB-XAM-M'),
  ('ATB-XAM-L'),
  ('ATO-DEN-S'),
  ('ATO-DEN-M'),
  ('ATO-DEN-L'),
  ('ATO-DEN-XL'),
  ('ATO-BE-S'),
  ('ATO-BE-M'),
  ('ATO-BE-L'),
  ('ATO-BE-XL'),
  ('APP-TRANG-S'),
  ('APP-TRANG-M'),
  ('APP-TRANG-L'),
  ('APP-TRANG-XL'),
  ('APP-NAVY-S'),
  ('APP-NAVY-M'),
  ('APP-NAVY-L'),
  ('APP-NAVY-XL'),
  ('SMO-TRANG-S'),
  ('SMO-TRANG-M'),
  ('SMO-TRANG-L'),
  ('SMO-TRANG-XL'),
  ('SMO-XDUONG-S'),
  ('SMO-XDUONG-M'),
  ('SMO-XDUONG-L'),
  ('SMO-XDUONG-XL'),
  ('SML-BE-S'),
  ('SML-BE-M'),
  ('SML-BE-L'),
  ('SML-TRANG-S'),
  ('SML-TRANG-M'),
  ('SML-TRANG-L'),
  ('SMK-XDUONG-S'),
  ('SMK-XDUONG-M'),
  ('SMK-XDUONG-L'),
  ('SMK-XAM-S'),
  ('SMK-XAM-M'),
  ('SMK-XAM-L'),
  ('KBB-DEN-S'),
  ('KBB-DEN-M'),
  ('KBB-DEN-L'),
  ('KBB-DEN-XL'),
  ('KBB-NAVY-S'),
  ('KBB-NAVY-M'),
  ('KBB-NAVY-L'),
  ('KBB-NAVY-XL'),
  ('KGW-DEN-S'),
  ('KGW-DEN-M'),
  ('KGW-DEN-L'),
  ('KGW-DEN-XL'),
  ('KGW-XAM-S'),
  ('KGW-XAM-M'),
  ('KGW-XAM-L'),
  ('KGW-XAM-XL'),
  ('KDN-XDUONG-S'),
  ('KDN-XDUONG-M'),
  ('KDN-XDUONG-L'),
  ('KDN-DEN-S'),
  ('KDN-DEN-M'),
  ('KDN-DEN-L'),
  ('LCT-BE-S'),
  ('LCT-BE-M'),
  ('LCT-BE-L'),
  ('LCT-NAU-S'),
  ('LCT-NAU-M'),
  ('LCT-NAU-L'),
  ('LCT-XAM-S'),
  ('LCT-XAM-M'),
  ('LCT-XAM-L'),
  ('LCD-BE-S'),
  ('LCD-BE-M'),
  ('LCD-BE-L'),
  ('LCD-XAM-S'),
  ('LCD-XAM-M'),
  ('LCD-XAM-L'),
  ('JSF-XDUONG-29'),
  ('JSF-XDUONG-30'),
  ('JSF-XDUONG-31'),
  ('JSF-XDUONG-32'),
  ('JSF-DEN-29'),
  ('JSF-DEN-30'),
  ('JSF-DEN-31'),
  ('JSF-DEN-32'),
  ('JOR-XDUONG-29'),
  ('JOR-XDUONG-30'),
  ('JOR-XDUONG-31'),
  ('JOR-XDUONG-32'),
  ('JOR-XAM-29'),
  ('JOR-XAM-30'),
  ('JOR-XAM-31'),
  ('JOR-XAM-32'),
  ('JRG-XDUONG-29'),
  ('JRG-XDUONG-30'),
  ('JRG-XDUONG-31'),
  ('JRG-XDUONG-32'),
  ('JRG-DEN-29'),
  ('JRG-DEN-30'),
  ('JRG-DEN-31'),
  ('JRG-DEN-32'),
  ('SKK-BE-29'),
  ('SKK-BE-30'),
  ('SKK-BE-31'),
  ('SKK-BE-32'),
  ('SKK-NAVY-29'),
  ('SKK-NAVY-30'),
  ('SKK-NAVY-31'),
  ('SKK-NAVY-32'),
  ('SPT-DEN-S'),
  ('SPT-DEN-M'),
  ('SPT-DEN-L'),
  ('SPT-DEN-XL'),
  ('SPT-XAM-S'),
  ('SPT-XAM-M'),
  ('SPT-XAM-L'),
  ('SPT-XAM-XL'),
  ('SJN-XDUONG-29'),
  ('SJN-XDUONG-30'),
  ('SJN-XDUONG-31'),
  ('SJN-XDUONG-32'),
  ('SJN-TRANG-29'),
  ('SJN-TRANG-30'),
  ('SJN-TRANG-31'),
  ('SJN-TRANG-32'),
  ('QTS-DEN-29'),
  ('QTS-DEN-30'),
  ('QTS-DEN-31'),
  ('QTS-DEN-32'),
  ('QTS-XAM-29'),
  ('QTS-XAM-30'),
  ('QTS-XAM-31'),
  ('QTS-XAM-32'),
  ('QTO-DEN-29'),
  ('QTO-DEN-30'),
  ('QTO-DEN-31'),
  ('QTO-DEN-32'),
  ('QTO-BE-29'),
  ('QTO-BE-30'),
  ('QTO-BE-31'),
  ('QTO-BE-32'),
  ('VCA-DEN-S'),
  ('VCA-DEN-M'),
  ('VCA-DEN-L'),
  ('VCA-BE-S'),
  ('VCA-BE-M'),
  ('VCA-BE-L'),
  ('VXL-DEN-S'),
  ('VXL-DEN-M'),
  ('VXL-DEN-L'),
  ('VXL-HONG-S'),
  ('VXL-HONG-M'),
  ('VXL-HONG-L'),
  ('DSC-TRANG-S'),
  ('DSC-TRANG-M'),
  ('DSC-TRANG-L'),
  ('DSC-HONG-S'),
  ('DSC-HONG-M'),
  ('DSC-HONG-L'),
  ('DMH-TRANG-S'),
  ('DMH-TRANG-M'),
  ('DMH-TRANG-L'),
  ('DMH-XDUONG-S'),
  ('DMH-XDUONG-M'),
  ('DMH-XDUONG-L'),
  ('PML-DEN-FREESIZE'),
  ('PML-BE-FREESIZE'),
  ('PML-NAVY-FREESIZE'),
  ('PTC-BE-FREESIZE'),
  ('PTC-DEN-FREESIZE')
) AS s(sku)
LEFT JOIN product_variants pv ON pv.sku = s.sku
WHERE pv.sku IS NULL
) THEN RAISE EXCEPTION 'Có SKU trong danh sách chưa vào được product_variants (trùng product_id+size+color?)'; END IF; END $$;

-- 4) Khách hàng demo (14 khách, thông tin giả lập; #13 chưa có đơn để demo xóa, #14 đang ngưng)
INSERT INTO customers (full_name, phone, email, address, is_active) VALUES
('Nguyễn Minh Anh','0900000001','minhanh.demo@example.com','Quận 1, TP.HCM',true),
('Trần Quốc Bảo','0900000002','quocbao.demo@example.com','Quận 3, TP.HCM',true),
('Lê Cẩm Tú','0900000003','camtu.demo@example.com','Quận 5, TP.HCM',true),
('Phạm Hoàng Dũng','0900000004','hoangdung.demo@example.com','Quận 7, TP.HCM',true),
('Võ Thu Hà','0900000005','thuha.demo@example.com','TP. Thủ Đức, TP.HCM',true),
('Đặng Gia Huy','0900000006','giahuy.demo@example.com','Quận 10, TP.HCM',true),
('Bùi Ngọc Lan','0900000007','ngoclan.demo@example.com','Quận Bình Thạnh, TP.HCM',true),
('Hồ Thanh Phong','0900000008','thanhphong.demo@example.com','Quận Tân Bình, TP.HCM',true),
('Ngô Khánh Linh','0900000009','khanhlinh.demo@example.com','Quận Phú Nhuận, TP.HCM',true),
('Đỗ Văn Thịnh','0900000010','vanthinh.demo@example.com','Quận Gò Vấp, TP.HCM',true),
('Huỳnh Mỹ Duyên','0900000011','myduyen.demo@example.com','Quận 8, TP.HCM',true),
('Lý Anh Khoa','0900000012','anhkhoa.demo@example.com','Quận 11, TP.HCM',true),
('Trương Bảo Châu','0900000013','baochau.demo@example.com','Quận 6, TP.HCM',true),
('Mai Quốc Việt','0900000014','quocviet.demo@example.com','Quận 12, TP.HCM',false);

-- 5) Hai bảng tạm dùng để dựng 25 đơn và 50 dòng chi tiết; tự mất sau COMMIT.
-- created_by_username: nhân viên lập đơn (staff 9 đơn, staff2 7, manager 5, admin 4; warehouse không lập đơn).
CREATE TEMP TABLE _seed_orders (
 order_code text PRIMARY KEY, customer_phone varchar(15), order_date timestamp NOT NULL,
 status varchar(20) NOT NULL, payment_method varchar(20) NOT NULL, created_by_username varchar(50) NOT NULL
) ON COMMIT DROP;
INSERT INTO _seed_orders VALUES
('D001','0900000001','2026-09-05 09:15','Completed','Cash','staff'),
('D002','0900000002','2026-09-12 11:20','Completed','Transfer','staff2'),
('D003','0900000003','2026-09-19 14:05','Completed','Card','manager'),
('D004','0900000004','2026-09-26 10:30','Completed','Cash','staff'),
('D005','0900000005','2026-10-05 16:45','Completed','Transfer','staff2'),
('D006','0900000006','2026-10-06 13:00','Completed','Card','admin'),
('D007','0900000007','2026-10-07 08:40','Shipping','Cash','staff'),
('D008','0900000008','2026-10-08 12:10','Cancelled','Transfer','staff2'),
('D009','0900000009','2026-10-09 15:25','Shipping','Card','manager'),
('D010','0900000010','2026-10-10 17:35','Shipping','Cash','staff'),
('D011','0900000011','2026-10-11 10:10','Confirmed','Transfer','staff2'),
('D012','0900000012','2026-10-12 09:00','Confirmed','Card','admin'),
('D013','0900000001','2026-10-12 14:20','Confirmed','Cash','staff'),
('D014','0900000002','2026-10-13 11:30','Cancelled','Transfer','manager'),
('D015','0900000003','2026-10-13 16:00','Pending','Cash','staff'),
('D016','0900000004','2026-10-14 09:10','Pending','Card','staff2'),
('D017','0900000005','2026-10-14 10:35','Pending','Transfer','admin'),
('D018',NULL,'2026-10-14 11:05','Completed','Cash','staff'),
('D019',NULL,'2026-10-14 12:15','Shipping','Card','staff2'),
('D020','0900000012','2026-10-14 13:30','Confirmed','Transfer','manager'),
('D021','0900000006','2026-11-03 10:20','Completed','Cash','staff'),
('D022','0900000009','2026-11-08 15:40','Completed','Transfer','staff2'),
('D023','0900000011','2026-11-14 18:05','Shipping','Card','manager'),
('D024','0900000007','2026-11-19 09:30','Confirmed','Cash','staff'),
('D025',NULL,'2026-11-21 16:50','Pending','Transfer','admin');

CREATE TEMP TABLE _seed_order_lines (
 order_code text NOT NULL REFERENCES _seed_orders(order_code), sku varchar(40) NOT NULL,
 quantity int NOT NULL CHECK(quantity > 0), PRIMARY KEY(order_code,sku)
) ON COMMIT DROP;
INSERT INTO _seed_order_lines VALUES
('D001','ATB-DEN-M',1),('D001','APP-TRANG-M',2),
('D002','ATO-BE-S',1),('D002','SMO-TRANG-S',1),
('D003','JSF-XDUONG-29',1),('D003','QTS-DEN-30',1),
('D004','KBB-DEN-M',1),('D004','LCT-BE-M',1),
('D005','VCA-DEN-S',1),('D005','DSC-TRANG-M',1),
('D006','PML-DEN-FREESIZE',1),('D006','PTC-BE-FREESIZE',2),
('D007','SML-TRANG-S',1),('D007','SMK-XAM-M',1),
('D008','KGW-XAM-S',1),('D008','KDN-DEN-S',1),
('D009','JOR-XAM-30',1),('D009','SJN-TRANG-29',1),
('D010','SPT-DEN-M',2),('D010','SKK-BE-29',1),
('D011','QTO-BE-30',1),('D011','DMH-TRANG-L',1),
('D012','LCD-XAM-S',1),('D012','PML-BE-FREESIZE',1),
('D013','ATB-XAM-L',1),('D013','ATO-DEN-L',1),
('D014','APP-NAVY-M',1),('D014','SML-BE-L',1),
('D015','JSF-DEN-31',1),('D015','QTS-XAM-30',1),
('D016','KBB-NAVY-L',1),('D016','KDN-XDUONG-M',1),
('D017','VXL-HONG-M',1),('D017','DSC-HONG-S',1),
('D018','PTC-DEN-FREESIZE',1),('D018','PML-NAVY-FREESIZE',1),
('D019','JOR-XDUONG-32',1),('D019','SJN-XDUONG-32',1),
('D020','SPT-XAM-L',1),('D020','QTO-DEN-32',1),
('D021','ATB-TRANG-S',2),('D021','SKK-NAVY-30',1),
('D022','KGW-DEN-L',1),('D022','LCT-XAM-M',1),
('D023','DMH-XDUONG-S',1),('D023','VXL-DEN-M',1),
('D024','SMO-XDUONG-L',1),('D024','JSF-XDUONG-31',1),
('D025','APP-TRANG-L',1),('D025','PML-NAVY-FREESIZE',2);

DO $$ BEGIN
 IF EXISTS (SELECT 1 FROM _seed_order_lines l LEFT JOIN product_variants pv ON pv.sku=l.sku WHERE pv.variant_id IS NULL) THEN
   RAISE EXCEPTION 'Có SKU trong đơn demo không tồn tại trong product_variants';
 END IF;
 IF (SELECT COUNT(*) FROM _seed_orders) <> 25 OR (SELECT COUNT(*) FROM _seed_order_lines) <> 50 THEN
   RAISE EXCEPTION 'Số lượng fixture demo không đúng: cần 25 đơn và 50 dòng chi tiết';
 END IF;
 IF EXISTS (
   SELECT 1 FROM _seed_orders f LEFT JOIN users u ON LOWER(u.username)=LOWER(f.created_by_username)
   WHERE u.id IS NULL OR u.role NOT IN ('Admin','Manager','Sales')
 ) THEN
   RAISE EXCEPTION 'Người lập đơn demo không tồn tại hoặc không có quyền lập đơn';
 END IF;
END $$;

-- 6) Tạo đơn; total_amount được tính tự động từ sản phẩm và số lượng.
-- ORDER BY order_code để order_id khớp số thứ tự D001..D025.
INSERT INTO orders (customer_id,order_date,status,payment_method,total_amount,note,created_by)
SELECT c.customer_id,f.order_date,f.status,f.payment_method,
       SUM(p.price*l.quantity)::numeric(14,0),'Seed demo '||f.order_code,u.id
FROM _seed_orders f
JOIN _seed_order_lines l ON l.order_code=f.order_code
JOIN product_variants pv ON pv.sku=l.sku
JOIN products p ON p.product_id=pv.product_id
JOIN users u ON LOWER(u.username)=LOWER(f.created_by_username)
LEFT JOIN customers c ON c.phone=f.customer_phone
GROUP BY c.customer_id,f.order_code,f.order_date,f.status,f.payment_method,u.id
ORDER BY f.order_code;

-- 7) Chi tiết đơn, lưu giá tại thời điểm mua.
INSERT INTO order_items (order_id,variant_id,quantity,unit_price)
SELECT o.order_id,pv.variant_id,l.quantity,p.price
FROM _seed_order_lines l
JOIN product_variants pv ON pv.sku=l.sku
JOIN products p ON p.product_id=pv.product_id
JOIN orders o ON o.note='Seed demo '||l.order_code;

-- 8) Lịch sử kho: tồn trong danh sách biến thể được hiểu là tồn CUỐI.
-- Nhập đầu kỳ = tồn cuối + lượng bán ở đơn chưa hủy. Đơn hủy có Sale và CancelOrder.
-- Ngày nhập đầu kỳ: 08:00 một ngày trước đơn demo đầu tiên (2026-09-04), để lịch sử kho đúng trình tự thời gian.
INSERT INTO stock_movements (variant_id,order_id,change_qty,reason,note,created_at)
SELECT pv.variant_id,NULL,pv.stock_qty+COALESCE(a.qty,0),'Import','Tồn đầu kỳ cho dữ liệu demo',
       (SELECT date_trunc('day',MIN(order_date)) - INTERVAL '1 day' + INTERVAL '8 hours' FROM _seed_orders)
FROM product_variants pv
LEFT JOIN (
 SELECT l.sku,SUM(l.quantity)::int AS qty
 FROM _seed_order_lines l JOIN _seed_orders f ON f.order_code=l.order_code
 WHERE f.status<>'Cancelled' GROUP BY l.sku
) a ON a.sku=pv.sku
WHERE pv.stock_qty+COALESCE(a.qty,0)>0;

INSERT INTO stock_movements (variant_id,order_id,change_qty,reason,note,created_at)
SELECT pv.variant_id,o.order_id,-l.quantity,'Sale','Bán trong đơn demo '||f.order_code,f.order_date
FROM _seed_order_lines l
JOIN _seed_orders f ON f.order_code=l.order_code
JOIN product_variants pv ON pv.sku=l.sku
JOIN orders o ON o.note='Seed demo '||l.order_code;

INSERT INTO stock_movements (variant_id,order_id,change_qty,reason,note,created_at)
SELECT pv.variant_id,o.order_id,l.quantity,'CancelOrder','Hoàn tồn đơn demo '||f.order_code,f.order_date+INTERVAL '1 hour'
FROM _seed_order_lines l
JOIN _seed_orders f ON f.order_code=l.order_code
JOIN product_variants pv ON pv.sku=l.sku
JOIN orders o ON o.note='Seed demo '||l.order_code
WHERE f.status='Cancelled';

-- 9) Các kiểm tra này làm toàn bộ transaction thất bại nếu dữ liệu lệch.
DO $$ BEGIN
 IF EXISTS (
   SELECT 1 FROM orders o JOIN order_items i ON i.order_id=o.order_id
   GROUP BY o.order_id,o.total_amount
   HAVING SUM(i.quantity*i.unit_price)<>o.total_amount
 ) THEN RAISE EXCEPTION 'Tổng tiền đơn không khớp chi tiết'; END IF;
 IF EXISTS (
   SELECT 1 FROM product_variants pv
   LEFT JOIN stock_movements sm ON sm.variant_id=pv.variant_id
   GROUP BY pv.variant_id,pv.stock_qty
   HAVING COALESCE(SUM(sm.change_qty),0)<>pv.stock_qty
 ) THEN RAISE EXCEPTION 'Lịch sử biến động không khớp tồn cuối'; END IF;
 -- Tồn lũy kế theo thời gian không được âm ở bất kỳ thời điểm nào (không bán khi chưa nhập hàng)
 IF EXISTS (
   SELECT 1 FROM (
     SELECT SUM(change_qty) OVER (PARTITION BY variant_id ORDER BY created_at, movement_id) AS running_qty
     FROM stock_movements
   ) t WHERE t.running_qty < 0
 ) THEN RAISE EXCEPTION 'Có biến thể bị tồn âm trong lịch sử kho (bán trước khi nhập hàng)'; END IF;
 IF EXISTS (
   SELECT 1 FROM stock_movements
   WHERE reason='Import' AND created_at >= (SELECT MIN(order_date) FROM orders)
 ) THEN RAISE EXCEPTION 'Dòng nhập đầu kỳ phải trước đơn demo đầu tiên'; END IF;
 -- Ngưỡng tối thiểu U15
 IF (SELECT COUNT(*) FROM categories) < 5 OR (SELECT COUNT(*) FROM products) < 20
    OR (SELECT COUNT(*) FROM customers) < 10 OR (SELECT COUNT(*) FROM orders) < 20 THEN
   RAISE EXCEPTION 'Chưa đạt tối thiểu: 5 danh mục, 20 sản phẩm, 10 khách hàng, 20 đơn';
 END IF;
 IF (SELECT COUNT(DISTINCT status) FROM orders) < 5 THEN
   RAISE EXCEPTION 'Đơn demo phải có đủ 5 trạng thái';
 END IF;
 -- Mọi đơn đều có người lập, ít nhất 3 người lập khác nhau, không có đơn do Warehouse lập
 IF EXISTS (SELECT 1 FROM orders WHERE created_by IS NULL)
    OR (SELECT COUNT(DISTINCT created_by) FROM orders) < 3
    OR EXISTS (SELECT 1 FROM orders o JOIN users u ON u.id=o.created_by WHERE u.role='Warehouse') THEN
   RAISE EXCEPTION 'Người lập đơn demo không hợp lệ';
 END IF;
 -- 5 tài khoản demo tồn tại, đang mở, đúng vai trò và đăng nhập được bằng mật khẩu mặc định
 IF (SELECT COUNT(*) FROM users u
     JOIN (VALUES ('admin','Admin@123','Admin'), ('manager','Manager@123','Manager'),
                  ('staff','Staff@123','Sales'), ('staff2','Staff2@123','Sales'),
                  ('warehouse','Warehouse@123','Warehouse')) AS d(username,pwd,role)
       ON LOWER(u.username)=d.username
     WHERE u.is_active AND u.role=d.role AND u.password_hash LIKE '$2a$11$%'
       AND crypt(d.pwd,u.password_hash)=u.password_hash) <> 5 THEN
   RAISE EXCEPTION 'Tài khoản demo chưa đúng (thiếu, bị khóa, sai vai trò hoặc sai mật khẩu)';
 END IF;
END $$;

SELECT
 (SELECT COUNT(*) FROM users) AS users,
 (SELECT COUNT(*) FROM categories) AS categories,
 (SELECT COUNT(*) FROM products) AS products,
 (SELECT COUNT(*) FROM product_variants) AS variants,
 (SELECT COUNT(*) FROM customers) AS customers,
 (SELECT COUNT(*) FROM orders) AS orders,
 (SELECT COUNT(*) FROM order_items) AS order_items,
 (SELECT COUNT(*) FROM stock_movements) AS stock_movements;

-- Số đơn theo người lập (để soát nhanh sau khi chạy)
SELECT u.username, u.role, COUNT(o.order_id) AS so_don
FROM users u LEFT JOIN orders o ON o.created_by=u.id
WHERE LOWER(u.username) IN ('admin','manager','staff','staff2','warehouse')
GROUP BY u.username, u.role
ORDER BY so_don DESC;

COMMIT;