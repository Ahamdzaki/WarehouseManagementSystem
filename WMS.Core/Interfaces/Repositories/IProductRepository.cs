
using WMS.Core.DTOs;
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync();

    Task<List<InventoryExportRow>> GetInventoryExportRowsAsync();

    Task<Product?> GetByIdAsync(Guid id);

    Task<bool> CategoryExistsAsync(Guid categoryId);

    Task<bool> UnitExistsAsync(Guid unitId);

    Task<bool> CurrencyExistsAsync(Guid currencyId);

    Task AddAsync(Product product);

    Task DeleteAsync(Product product);

    Task SaveChangesAsync();
}
