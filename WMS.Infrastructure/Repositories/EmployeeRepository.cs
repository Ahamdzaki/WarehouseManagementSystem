using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Employee> Items, int TotalCount)> GetPageAsync(
        EmployeeQueryParameters query)
    {
        var filteredQuery = FilteredQuery(query);
        var totalCount = await filteredQuery.CountAsync();
        var items = await ApplySorting(filteredQuery, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<List<EmployeeExportRow>> GetForExportAsync(
        EmployeeQueryParameters query,
        bool currentPageOnly)
    {
        IQueryable<Employee> orderedQuery = ApplySorting(FilteredQuery(query), query);

        if (currentPageOnly)
        {
            orderedQuery = orderedQuery
                .Skip((query.PageNumber - 1) * query.PageSize)
                .Take(query.PageSize);
        }

        return orderedQuery.Select(employee => new EmployeeExportRow
        {
            EmployeeId = employee.EmployeeId,
            FullName = employee.FullName,
            PhoneNumber = employee.PhoneNumber,
            Position = employee.Position,
            IsActive = employee.IsActive,
            CreatedByName = employee.CreatedByUser == null
                ? null
                : employee.CreatedByUser.FullName,
            CreatedAt = employee.CreatedAt
        }).ToListAsync();
    }

    public Task<List<EmployeeExportRow>> GetExportRowsByIdsAsync(
        IReadOnlyCollection<Guid> employeeIds)
    {
        return _context.Employees
            .AsNoTracking()
            .Where(employee => employeeIds.Contains(employee.EmployeeId))
            .OrderBy(employee => employee.FullName)
            .ThenBy(employee => employee.EmployeeId)
            .Select(employee => new EmployeeExportRow
            {
                EmployeeId = employee.EmployeeId,
                FullName = employee.FullName,
                PhoneNumber = employee.PhoneNumber,
                Position = employee.Position,
                IsActive = employee.IsActive,
                CreatedByName = employee.CreatedByUser == null
                    ? null
                    : employee.CreatedByUser.FullName,
                CreatedAt = employee.CreatedAt
            })
            .ToListAsync();
    }

    public Task<Employee?> GetByIdAsync(Guid id)
    {
        return EmployeeQuery(tracking: true)
            .FirstOrDefaultAsync(employee => employee.EmployeeId == id);
    }

    public Task AddAsync(Employee employee)
    {
        return _context.Employees.AddAsync(employee).AsTask();
    }

    public Task UpdateAsync(Employee employee)
    {
        _context.Employees.Update(employee);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Employee employee)
    {
        employee.IsActive = false;
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(Guid id)
    {
        return _context.Employees.AnyAsync(employee => employee.EmployeeId == id);
    }

    public Task<bool> UserExistsAsync(Guid userId)
    {
        return _context.Users.AnyAsync(user => user.Id == userId);
    }

    public Task SaveChangesAsync()
    {
        return _context.SaveChangesAsync();
    }

    private IQueryable<Employee> FilteredQuery(EmployeeQueryParameters query)
    {
        var employees = EmployeeQuery();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            employees = employees.Where(employee =>
                employee.FullName.Contains(search) ||
                (employee.PhoneNumber != null && employee.PhoneNumber.Contains(search)));
        }

        if (query.IsActive.HasValue)
            employees = employees.Where(employee =>
                employee.IsActive == query.IsActive.Value);

        if (query.CreatedByUserId.HasValue)
            employees = employees.Where(employee =>
                employee.CreatedByUserId == query.CreatedByUserId.Value);

        if (query.FromDate.HasValue)
        {
            var start = query.FromDate.Value.Date;
            employees = employees.Where(employee => employee.CreatedAt >= start);
        }

        if (query.ToDate.HasValue)
        {
            var exclusiveEnd = query.ToDate.Value.Date.AddDays(1);
            employees = employees.Where(employee => employee.CreatedAt < exclusiveEnd);
        }

        return employees;
    }

    private IQueryable<Employee> EmployeeQuery(bool tracking = false)
    {
        var query = _context.Employees
            .Include(employee => employee.CreatedByUser);

        return tracking ? query : query.AsNoTracking();
    }

    private static IOrderedQueryable<Employee> ApplySorting(
        IQueryable<Employee> query,
        EmployeeQueryParameters parameters)
    {
        var descending = parameters.SortDirection.Equals(
            "desc", StringComparison.OrdinalIgnoreCase);

        return parameters.SortBy.Trim().ToLowerInvariant() switch
        {
            "fullname" or "employeename" => descending
                ? query.OrderByDescending(employee => employee.FullName)
                    .ThenBy(employee => employee.EmployeeId)
                : query.OrderBy(employee => employee.FullName)
                    .ThenBy(employee => employee.EmployeeId),
            "phonenumber" => descending
                ? query.OrderByDescending(employee => employee.PhoneNumber)
                    .ThenBy(employee => employee.EmployeeId)
                : query.OrderBy(employee => employee.PhoneNumber)
                    .ThenBy(employee => employee.EmployeeId),
            _ => descending
                ? query.OrderByDescending(employee => employee.CreatedAt)
                    .ThenBy(employee => employee.EmployeeId)
                : query.OrderBy(employee => employee.CreatedAt)
                    .ThenBy(employee => employee.EmployeeId)
        };
    }
}
