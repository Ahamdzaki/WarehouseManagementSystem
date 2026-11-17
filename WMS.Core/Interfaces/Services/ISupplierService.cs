
using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface ISupplierService
{
    Task<List<SupplierResponse>> GetAllAsync();

    Task<SupplierResponse?> GetByIdAsync(Guid id);

    Task<SupplierResponse> CreateAsync(CreateSupplierRequest request);

    Task<SupplierResponse?> UpdateAsync(Guid id, UpdateSupplierRequest request);

    Task<bool> DeleteAsync(Guid id);

    Task<bool> ActivateAsync(Guid id);
}
