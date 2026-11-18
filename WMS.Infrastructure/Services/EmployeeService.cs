using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;

    public EmployeeService(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<List<EmployeeResponse>> GetAllAsync()
    {
        var employees = await _employeeRepository.GetAllAsync();
        return employees.Select(ToResponse).ToList();
    }

    public async Task<EmployeeResponse?> GetByIdAsync(Guid id)
    {
        var employee = await _employeeRepository.GetByIdAsync(id);
        return employee == null ? null : ToResponse(employee);
    }

    public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request)
    {
        ValidateCreateRequest(request);

        var employee = new Employee
        {
            EmployeeId = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            Address = request.Address?.Trim(),
            Position = request.Position.Trim(),
            HireDate = request.HireDate.Date,
            MonthlySalary = Math.Round(
                request.MonthlySalary,
                2,
                MidpointRounding.AwayFromZero),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        await _employeeRepository.AddAsync(employee);
        await _employeeRepository.SaveChangesAsync();

        return ToResponse(employee);
    }

    public async Task<EmployeeResponse?> UpdateAsync(
        Guid id,
        UpdateEmployeeRequest request)
    {
        var employee = await _employeeRepository.GetByIdAsync(id);

        if (employee == null)
            return null;

        ValidateUpdateRequest(request);

        employee.FullName = request.FullName.Trim();
        employee.PhoneNumber = request.PhoneNumber?.Trim();
        employee.Address = request.Address?.Trim();
        employee.Position = request.Position.Trim();
        employee.HireDate = request.HireDate.Date;
        employee.MonthlySalary = Math.Round(
            request.MonthlySalary,
            2,
            MidpointRounding.AwayFromZero);
        employee.IsActive = request.IsActive;
        employee.UpdatedAt = DateTime.UtcNow;

        await _employeeRepository.UpdateAsync(employee);
        await _employeeRepository.SaveChangesAsync();

        return ToResponse(employee);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var employee = await _employeeRepository.GetByIdAsync(id);

        if (employee == null)
            return false;

        await _employeeRepository.DeleteAsync(employee);
        employee.UpdatedAt = DateTime.UtcNow;
        await _employeeRepository.SaveChangesAsync();

        return true;
    }

    private static void ValidateCreateRequest(CreateEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("Full name is required.");

        if (string.IsNullOrWhiteSpace(request.Position))
            throw new ArgumentException("Position is required.");

        if (request.HireDate == default)
            throw new ArgumentException("Hire date is required.");

        if (request.MonthlySalary < 0)
            throw new ArgumentException(
                "Monthly salary cannot be negative. Salary is recorded in AFN.");
    }

    private static void ValidateUpdateRequest(UpdateEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("Full name is required.");

        if (string.IsNullOrWhiteSpace(request.Position))
            throw new ArgumentException("Position is required.");

        if (request.HireDate == default)
            throw new ArgumentException("Hire date is required.");

        if (request.MonthlySalary < 0)
            throw new ArgumentException(
                "Monthly salary cannot be negative. Salary is recorded in AFN.");
    }

    private static EmployeeResponse ToResponse(Employee employee)
    {
        return new EmployeeResponse
        {
            EmployeeId = employee.EmployeeId,
            FullName = employee.FullName,
            PhoneNumber = employee.PhoneNumber,
            Address = employee.Address,
            Position = employee.Position,
            HireDate = employee.HireDate,
            MonthlySalary = employee.MonthlySalary,
            IsActive = employee.IsActive,
            CreatedAt = employee.CreatedAt,
            UpdatedAt = employee.UpdatedAt
        };
    }
}
