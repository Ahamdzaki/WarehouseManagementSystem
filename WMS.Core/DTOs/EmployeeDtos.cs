using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class CreateEmployeeRequest
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [Required, MaxLength(100)]
    public string Position { get; set; } = string.Empty;

    public DateTime HireDate { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal MonthlySalary { get; set; }
}

public class UpdateEmployeeRequest
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [Required, MaxLength(100)]
    public string Position { get; set; } = string.Empty;

    public DateTime HireDate { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal MonthlySalary { get; set; }

    public bool IsActive { get; set; }
}

public class EmployeeResponse
{
    public Guid EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string Position { get; set; } = string.Empty;
    public DateTime HireDate { get; set; }

    // This amount is always in Afghan Afghani (AFN / ؋).
    public decimal MonthlySalary { get; set; }

    public bool IsActive { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
