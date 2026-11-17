
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface IStockMovementRepository
{
    Task AddAsync(StockMovement movement);

    Task<List<StockMovement>> GetMovementsAsync(Guid? productId);
}
