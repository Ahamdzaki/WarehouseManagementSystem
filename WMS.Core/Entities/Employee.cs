using System.ComponentModel.DataAnnotations;

namespace WMS.Core.Entities;

public class Employee
{
    public Guid EmployeeId { get; set; }

    [Required, MaxLength(200)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [Required, MaxLength(100)]
    public string Position { get; set; } = string.Empty;

    public DateTime HireDate { get; set; }

    // Monthly salary is always stored in Afghan Afghani (AFN).
    public decimal MonthlySalary { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
