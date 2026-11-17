
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class SupplierRepository : ISupplierRepository
{
    private readonly ApplicationDbContext _context;

    public SupplierRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all active suppliers.
    public async Task<List<Supplier>> GetAllAsync()
    {
        return await _context.Suppliers
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.SupplierName)
            .ToListAsync();
    }

    // Get supplier by ID.
    public async Task<Supplier?> GetByIdAsync(Guid id)
    {
        return await _context.Suppliers.FindAsync(id);
    }

    // Add supplier.
    public async Task AddAsync(Supplier supplier)
    {
        await _context.Suppliers.AddAsync(supplier);
    }

    // Deactivate supplier instead of permanently deleting.
    public Task DeleteAsync(Supplier supplier)
    {
        supplier.IsActive = false;

        return Task.CompletedTask;
    }

    // Save changes to database.
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
