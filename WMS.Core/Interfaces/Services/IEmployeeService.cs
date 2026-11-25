using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface IEmployeeService
{
    Task<PagedResponse<EmployeeResponse>> GetAllAsync(
        EmployeeQueryParameters query);

    Task<EmployeeResponse?> GetByIdAsync(Guid id);
    Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        Guid createdByUserId);
    Task<EmployeeResponse?> UpdateAsync(Guid id, UpdateEmployeeRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<byte[]> ExportSelectedAsync(IReadOnlyCollection<Guid> employeeIds);
    Task<byte[]> ExportCurrentPageAsync(EmployeeQueryParameters query);
    Task<byte[]> ExportAllAsync(EmployeeQueryParameters query);
}
