using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface IEmployeeRepository
{
    Task<List<Employee>> GetAllAsync();

    Task<Employee?> GetByIdAsync(Guid id);

    Task AddAsync(Employee employee);

    Task UpdateAsync(Employee employee);

    Task DeleteAsync(Employee employee);

    Task<bool> ExistsAsync(Guid id);

    Task SaveChangesAsync();
}
