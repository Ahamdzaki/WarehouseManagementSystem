using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories;

public interface IEmployeeSalaryRepository
{
    Task<List<EmployeeSalary>> GetAllAsync();

    Task<EmployeeSalary?> GetByIdAsync(Guid id);

    Task<EmployeeSalary?> GetByEmployeeMonthAndYearAsync(
        Guid employeeId,
        int salaryMonth,
        int salaryYear);

    Task<List<EmployeeSalary>> GetByEmployeeAsync(Guid employeeId);

    Task<List<EmployeeSalary>> GetByMonthAndYearAsync(
        int salaryMonth,
        int salaryYear);

    Task<List<SalaryPayment>> GetPaymentsAsync(Guid employeeSalaryId);

    Task AddAsync(EmployeeSalary salary);

    Task UpdateAsync(EmployeeSalary salary);

    Task AddPaymentAsync(SalaryPayment payment);

    Task SaveChangesAsync();
}
