# Test cases: sản phẩm, biến thể và tồn kho (K3–K8)

Các ca dưới đây dành cho kiểm thử thủ công trên database thử nghiệm đã chạy `database/schema.sql` và có `.env` hợp lệ. Không chạy các ca tạo/sửa/xóa trên database dùng chung nếu nhóm chưa thống nhất dữ liệu test. Cột **Kết quả thực tế** cần được người chạy điền sau khi thao tác; hiện trạng tài liệu chưa khẳng định các ca đã chạy với database thật.

## Chuẩn bị

1. Build và chạy ứng dụng bằng cấu hình Debug.
2. Đăng nhập database thử nghiệm đã có ít nhất một danh mục đang hoạt động.
3. Dùng tên sản phẩm có tiền tố riêng, ví dụ `TEST-KIEN-20261016`, để không nhầm với dữ liệu demo.
4. Tạo sản phẩm test có giá dương; qua **Biến thể** thêm một size/màu và SKU riêng.
5. Sau ca kiểm thử, xóa dữ liệu test nếu chưa có lịch sử đơn/kho; nếu đã phát sinh lịch sử thì giữ lại hoặc reset database test theo quy trình của nhóm.

## Ma trận ca kiểm thử

| ID | Mã | Thao tác | Kết quả mong đợi | Kết quả thực tế |
|---|---|---|---|---|
| P-01 | K3 | Lưu sản phẩm với tên rỗng | Bị từ chối và chỉ rõ trường tên | Chưa chạy |
| P-02 | K3 | Lưu sản phẩm với giá 0 hoặc âm | Bị từ chối | Chưa chạy |
| P-03 | K3 | Lưu sản phẩm hợp lệ và mở lại trang | Sản phẩm xuất hiện với ảnh/giá/danh mục đúng | Chưa chạy |
| V-01 | K4 | Thêm biến thể SKU/size/màu mới | Được lưu; tồn ban đầu bằng 0 | Chưa chạy |
| V-02 | K4 | Thêm cùng sản phẩm với size/màu trùng nhưng khác hoa thường/khoảng trắng | Bị từ chối; danh sách không có bản ghi thứ hai | Chưa chạy |
| V-03 | K4 | Dùng SKU đã được biến thể khác dùng | Bị từ chối; thông báo SKU trùng | Chưa chạy |
| V-04 | K4 | Sửa SKU hoặc size/màu của biến thể đã nhập tồn | Thông tin được cập nhật, số tồn không thay đổi | Chưa chạy |
| V-05 | K4 | Xóa biến thể chưa được tham chiếu | Xóa thành công sau khi xác nhận | Chưa chạy |
| V-06 | K4 | Xóa biến thể đã có lịch sử đơn hoặc kho | Database chặn xóa; giao diện báo không thể xóa vì có lịch sử | Chưa chạy |
| F-01 | K5 | Lọc theo một phần tên | Chỉ sản phẩm có tên khớp được hiển thị | Chưa chạy |
| F-02 | K5 | Chọn danh mục, khoảng giá, trạng thái cùng lúc | Kết quả thỏa mãn đồng thời tất cả điều kiện | Chưa chạy |
| F-03 | K5 | Nhập giá tối thiểu lớn hơn tối đa | Báo lỗi điều kiện giá; không hiển thị kết quả sai | Chưa chạy |
| F-04 | K5 | Từ khóa chắc chắn không tồn tại | Danh sách rỗng, không lỗi ứng dụng | Chưa chạy |
| I-01 | K6 | Nhập thêm 10 cho biến thể tồn 0, ghi chú `TEST import` | Tồn thành 10; lịch sử có `Import`, `+10`, ghi chú tương ứng | Chưa chạy |
| I-02 | K6 | Điều chỉnh tồn thực tế từ 10 xuống 6 | Tồn thành 6; lịch sử có `Adjustment`, `-4` | Chưa chạy |
| I-03 | K6 | Điều chỉnh tồn về đúng số hiện tại | Tồn giữ nguyên; không tạo dòng lịch sử có số lượng 0 | Chưa chạy |
| I-04 | K6 | Nhập số lượng 0 hoặc âm | Bị từ chối; tồn và lịch sử không đổi | Chưa chạy |
| I-05 | K6 | Điều chỉnh tồn âm hoặc nhập số thập phân | Bị từ chối; tồn và lịch sử không đổi | Chưa chạy |
| I-06 | K6 | Nhập hàng hợp lệ nhưng database từ chối ghi lịch sử (chỉ thử trên DB test) | Transaction rollback cả số tồn lẫn lịch sử | Chưa chạy |
| L-01 | K7 | Gọi danh sách cảnh báo với ngưỡng 5; có tồn 4, 5, 6 | Chỉ tồn 4 được trả về; chỉ sản phẩm đang bán xuất hiện | Chưa chạy |
| L-02 | K7 | Gọi danh sách cảnh báo với ngưỡng âm | Service từ chối tham số | Chưa chạy |

## Cách chạy kiểm tra lọc K5

Tạo hoặc chọn vài sản phẩm test khác tên, danh mục, giá và trạng thái. Trên trang **Sản phẩm**, kiểm tra từng điều kiện riêng trước; sau đó bật nhiều điều kiện cùng lúc. Nút **Xóa lọc** phải trả danh sách về toàn bộ sản phẩm.

## Hợp đồng hàm cảnh báo tồn thấp K7

Module Dashboard có thể gọi `new ProductService().GetLowStockItems(threshold)`. `threshold` là số không âm do dashboard cấu hình; kết quả gồm các biến thể đang bán có `StockQuantity < threshold`. Mỗi phần tử chứa mã biến thể, tên sản phẩm, SKU, size, màu và tồn hiện tại. Hợp nhất giao diện dashboard cần phối hợp với người phụ trách D5.
