
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class StockMovementRepository : IStockMovementRepository
{
    private readonly ApplicationDbContext _context;

    public StockMovementRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(StockMovement movement)
    {
        await _context.StockMovements.AddAsync(movement);
    }

    public async Task<List<StockMovement>> GetMovementsAsync(Guid? productId)
    {
        var query = _context.StockMovements
            .Include(m => m.Product)
            .AsNoTracking()
            .AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(m => m.ProductId == productId.Value);
        }

        return await query
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();
    }
}
