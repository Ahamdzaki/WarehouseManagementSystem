using Microsoft.EntityFrameworkCore;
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

    // Get all employees, including inactive employees.
    public async Task<List<Employee>> GetAllAsync()
    {
        return await _context.Employees
            .AsNoTracking()
            .OrderBy(e => e.FullName)
            .ToListAsync();
    }

    // Get one employee by ID.
    public async Task<Employee?> GetByIdAsync(Guid id)
    {
        return await _context.Employees.FindAsync(id);
    }

    // Add a new employee.
    public async Task AddAsync(Employee employee)
    {
        await _context.Employees.AddAsync(employee);
    }

    // Update a tracked employee.
    public Task UpdateAsync(Employee employee)
    {
        _context.Employees.Update(employee);
        return Task.CompletedTask;
    }

    // Deactivate employee instead of permanently deleting the record.
    public Task DeleteAsync(Employee employee)
    {
        employee.IsActive = false;
        return Task.CompletedTask;
    }

    // Check whether an employee exists.
    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _context.Employees
            .AnyAsync(e => e.EmployeeId == id);
    }

    // Save changes to the database.
    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
