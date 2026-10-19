using System;

namespace catstume.Orders.Models
{
    /// <summary>
    /// Định nghĩa trạng thái và luật chuyển trạng thái đơn hàng (Task T6).
    /// Hợp đồng trạng thái: Pending -> Confirmed -> Shipping -> Completed
    /// hoặc Hủy (Cancelled) khi chưa hoàn tất; không cho phép chuyển từ Hủy sang trạng thái khác
    /// và không cho phép sửa/hủy đơn đã Hoàn tất.
    /// </summary>
    public static class OrderStatusHelper
    {
        public const string Pending = "Pending";
        public const string Confirmed = "Confirmed";
        public const string Shipping = "Shipping";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        /// <summary>
        /// Chuyển đổi mã trạng thái tiếng Anh sang tên tiếng Việt hiển thị trên UI.
        /// </summary>
        public static string ToVietnamese(string status) => status switch
        {
            Pending => "Chờ xác nhận",
            Confirmed => "Đã xác nhận",
            Shipping => "Đang giao",
            Completed => "Hoàn thành",
            Cancelled => "Đã hủy",
            _ => status
        };

        /// <summary>
        /// Kiểm tra tính hợp lệ của việc chuyển từ trạng thái hiện tại sang trạng thái đích.
        /// Quy tắc:
        /// - Pending -> Confirmed, Cancelled
        /// - Confirmed -> Shipping, Cancelled
        /// - Shipping -> Completed, Cancelled
        /// - Completed -> Không được chuyển đi đâu (trạng thái kết thúc)
        /// - Cancelled -> Không được chuyển đi đâu (trạng thái kết thúc)
        /// </summary>
        public static bool CanTransition(string currentStatus, string targetStatus)
        {
            if (string.Equals(currentStatus, targetStatus, StringComparison.OrdinalIgnoreCase))
                return false;

            return currentStatus switch
            {
                Pending => targetStatus is Confirmed or Cancelled,
                Confirmed => targetStatus is Shipping or Cancelled,
                Shipping => targetStatus is Completed or Cancelled,
                Completed => false,
                Cancelled => false,
                _ => false
            };
        }

        /// <summary>
        /// Lấy trạng thái bước kế tiếp trong tiến trình chuẩn (Forward path).
        /// </summary>
        public static string? GetNextForwardStatus(string currentStatus) => currentStatus switch
        {
            Pending => Confirmed,
            Confirmed => Shipping,
            Shipping => Completed,
            _ => null
        };

        /// <summary>
        /// Tên nhãn nút bấm cho hành động kế tiếp.
        /// </summary>
        public static string? GetNextActionLabel(string currentStatus) => currentStatus switch
        {
            Pending => "Xác nhận đơn",
            Confirmed => "Giao hàng",
            Shipping => "Hoàn tất đơn",
            _ => null
        };

        /// <summary>
        /// Đơn có thể hủy được hay không (chỉ hủy khi chưa Completed hoặc chưa Cancelled).
        /// </summary>
        public static bool CanCancel(string currentStatus) =>
            currentStatus is Pending or Confirmed or Shipping;
    }
}

