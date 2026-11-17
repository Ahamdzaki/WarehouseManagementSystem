
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface ISupplierRepository
{
    Task<List<Supplier>> GetAllAsync();

    Task<Supplier?> GetByIdAsync(Guid id);

    Task AddAsync(Supplier supplier);

    Task DeleteAsync(Supplier supplier);

    Task SaveChangesAsync();
}
