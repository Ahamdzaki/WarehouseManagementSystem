using WMS.Core.DTOs;
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface IEmployeeRepository
{
    Task<(List<Employee> Items, int TotalCount)> GetPageAsync(
        EmployeeQueryParameters query);

    Task<List<EmployeeExportRow>> GetForExportAsync(
        EmployeeQueryParameters query,
        bool currentPageOnly);

    Task<List<EmployeeExportRow>> GetExportRowsByIdsAsync(
        IReadOnlyCollection<Guid> employeeIds);

    Task<Employee?> GetByIdAsync(Guid id);
    Task AddAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task DeleteAsync(Employee employee);
    Task<bool> ExistsAsync(Guid id);
    Task<bool> UserExistsAsync(Guid userId);
    Task SaveChangesAsync();
}
