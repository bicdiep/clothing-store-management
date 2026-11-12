using System.Collections.Generic;
using System.Threading.Tasks;
using catstume.Core.DTOs.Inventory;
using Npgsql;

namespace catstume.Api.Repositories
{
    public interface IInventoryRepository
    {
        Task<List<InventoryItemDto>> GetItemsAsync(string? keyword = null);
        Task<List<InventoryItemDto>> GetLowStockAsync(int threshold = 10);
        Task<int> ReceiveStockAsync(int variantId, int quantity, string? note);
        Task<int> AdjustStockAsync(int variantId, int targetStock, string? note);
        Task<List<StockMovementDto>> GetMovementsAsync(int? variantId = null, int limit = 100);

        // Transaction methods
        Task<int> DeductStockInTransactionAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId);
        Task<int> RestoreStockInTransactionAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, int variantId, int quantity, int orderId);
    }
}
