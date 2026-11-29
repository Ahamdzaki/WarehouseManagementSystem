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

    public async Task<List<EmployeeSalary>> GetAllAsync(
        DateOnly? salaryDate = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        var query = _context.EmployeeSalaries.AsQueryable();
        query = ApplyDateFilters(query, salaryDate, fromDate, toDate);

        return await query
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .AsNoTracking()
            .OrderByDescending(s => s.SalaryDate)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync();
    }

    public async Task<EmployeeSalary?> GetByIdAsync(Guid id)
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s => s.EmployeeSalaryId == id);
    }

    public async Task<EmployeeSalary?> GetByEmployeeAndSalaryDateAsync(
        Guid employeeId,
        DateOnly salaryDate)
    {
        return await _context.EmployeeSalaries
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .FirstOrDefaultAsync(s =>
                s.EmployeeId == employeeId &&
                s.SalaryDate == salaryDate);
    }

    public async Task<List<EmployeeSalary>> GetByEmployeeAsync(
        Guid employeeId,
        DateOnly? salaryDate = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null)
    {
        var query = _context.EmployeeSalaries
            .Where(s => s.EmployeeId == employeeId);
        query = ApplyDateFilters(query, salaryDate, fromDate, toDate);

        return await query
            .Include(s => s.Employee)
            .Include(s => s.Payments)
            .AsNoTracking()
            .OrderByDescending(s => s.SalaryDate)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync();
    }

    private static IQueryable<EmployeeSalary> ApplyDateFilters(
        IQueryable<EmployeeSalary> query,
        DateOnly? salaryDate,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        if (salaryDate.HasValue)
            query = query.Where(salary => salary.SalaryDate == salaryDate.Value);
        if (fromDate.HasValue)
            query = query.Where(salary => salary.SalaryDate >= fromDate.Value);
        if (toDate.HasValue)
            query = query.Where(salary => salary.SalaryDate <= toDate.Value);

        return query;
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
