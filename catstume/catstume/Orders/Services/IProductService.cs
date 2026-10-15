using System.Collections.Generic;
using Npgsql;
using catstume.Orders.Models;

namespace catstume.Orders.Services
{
    /// <summary>
    /// Hợp đồng giữa module Đơn hàng và module Sản phẩm: tra cứu biến thể
    /// và cập nhật tồn kho. ProductService là implementation PostgreSQL (K2);
    /// MockProductService mô phỏng dữ liệu trong bộ nhớ.
    /// </summary>
    public interface IProductService
    {
        List<VariantInfo> SearchVariants(string keyword);
        VariantInfo? GetVariant(int variantId);

        /// <summary>
        /// Trừ tồn và ghi lịch sử bán trong transaction do luồng tạo đơn mở.
        /// Implementation không được tự commit hoặc rollback transaction.
        /// </summary>
        int DeductStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId);

        /// <summary>
        /// Hoàn tồn và ghi lịch sử hủy đơn trong transaction do bên gọi mở.
        /// Implementation không được tự commit hoặc rollback transaction.
        /// </summary>
        int RestoreStock(
            NpgsqlConnection connection,
            NpgsqlTransaction transaction,
            int variantId,
            int quantity,
            int orderId);
    }
}
