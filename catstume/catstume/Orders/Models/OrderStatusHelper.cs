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
        public static string ToVietnamese(string status)
        {
            if (string.Equals(status, Pending, StringComparison.OrdinalIgnoreCase)) return "Chờ xác nhận";
            if (string.Equals(status, Confirmed, StringComparison.OrdinalIgnoreCase)) return "Đã xác nhận";
            if (string.Equals(status, Shipping, StringComparison.OrdinalIgnoreCase)) return "Đang giao";
            if (string.Equals(status, Completed, StringComparison.OrdinalIgnoreCase)) return "Hoàn thành";
            if (string.Equals(status, Cancelled, StringComparison.OrdinalIgnoreCase)) return "Đã hủy";
            return status ?? string.Empty;
        }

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
            if (string.IsNullOrWhiteSpace(currentStatus) || string.IsNullOrWhiteSpace(targetStatus))
                return false;

            if (string.Equals(currentStatus, targetStatus, StringComparison.OrdinalIgnoreCase))
                return false;

            if (string.Equals(currentStatus, Pending, StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, Confirmed, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(targetStatus, Cancelled, StringComparison.OrdinalIgnoreCase);

            if (string.Equals(currentStatus, Confirmed, StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, Shipping, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(targetStatus, Cancelled, StringComparison.OrdinalIgnoreCase);

            if (string.Equals(currentStatus, Shipping, StringComparison.OrdinalIgnoreCase))
                return string.Equals(targetStatus, Completed, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(targetStatus, Cancelled, StringComparison.OrdinalIgnoreCase);

            return false;
        }

        /// <summary>
        /// Lấy trạng thái bước kế tiếp trong tiến trình chuẩn (Forward path).
        /// </summary>
        public static string? GetNextForwardStatus(string currentStatus)
        {
            if (string.Equals(currentStatus, Pending, StringComparison.OrdinalIgnoreCase)) return Confirmed;
            if (string.Equals(currentStatus, Confirmed, StringComparison.OrdinalIgnoreCase)) return Shipping;
            if (string.Equals(currentStatus, Shipping, StringComparison.OrdinalIgnoreCase)) return Completed;
            return null;
        }

        /// <summary>
        /// Tên nhãn nút bấm cho hành động kế tiếp.
        /// </summary>
        public static string? GetNextActionLabel(string currentStatus)
        {
            if (string.Equals(currentStatus, Pending, StringComparison.OrdinalIgnoreCase)) return "Xác nhận đơn";
            if (string.Equals(currentStatus, Confirmed, StringComparison.OrdinalIgnoreCase)) return "Giao hàng";
            if (string.Equals(currentStatus, Shipping, StringComparison.OrdinalIgnoreCase)) return "Hoàn tất đơn";
            return null;
        }

        /// <summary>
        /// Đơn có thể hủy được hay không (chỉ hủy khi chưa Completed hoặc chưa Cancelled).
        /// </summary>
        public static bool CanCancel(string currentStatus) =>
            string.Equals(currentStatus, Pending, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentStatus, Confirmed, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(currentStatus, Shipping, StringComparison.OrdinalIgnoreCase);
    }
}

