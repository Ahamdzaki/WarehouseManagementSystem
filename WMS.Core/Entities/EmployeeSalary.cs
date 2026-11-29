using System.ComponentModel.DataAnnotations;
using WMS.Core.Enums;

namespace WMS.Core.Entities;

public class EmployeeSalary
{
    public Guid EmployeeSalaryId { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    // Nullable only for existing records awaiting an approved historical date.
    public DateOnly? SalaryDate { get; set; }

    // Salary snapshot in AFN. It does not change after this record is generated.
    public decimal MonthlySalary { get; set; }

    public decimal PaidAmount { get; set; }

    // Calculated property; it is not stored separately in the database.
    public decimal RemainingAmount => MonthlySalary - PaidAmount;

    public SalaryStatus Status { get; set; } = SalaryStatus.Unpaid;

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Protects two simultaneous payment requests from overpaying.
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public List<SalaryPayment> Payments { get; set; } = new();
}
