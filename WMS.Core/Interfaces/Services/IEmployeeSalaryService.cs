using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services;

public interface IEmployeeSalaryService
{
    Task<SalaryResponse> GenerateAsync(GenerateSalaryRequest request);

    Task<List<SalaryResponse>> GetAllAsync(SalaryQueryParameters? query = null);

    Task<SalaryResponse?> GetByIdAsync(Guid id);

    Task<List<SalaryResponse>> GetByEmployeeAsync(Guid employeeId);

    Task<List<SalaryPaymentResponse>> GetPaymentsAsync(Guid employeeSalaryId);

    Task<SalaryResponse?> AddPaymentAsync(
        Guid employeeSalaryId,
        SalaryPaymentRequest request);
}
