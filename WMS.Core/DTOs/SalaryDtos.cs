using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class GenerateSalaryRequest
{
    [Required]
    public Guid EmployeeId { get; set; }

    [Range(1, 12)]
    public int SalaryMonth { get; set; }

    [Range(2000, 2100)]
    public int SalaryYear { get; set; }
}

public class SalaryPaymentRequest
{
    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal Amount { get; set; }

    public DateTime? PaymentDate { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class SalaryPaymentResponse
{
    public Guid SalaryPaymentId { get; set; }
    public Guid EmployeeSalaryId { get; set; }

    // AFN amount.
    public decimal Amount { get; set; }

    public DateTime PaymentDate { get; set; }
    public string? Reference { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SalaryQueryParameters
{
    public Guid? EmployeeId { get; set; }
    public int? SalaryMonth { get; set; }
    public int? SalaryYear { get; set; }
}

public class SalaryResponse
{
    public Guid EmployeeSalaryId { get; set; }
    public Guid EmployeeId { get; set; }
    public string? EmployeeName { get; set; }

    public int SalaryMonth { get; set; }
    public int SalaryYear { get; set; }

    // Historical AFN salary snapshot.
    public decimal MonthlySalary { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }

    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<SalaryPaymentResponse> Payments { get; set; } = new();
}
