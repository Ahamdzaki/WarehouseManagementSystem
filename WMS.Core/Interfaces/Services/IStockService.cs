
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;

namespace WMS.Core.Interfaces.Services;

public interface IStockService
{
    // Adds a movement to the shared DbContext.
    // The caller is responsible for saving all changes.
    Task RecordMovementAsync(
        Product product,
        StockMovementType type,
        decimal quantityChange,
        string? reference = null,
        string? note = null);

    Task StockInAsync(StockInRequest request);

    Task StockOutAsync(StockOutRequest request);

    Task AdjustAsync(StockAdjustmentRequest request);

    Task<List<StockMovementResponse>> GetMovementsAsync(Guid? productId);

    Task<StockBalanceResponse?> GetBalanceAsync(Guid productId);

    Task<byte[]> ExportInventoryAsync();
}
