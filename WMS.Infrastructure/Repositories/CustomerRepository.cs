
using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly ApplicationDbContext _context;

    public CustomerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Customer> Items, int TotalCount)> GetPageAsync(
        CustomerQueryParameters query)
    {
        var filteredQuery = FilteredQuery(query);
        var totalCount = await filteredQuery.CountAsync();
        var items = await ApplySorting(filteredQuery, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<List<CustomerExportRow>> GetForExportAsync(
        CustomerQueryParameters query,
        bool currentPageOnly)
    {
        IQueryable<Customer> orderedQuery =
            ApplySorting(FilteredQuery(query), query);

        if (currentPageOnly)
        {
            orderedQuery = orderedQuery
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize);
        }

        return orderedQuery.Select(customer => new CustomerExportRow
        {
            CustomerName = customer.CustomerName,
            PhoneNumber = customer.PhoneNumber,
            IsActive = customer.IsActive,
            CreatedByName = customer.CreatedByUser == null
                ? null
                : customer.CreatedByUser.FullName,
            CreatedAt = customer.CreatedAt
        }).ToListAsync();
    }

    public Task<List<CustomerExportRow>> GetExportRowsByIdsAsync(
        IReadOnlyCollection<Guid> customerIds)
    {
        return _context.Customers
            .AsNoTracking()
            .Where(customer => customerIds.Contains(customer.CustomerId))
            .OrderBy(customer => customer.CustomerName)
            .ThenBy(customer => customer.CustomerId)
            .Select(customer => new CustomerExportRow
            {
                CustomerName = customer.CustomerName,
                PhoneNumber = customer.PhoneNumber,
                IsActive = customer.IsActive,
                CreatedByName = customer.CreatedByUser == null
                    ? null
                    : customer.CreatedByUser.FullName,
                CreatedAt = customer.CreatedAt
            })
            .ToListAsync();
    }

    public Task<Customer?> GetByIdAsync(Guid id)
    {
        return CustomerQuery(tracking: true)
            .FirstOrDefaultAsync(customer => customer.CustomerId == id);
    }

    public Task<bool> UserExistsAsync(Guid userId)
    {
        return _context.Users.AnyAsync(user => user.Id == userId);
    }

    public Task AddAsync(Customer customer)
    {
        return _context.Customers.AddAsync(customer).AsTask();
    }

    public Task DeleteAsync(Customer customer)
    {
        customer.IsActive = false;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }

    private IQueryable<Customer> FilteredQuery(CustomerQueryParameters query)
    {
        var customers = CustomerQuery();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            customers = customers.Where(customer =>
                customer.CustomerName.Contains(search) ||
                (customer.PhoneNumber != null &&
                 customer.PhoneNumber.Contains(search)));
        }

        if (query.IsActive.HasValue)
            customers = customers.Where(customer =>
                customer.IsActive == query.IsActive.Value);

        if (query.CreatedByUserId.HasValue)
            customers = customers.Where(customer =>
                customer.CreatedByUserId == query.CreatedByUserId.Value);

        if (query.FromDate.HasValue)
        {
            var start = query.FromDate.Value.Date;
            customers = customers.Where(customer => customer.CreatedAt >= start);
        }

        if (query.ToDate.HasValue)
        {
            var exclusiveEnd = query.ToDate.Value.Date.AddDays(1);
            customers = customers.Where(customer =>
                customer.CreatedAt < exclusiveEnd);
        }

        return customers;
    }

    private IQueryable<Customer> CustomerQuery(bool tracking = false)
    {
        var query = _context.Customers
            .Include(customer => customer.CreatedByUser);

        return tracking ? query : query.AsNoTracking();
    }

    private static IOrderedQueryable<Customer> ApplySorting(
        IQueryable<Customer> query,
        CustomerQueryParameters parameters)
    {
        var descending = parameters.SortDirection.Equals(
            "desc", StringComparison.OrdinalIgnoreCase);

        return parameters.SortBy.Trim().ToLowerInvariant() switch
        {
            "customername" => descending
                ? query.OrderByDescending(customer => customer.CustomerName)
                    .ThenBy(customer => customer.CustomerId)
                : query.OrderBy(customer => customer.CustomerName)
                    .ThenBy(customer => customer.CustomerId),
            "phonenumber" => descending
                ? query.OrderByDescending(customer => customer.PhoneNumber)
                    .ThenBy(customer => customer.CustomerId)
                : query.OrderBy(customer => customer.PhoneNumber)
                    .ThenBy(customer => customer.CustomerId),
            _ => descending
                ? query.OrderByDescending(customer => customer.CreatedAt)
                    .ThenBy(customer => customer.CustomerId)
                : query.OrderBy(customer => customer.CreatedAt)
                    .ThenBy(customer => customer.CustomerId)
        };
    }
}
