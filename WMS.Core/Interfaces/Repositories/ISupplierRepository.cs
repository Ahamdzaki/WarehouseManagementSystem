
using WMS.Core.DTOs;
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface ISupplierRepository
{
    Task<(List<Supplier> Items, int TotalCount)> GetPageAsync(
        SupplierQueryParameters query);

    Task<List<SupplierExportRow>> GetForExportAsync(
        SupplierQueryParameters query,
        bool currentPageOnly);

    Task<List<SupplierExportRow>> GetExportRowsByIdsAsync(
        IReadOnlyCollection<Guid> supplierIds);

    Task<List<Supplier>> GetAllAsync();

    Task<Supplier?> GetByIdAsync(Guid id);

    Task AddAsync(Supplier supplier);

    Task DeleteAsync(Supplier supplier);

    Task SaveChangesAsync();
}
