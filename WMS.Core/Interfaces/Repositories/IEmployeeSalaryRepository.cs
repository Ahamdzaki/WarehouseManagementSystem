using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface IEmployeeSalaryRepository
{
    Task<List<EmployeeSalary>> GetAllAsync(
        DateOnly? salaryDate = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null);

    Task<EmployeeSalary?> GetByIdAsync(Guid id);

    Task<EmployeeSalary?> GetByEmployeeAndSalaryDateAsync(
        Guid employeeId,
        DateOnly salaryDate);

    Task<List<EmployeeSalary>> GetByEmployeeAsync(
        Guid employeeId,
        DateOnly? salaryDate = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null);

    Task<List<SalaryPayment>> GetPaymentsAsync(Guid employeeSalaryId);

    Task AddAsync(EmployeeSalary salary);

    Task UpdateAsync(EmployeeSalary salary);

    Task AddPaymentAsync(SalaryPayment payment);

    Task SaveChangesAsync();
}
