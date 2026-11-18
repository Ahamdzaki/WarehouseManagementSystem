using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface IEmployeeService
{
    Task<List<EmployeeResponse>> GetAllAsync();

    Task<EmployeeResponse?> GetByIdAsync(Guid id);

    Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request);

    Task<EmployeeResponse?> UpdateAsync(Guid id, UpdateEmployeeRequest request);

    Task<bool> DeleteAsync(Guid id);
}
