
using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get all active products.
    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Unit)
            .Include(p => p.Currency)
            .Where(p => p.IsActive)
            .AsNoTracking()
            .ToListAsync();
    }

    public Task<List<InventoryExportRow>> GetInventoryExportRowsAsync()
    {
        return _context.Products
            .AsNoTracking()
            .Where(product => product.IsActive)
            .OrderBy(product => product.ProductName)
            .ThenBy(product => product.ProductId)
            .Select(product => new InventoryExportRow
            {
                ProductName = product.ProductName,
                CategoryName = product.Category == null
                    ? null
                    : product.Category.CategoryName,
                UnitName = product.Unit == null ? null : product.Unit.UnitName,
                QuantityInStock = product.QuantityInStock,
                PurchasePrice = product.PurchasePrice,
                SellingPrice = product.SellingPrice,
                CurrencyCode = product.Currency == null
                    ? null
                    : product.Currency.CurrencyCode,
                IsActive = product.IsActive
            })
            .ToListAsync();
    }

    // Get one product by ID.
    public async Task<Product?> GetByIdAsync(Guid id)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Unit)
            .Include(p => p.Currency)
            .FirstOrDefaultAsync(p => p.ProductId == id);
    }

    // Check whether category exists.
    public async Task<bool> CategoryExistsAsync(Guid categoryId)
    {
        return await _context.Categories
            .AnyAsync(c => c.CategoryId == categoryId);
    }

    // Check whether unit exists.
    public async Task<bool> UnitExistsAsync(Guid unitId)
    {
        return await _context.Units
            .AnyAsync(u => u.UnitId == unitId);
    }

    // Check whether currency exists.
    public async Task<bool> CurrencyExistsAsync(Guid currencyId)
    {
        return await _context.Currencies
            .AnyAsync(c => c.CurrencyId == currencyId);
    }

    // Add a new product.
    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    // Deactivate product instead of permanently deleting it.
    public Task DeleteAsync(Product product)
    {
        product.IsActive = false;
        return Task.CompletedTask;
    }

    // Save changes to database.
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
