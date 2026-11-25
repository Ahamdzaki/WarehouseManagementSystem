
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class SupplierService : ISupplierService
{
    private static readonly int[] SupportedPageSizes = [20, 50, 100];
    private static readonly string[] SupportedSortFields =
        ["SupplierName", "PhoneNumber", "CreatedAt"];

    private readonly ISupplierRepository _supplierRepository;

    public SupplierService(ISupplierRepository supplierRepository)
    {
        _supplierRepository = supplierRepository;
    }

    public async Task<PagedResponse<SupplierResponse>> GetAllAsync(
        SupplierQueryParameters query)
    {
        ValidateQuery(query, validatePagination: true);
        var (suppliers, totalCount) = await _supplierRepository.GetPageAsync(query);
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<SupplierResponse>
        {
            Items = suppliers.Select(ToResponse).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = query.PageNumber > 1,
            HasNextPage = query.PageNumber < totalPages
        };
    }

    public async Task<byte[]> ExportSelectedAsync(
        IReadOnlyCollection<Guid> supplierIds)
    {
        if (supplierIds == null || supplierIds.Count == 0 ||
            supplierIds.Any(id => id == Guid.Empty))
            throw new ArgumentException("Select at least one valid supplier to export.");

        var ids = supplierIds.Distinct().ToArray();
        var suppliers = await _supplierRepository.GetExportRowsByIdsAsync(ids);
        if (suppliers.Count != ids.Length)
            throw new ArgumentException("One or more selected suppliers do not exist.");

        return CreateExcelFile(suppliers);
    }

    public async Task<byte[]> ExportCurrentPageAsync(SupplierQueryParameters query)
    {
        ValidateQuery(query, validatePagination: true);
        var suppliers = await _supplierRepository.GetForExportAsync(query, true);
        return CreateExcelFile(suppliers);
    }

    public async Task<byte[]> ExportAllAsync(SupplierQueryParameters query)
    {
        ValidateQuery(query, validatePagination: false);
        var suppliers = await _supplierRepository.GetForExportAsync(query, false);
        return CreateExcelFile(suppliers);
    }

    private static void ValidateQuery(
        SupplierQueryParameters query,
        bool validatePagination)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue &&
            query.FromDate.Value.Date > query.ToDate.Value.Date)
            throw new ArgumentException("The start date cannot be later than the end date.");

        if (string.IsNullOrWhiteSpace(query.SortBy) ||
            !SupportedSortFields.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException(
                "SortBy must be SupplierName, PhoneNumber, or CreatedAt.");

        if (string.IsNullOrWhiteSpace(query.SortDirection) ||
            (!query.SortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase) &&
             !query.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("SortDirection must be asc or desc.");

        if (validatePagination)
        {
            if (query.PageNumber < 1)
                throw new ArgumentException("PageNumber must be greater than zero.");
            if ((long)(query.PageNumber - 1) * query.PageSize > int.MaxValue)
                throw new ArgumentException("PageNumber is too large.");
            if (!SupportedPageSizes.Contains(query.PageSize))
                throw new ArgumentException("PageSize must be 20, 50, or 100.");
        }
    }

    private static byte[] CreateExcelFile(IReadOnlyCollection<SupplierExportRow> suppliers)
    {
        var headers = new[]
        {
            "SupplierId", "SupplierName", "PhoneNumber", "Address", "IsActive", "CreatedAt"
        };
        var rows = suppliers.Select(supplier => (IReadOnlyList<object?>)[
            supplier.SupplierId,
            supplier.SupplierName,
            supplier.PhoneNumber,
            supplier.Address,
            supplier.IsActive ? "Active" : "Inactive",
            supplier.CreatedAt
        ]);

        return ExcelExportBuilder.Create(
            "Suppliers", headers, rows, dateColumns: [6]);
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
        supplier.IsActive = request.IsActive;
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
