using System.Threading.Tasks;
using Npgsql;

namespace catstume.Api.Services
{
    /// <summary>
    /// Cung cấp hàm trừ tồn và hoàn tồn kho dùng chung transaction với Đơn hàng (Thư - T16, T17).
    /// </summary>
    public interface IInventoryTransactionService
    {
        /// <summary>
        /// Trừ tồn kho và ghi lịch sử bán hàng trong transaction của luồng tạo đơn.
        /// Chống race condition với câu lệnh UPDATE ... WHERE stock_qty >= quantity RETURNING stock_qty.
        /// </summary>
        Task<int> DeductStockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId);

        /// <summary>
        /// Hoàn trả tồn kho và ghi lịch sử hủy đơn trong transaction của luồng hủy đơn.
        /// </summary>
        Task<int> RestoreStockAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId);
    }
}
