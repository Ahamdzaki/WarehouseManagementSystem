using Microsoft.EntityFrameworkCore;
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;
using WMS.Core.Utilities;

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
        ValidateSalaryDate(request.SalaryDate);

        var employee = await _employeeRepository.GetByIdAsync(request.EmployeeId);

        if (employee == null)
            throw new ArgumentException("Employee does not exist.");

        if (!employee.IsActive)
            throw new BusinessRuleException("Only active employees can receive a new salary record.");

        if (employee.MonthlySalary <= 0)
            throw new BusinessRuleException(
                "The employee must have a monthly salary greater than zero AFN before a salary record can be generated.");

        if (employee.MonthlySalary > 9999999999999999.99m)
            throw new BusinessRuleException(
                "The employee monthly salary exceeds the supported decimal(18,2) database range.");

        var existing = await _salaryRepository.GetByEmployeeAndSalaryDateAsync(
            request.EmployeeId,
            request.SalaryDate);

        if (existing != null)
            throw new BusinessRuleException(
                "A salary record already exists for this employee and salary date.");

        var salary = new EmployeeSalary
        {
            EmployeeSalaryId = Guid.NewGuid(),
            EmployeeId = employee.EmployeeId,
            Employee = employee,
            SalaryDate = request.SalaryDate,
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
        catch (DbUpdateException ex) when (
            ex.InnerException?.Message.Contains(
                "IX_EmployeeSalaries_EmployeeId_SalaryDate") == true)
        {
            throw new BusinessRuleException(
                "A salary record already exists for this employee and salary date.");
        }

        salary.Employee = employee;
        return ToResponse(salary);
    }

    public async Task<List<SalaryResponse>> GetAllAsync(SalaryQueryParameters? query = null)
    {
        if (query?.FromDate.HasValue == true &&
            query.ToDate.HasValue &&
            query.FromDate.Value > query.ToDate.Value)
        {
            throw new ArgumentException(
                "The start date cannot be later than the end date.");
        }

        var salaries = query?.EmployeeId.HasValue == true
            ? await _salaryRepository.GetByEmployeeAsync(
                query.EmployeeId.Value,
                query.SalaryDate,
                query.FromDate,
                query.ToDate)
            : await _salaryRepository.GetAllAsync(
                query?.SalaryDate,
                query?.FromDate,
                query?.ToDate);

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

        var paymentDate = (request.PaymentDate ?? KabulClock.Today).Date;
        KabulClock.EnsureNotFuture(paymentDate, "Payment date");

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
            PaymentDate = paymentDate,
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

    private static void ValidateSalaryDate(DateOnly salaryDate)
    {
        if (salaryDate == default)
            throw new ArgumentException("A valid Gregorian salary date is required.");
    }

    private static SalaryResponse ToResponse(EmployeeSalary salary)
    {
        return new SalaryResponse
        {
            EmployeeSalaryId = salary.EmployeeSalaryId,
            EmployeeId = salary.EmployeeId,
            EmployeeName = salary.Employee?.FullName,
            SalaryDate = salary.SalaryDate,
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
