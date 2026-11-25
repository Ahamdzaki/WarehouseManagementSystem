
using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface ISupplierService
{
    Task<PagedResponse<SupplierResponse>> GetAllAsync(
        SupplierQueryParameters query);

    Task<SupplierResponse?> GetByIdAsync(Guid id);

    Task<SupplierResponse> CreateAsync(CreateSupplierRequest request);

    Task<SupplierResponse?> UpdateAsync(Guid id, UpdateSupplierRequest request);

    Task<bool> DeleteAsync(Guid id);
    Task<byte[]> ExportSelectedAsync(IReadOnlyCollection<Guid> supplierIds);
    Task<byte[]> ExportCurrentPageAsync(SupplierQueryParameters query);
    Task<byte[]> ExportAllAsync(SupplierQueryParameters query);
}
