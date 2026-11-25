
using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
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

    public async Task<(List<Supplier> Items, int TotalCount)> GetPageAsync(
        SupplierQueryParameters query)
    {
        var filtered = FilteredQuery(query);
        var totalCount = await filtered.CountAsync();
        var items = await ApplySorting(filtered, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<List<SupplierExportRow>> GetForExportAsync(
        SupplierQueryParameters query,
        bool currentPageOnly)
    {
        IQueryable<Supplier> ordered = ApplySorting(FilteredQuery(query), query);
        if (currentPageOnly)
        {
            ordered = ordered
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize);
        }

        return ordered.Select(supplier => new SupplierExportRow
        {
            SupplierId = supplier.SupplierId,
            SupplierName = supplier.SupplierName,
            PhoneNumber = supplier.PhoneNumber,
            Address = supplier.Address,
            IsActive = supplier.IsActive,
            CreatedAt = supplier.CreatedAt
        }).ToListAsync();
    }

    public Task<List<SupplierExportRow>> GetExportRowsByIdsAsync(
        IReadOnlyCollection<Guid> supplierIds)
    {
        return _context.Suppliers
            .AsNoTracking()
            .Where(supplier => supplierIds.Contains(supplier.SupplierId))
            .OrderBy(supplier => supplier.SupplierName)
            .ThenBy(supplier => supplier.SupplierId)
            .Select(supplier => new SupplierExportRow
            {
                SupplierId = supplier.SupplierId,
                SupplierName = supplier.SupplierName,
                PhoneNumber = supplier.PhoneNumber,
                Address = supplier.Address,
                IsActive = supplier.IsActive,
                CreatedAt = supplier.CreatedAt
            })
            .ToListAsync();
    }

    // Get all active suppliers for existing callers.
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

    private IQueryable<Supplier> FilteredQuery(SupplierQueryParameters query)
    {
        var suppliers = _context.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            suppliers = suppliers.Where(supplier =>
                supplier.SupplierName.Contains(search) ||
                (supplier.PhoneNumber != null && supplier.PhoneNumber.Contains(search)));
        }

        if (query.IsActive.HasValue)
            suppliers = suppliers.Where(supplier =>
                supplier.IsActive == query.IsActive.Value);

        if (query.FromDate.HasValue)
        {
            var from = query.FromDate.Value.Date;
            suppliers = suppliers.Where(supplier => supplier.CreatedAt >= from);
        }

        if (query.ToDate.HasValue)
        {
            var until = query.ToDate.Value.Date.AddDays(1);
            suppliers = suppliers.Where(supplier => supplier.CreatedAt < until);
        }

        return suppliers;
    }

    private static IOrderedQueryable<Supplier> ApplySorting(
        IQueryable<Supplier> query,
        SupplierQueryParameters parameters)
    {
        var descending = parameters.SortDirection.Equals(
            "desc", StringComparison.OrdinalIgnoreCase);

        return parameters.SortBy.Trim().ToLowerInvariant() switch
        {
            "suppliername" => descending
                ? query.OrderByDescending(supplier => supplier.SupplierName)
                    .ThenBy(supplier => supplier.SupplierId)
                : query.OrderBy(supplier => supplier.SupplierName)
                    .ThenBy(supplier => supplier.SupplierId),
            "phonenumber" => descending
                ? query.OrderByDescending(supplier => supplier.PhoneNumber)
                    .ThenBy(supplier => supplier.SupplierId)
                : query.OrderBy(supplier => supplier.PhoneNumber)
                    .ThenBy(supplier => supplier.SupplierId),
            _ => descending
                ? query.OrderByDescending(supplier => supplier.CreatedAt)
                    .ThenBy(supplier => supplier.SupplierId)
                : query.OrderBy(supplier => supplier.CreatedAt)
                    .ThenBy(supplier => supplier.SupplierId)
        };
    }
}
