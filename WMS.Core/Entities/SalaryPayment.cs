using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class SalaryPayment
{
    public Guid SalaryPaymentId { get; set; }

    public Guid EmployeeSalaryId { get; set; }
    public EmployeeSalary? EmployeeSalary { get; set; }

    // Payment amount in AFN.
    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }
}
