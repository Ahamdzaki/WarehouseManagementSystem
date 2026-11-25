using System.ComponentModel.DataAnnotations;

namespace WMS.Core.DTOs;

public class SupplierQueryParameters
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string SortBy { get; set; } = "CreatedAt";
    public string SortDirection { get; set; } = "desc";
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ExportSelectedSuppliersRequest
{
    [Required, MinLength(1)]
    public List<Guid> SupplierIds { get; set; } = new();
}

public class SupplierExportRow
{
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
