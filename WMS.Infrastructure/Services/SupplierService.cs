
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _supplierRepository;

    public SupplierService(ISupplierRepository supplierRepository)
    {
        _supplierRepository = supplierRepository;
    }

    // Get all active suppliers.
    public async Task<List<SupplierResponse>> GetAllAsync()
    {
        var suppliers = await _supplierRepository.GetAllAsync();

        return suppliers.Select(ToResponse).ToList();
    }

    // Get supplier by ID.
    public async Task<SupplierResponse?> GetByIdAsync(Guid id)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id);

        if (supplier == null)
            return null;

        return ToResponse(supplier);
    }

    // Create supplier.
    public async Task<SupplierResponse> CreateAsync(
        CreateSupplierRequest request)
    {
        var supplier = new Supplier
        {
            SupplierId = Guid.NewGuid(),
            SupplierName = request.SupplierName.Trim(),
            Address = request.Address,
            PhoneNumber = request.PhoneNumber,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        await _supplierRepository.AddAsync(supplier);
        await _supplierRepository.SaveChangesAsync();

        return ToResponse(supplier);
    }

    // Update supplier.
    public async Task<SupplierResponse?> UpdateAsync(
        Guid id, UpdateSupplierRequest request)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id);

        if (supplier == null)
            return null;

        supplier.SupplierName = request.SupplierName.Trim();
        supplier.Address = request.Address;
        supplier.PhoneNumber = request.PhoneNumber;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _supplierRepository.SaveChangesAsync();

        return ToResponse(supplier);
    }

    // Deactivate supplier.
    public async Task<bool> DeleteAsync(Guid id)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id);

        if (supplier == null)
            return false;

        await _supplierRepository.DeleteAsync(supplier);

        supplier.UpdatedAt = DateTime.UtcNow;

        await _supplierRepository.SaveChangesAsync();

        return true;
    }

    // Activate supplier.
    public async Task<bool> ActivateAsync(Guid id)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id);

        if (supplier == null)
            return false;

        supplier.IsActive = true;
        supplier.UpdatedAt = DateTime.UtcNow;

        await _supplierRepository.SaveChangesAsync();

        return true;
    }

    // Convert Supplier entity into SupplierResponse DTO.
    private static SupplierResponse ToResponse(Supplier supplier)
    {
        return new SupplierResponse
        {
            SupplierId = supplier.SupplierId,
            SupplierName = supplier.SupplierName,
            Address = supplier.Address,
            PhoneNumber = supplier.PhoneNumber,
            IsActive = supplier.IsActive,
            CreatedAt = supplier.CreatedAt,
            UpdatedAt = supplier.UpdatedAt
        };
    }
}
