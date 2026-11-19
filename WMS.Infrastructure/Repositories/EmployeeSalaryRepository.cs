using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories;

public class EmployeeSalaryRepository : IEmployeeSalaryRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeSalaryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<EmployeeSalary>> GetAllAsync()
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .AsNoTracking()
            .OrderByDescending(s => s.SalaryYear)
            .ThenByDescending(s => s.SalaryMonth)
            .ToListAsync();
    }

    public async Task<EmployeeSalary?> GetByIdAsync(Guid id)
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.EmployeeSalaryId == id);
    }

    public async Task<EmployeeSalary?> GetByEmployeeMonthAndYearAsync(
        Guid employeeId,
        int salaryMonth,
        int salaryYear)
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s =>
                s.EmployeeId == employeeId &&
                s.SalaryMonth == salaryMonth &&
                s.SalaryYear == salaryYear);
    }

    public async Task<List<EmployeeSalary>> GetByEmployeeAsync(Guid employeeId)
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .AsNoTracking()
            .Where(s => s.EmployeeId == employeeId)
            .OrderByDescending(s => s.SalaryYear)
            .ThenByDescending(s => s.SalaryMonth)
            .ToListAsync();
    }

    public async Task<List<EmployeeSalary>> GetByMonthAndYearAsync(
        int salaryMonth,
        int salaryYear)
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .AsNoTracking()
            .Where(s => s.SalaryMonth == salaryMonth &&
                        s.SalaryYear == salaryYear)
            .OrderBy(s => s.Employee!.FullName)
            .ToListAsync();
    }

    public async Task<List<SalaryPayment>> GetPaymentsAsync(Guid employeeSalaryId)
    {
        return await _context.SalaryPayments
            .AsNoTracking()
            .Where(p => p.EmployeeSalaryId == employeeSalaryId)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(EmployeeSalary salary)
    {
        await _context.EmployeeSalaries.AddAsync(salary);
    }

    public Task UpdateAsync(EmployeeSalary salary)
    {
        _context.EmployeeSalaries.Update(salary);
        return Task.CompletedTask;
    }

    public async Task AddPaymentAsync(SalaryPayment payment)
    {
        await _context.SalaryPayments.AddAsync(payment);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
