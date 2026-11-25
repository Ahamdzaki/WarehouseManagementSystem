using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class EmployeeQueryParameters
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string SortBy { get; set; } = "CreatedAt";
    public string SortDirection { get; set; } = "desc";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ExportSelectedEmployeesRequest
{
    [Required, MinLength(1)]
    public List<Guid> EmployeeIds { get; set; } = new();
}

public class EmployeeExportRow
{
    public Guid EmployeeId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Position { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
}
