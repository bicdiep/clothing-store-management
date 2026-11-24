// Các test API dùng chung một database thật và nhiều test cùng đọc/ghi tồn kho của cùng biến thể,
// nên phải chạy tuần tự để phép so sánh "tồn trước/sau" không bị test khác chen vào.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
