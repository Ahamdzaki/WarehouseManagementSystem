using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class EmployeeSalaryService : IEmployeeSalaryService
{
    private readonly IEmployeeSalaryRepository _salaryRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public EmployeeSalaryService(
        IEmployeeSalaryRepository salaryRepository,
        IEmployeeRepository employeeRepository)
    {
        _salaryRepository = salaryRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<SalaryResponse> GenerateAsync(GenerateSalaryRequest request)
    {
        ValidateMonthAndYear(request.SalaryMonth, request.SalaryYear);

        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId);

        if (employee == null)
            throw new ArgumentException("Employee does not exist.");

        if (!employee.IsActive)
            throw new BusinessRuleException("Only active employees can receive a new salary record.");

        var existing = await _salaryRepository.GetByEmployeeMonthAndYearAsync(
            request.EmployeeId,
            request.SalaryMonth,
            request.SalaryYear);

        if (existing != null)
            throw new BusinessRuleException(
                "A salary record already exists for this employee and month/year.");

        var salary = new EmployeeSalary
        {
            EmployeeSalaryId = Guid.NewGuid(),
            EmployeeId = employee.EmployeeId,
            Employee = employee,
            SalaryMonth = request.SalaryMonth,
            SalaryYear = request.SalaryYear,
            MonthlySalary = Math.Round(
                employee.MonthlySalary,
                2,
                MidpointRounding.AwayFromZero),
            PaidAmount = 0,
            Status = SalaryStatus.Unpaid,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        await _salaryRepository.AddAsync(salary);

        try
        {
            await _salaryRepository.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_EmployeeSalaries_EmployeeId_SalaryMonth_SalaryYear") == true)
        {
            throw new BusinessRuleException(
                "A salary record already exists for this employee and month/year.");
        }

        salary.Employee = employee;
        return ToResponse(salary);
    }

    public async Task<List<SalaryResponse>> GetAllAsync(SalaryQueryParameters? query = null)
    {
        if (query?.EmployeeId.HasValue == true)
        {
            var employeeSalaries = await _salaryRepository.GetByEmployeeAsync(
                query.EmployeeId.Value);

            return employeeSalaries.Select(ToResponse).ToList();
        }

        if (query?.SalaryMonth.HasValue == true && query.SalaryYear.HasValue == true)
        {
            ValidateMonthAndYear(query.SalaryMonth.Value, query.SalaryYear.Value);

            var employeeSalaries = await _salaryRepository.GetByMonthAndYearAsync(
                query.SalaryMonth.Value,
                query.SalaryYear.Value);

            return employeeSalaries.Select(ToResponse).ToList();
        }

        var salaries = await _salaryRepository.GetAllAsync();
        return salaries.Select(ToResponse).ToList();
    }

    public async Task<SalaryResponse?> GetByIdAsync(Guid id)
    {
        var salary = await _salaryRepository.GetByIdAsync(id);
        return salary == null ? null : ToResponse(salary);
    }

    public async Task<List<SalaryResponse>> GetByEmployeeAsync(Guid employeeId)
    {
        var salaries = await _salaryRepository.GetByEmployeeAsync(employeeId);
        return salaries.Select(ToResponse).ToList();
    }

    public async Task<List<SalaryPaymentResponse>> GetPaymentsAsync(Guid employeeSalaryId)
    {
        var exists = await _salaryRepository.GetByIdAsync(employeeSalaryId);

        if (exists == null)
            return new List<SalaryPaymentResponse>();

        var payments = await _salaryRepository.GetPaymentsAsync(employeeSalaryId);
        return payments.Select(ToPaymentResponse).ToList();
    }

    public async Task<SalaryResponse?> AddPaymentAsync(
        Guid employeeSalaryId,
        SalaryPaymentRequest request)
    {
        var salary = await _salaryRepository.GetByIdAsync(employeeSalaryId);

        if (salary == null)
            return null;

        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than zero.");

        var amount = Math.Round(
            request.Amount,
            2,
            MidpointRounding.AwayFromZero);

        if (amount > salary.RemainingAmount)
            throw new ArgumentException(
                $"Payment is larger than the remaining salary amount ({salary.RemainingAmount:0.00} AFN).");

        var payment = new SalaryPayment
        {
            SalaryPaymentId = Guid.NewGuid(),
            EmployeeSalaryId = salary.EmployeeSalaryId,
            EmployeeSalary = salary,
            Amount = amount,
            PaymentDate = (request.PaymentDate ?? DateTime.UtcNow).Date,
            Reference = request.Reference?.Trim(),
            Note = request.Note?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        salary.PaidAmount = Math.Round(
            salary.PaidAmount + amount,
            2,
            MidpointRounding.AwayFromZero);
        salary.Status = salary.PaidAmount == 0
            ? SalaryStatus.Unpaid
            : salary.PaidAmount < salary.MonthlySalary
                ? SalaryStatus.PartiallyPaid
                : SalaryStatus.Paid;
        salary.UpdatedAt = DateTime.UtcNow;

        await _salaryRepository.AddPaymentAsync(payment);

        try
        {
            await _salaryRepository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(
                "This salary was changed by another payment request. " +
                "Reload it and try again.");
        }

        salary.Payments.Add(payment);
        return ToResponse(salary);
    }

    private static void ValidateMonthAndYear(int month, int year)
    {
        if (month < 1 || month > 12)
            throw new ArgumentException("Salary month must be between 1 and 12.");

        if (year < 2000 || year > 2100)
            throw new ArgumentException("Salary year must be between 2000 and 2100.");
    }

    private static SalaryResponse ToResponse(EmployeeSalary salary)
    {
        return new SalaryResponse
        {
            EmployeeSalaryId = salary.EmployeeSalaryId,
            EmployeeId = salary.EmployeeId,
            EmployeeName = salary.Employee?.FullName,
            SalaryMonth = salary.SalaryMonth,
            SalaryYear = salary.SalaryYear,
            MonthlySalary = salary.MonthlySalary,
            PaidAmount = salary.PaidAmount,
            RemainingAmount = salary.MonthlySalary - salary.PaidAmount,
            Status = salary.Status.ToString(),
            CreatedAt = salary.CreatedAt,
            UpdatedAt = salary.UpdatedAt,
            Payments = salary.Payments
                .OrderByDescending(p => p.PaymentDate)
                .ThenByDescending(p => p.CreatedAt)
                .Select(ToPaymentResponse)
                .ToList()
        };
    }

    private static SalaryPaymentResponse ToPaymentResponse(SalaryPayment payment)
    {
        return new SalaryPaymentResponse
        {
            SalaryPaymentId = payment.SalaryPaymentId,
            EmployeeSalaryId = payment.EmployeeSalaryId,
            Amount = payment.Amount,
            PaymentDate = payment.PaymentDate,
            Reference = payment.Reference,
            Note = payment.Note,
            CreatedAt = payment.CreatedAt
        };
    }
}
