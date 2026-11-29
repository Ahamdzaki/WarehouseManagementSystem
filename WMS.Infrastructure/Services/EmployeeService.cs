using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private static readonly int[] SupportedPageSizes = [20, 50, 100];
    private static readonly string[] SupportedSortFields =
        ["FullName", "EmployeeName", "PhoneNumber", "CreatedAt"];

    private readonly IEmployeeRepository _employeeRepository;

    public EmployeeService(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<PagedResponse<EmployeeResponse>> GetAllAsync(
        EmployeeQueryParameters query)
    {
        await ValidateQueryAsync(query, validatePagination: true);

        var (employees, totalCount) = await _employeeRepository.GetPageAsync(query);
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<EmployeeResponse>
        {
            Items = employees.Select(ToResponse).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = query.PageNumber > 1,
            HasNextPage = query.PageNumber < totalPages
        };
    }

    public async Task<EmployeeResponse?> GetByIdAsync(Guid id)
    {
        var employee = await _employeeRepository.GetByIdAsync(id);
        return employee == null ? null : ToResponse(employee);
    }

    public async Task<EmployeeResponse> CreateAsync(
        CreateEmployeeRequest request,
        Guid createdByUserId)
    {
        ValidateCreateRequest(request);

        if (createdByUserId == Guid.Empty ||
            !await _employeeRepository.UserExistsAsync(createdByUserId))
        {
            throw new ArgumentException(
                "The authenticated user could not be verified.");
        }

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
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        await _employeeRepository.AddAsync(employee);
        await _employeeRepository.SaveChangesAsync();

        var savedEmployee = await _employeeRepository.GetByIdAsync(employee.EmployeeId);
        return ToResponse(savedEmployee ?? employee);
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

    public async Task<byte[]> ExportSelectedAsync(
        IReadOnlyCollection<Guid> employeeIds)
    {
        if (employeeIds == null || employeeIds.Count == 0 ||
            employeeIds.Any(id => id == Guid.Empty))
        {
            throw new ArgumentException(
                "Select at least one valid employee to export.");
        }

        var distinctIds = employeeIds.Distinct().ToArray();
        var employees = await _employeeRepository.GetExportRowsByIdsAsync(distinctIds);

        if (employees.Count != distinctIds.Length)
            throw new ArgumentException(
                "One or more selected employees do not exist.");

        return CreateExcelFile(employees);
    }

    public async Task<byte[]> ExportCurrentPageAsync(
        EmployeeQueryParameters query)
    {
        await ValidateQueryAsync(query, validatePagination: true);
        var employees = await _employeeRepository.GetForExportAsync(
            query,
            currentPageOnly: true);
        return CreateExcelFile(employees);
    }

    public async Task<byte[]> ExportAllAsync(EmployeeQueryParameters query)
    {
        await ValidateQueryAsync(query, validatePagination: false);
        var employees = await _employeeRepository.GetForExportAsync(
            query,
            currentPageOnly: false);
        return CreateExcelFile(employees);
    }

    private async Task ValidateQueryAsync(
        EmployeeQueryParameters query,
        bool validatePagination)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue &&
            query.FromDate.Value.Date > query.ToDate.Value.Date)
        {
            throw new ArgumentException(
                "The start date cannot be later than the end date.");
        }

        if (string.IsNullOrWhiteSpace(query.SortBy) ||
            !SupportedSortFields.Contains(query.SortBy, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "SortBy must be FullName, PhoneNumber, or CreatedAt.");
        }

        if (string.IsNullOrWhiteSpace(query.SortDirection) ||
            (!query.SortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase) &&
             !query.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("SortDirection must be asc or desc.");
        }

        if (validatePagination)
        {
            if (query.PageNumber < 1)
                throw new ArgumentException("PageNumber must be greater than zero.");

            if ((long)(query.PageNumber - 1) * query.PageSize > int.MaxValue)
                throw new ArgumentException("PageNumber is too large.");

            if (!SupportedPageSizes.Contains(query.PageSize))
                throw new ArgumentException("PageSize must be 20, 50, or 100.");
        }

        if (query.CreatedByUserId.HasValue &&
            !await _employeeRepository.UserExistsAsync(query.CreatedByUserId.Value))
        {
            throw new ArgumentException(
                "CreatedByUserId does not identify an existing user.");
        }
    }

    private static void ValidateCreateRequest(CreateEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("Full name is required.");
        if (string.IsNullOrWhiteSpace(request.Position))
            throw new ArgumentException("Position is required.");
        if (request.HireDate == default)
            throw new ArgumentException("Hire date is required.");
        if (request.MonthlySalary <= 0)
            throw new ArgumentException(
                "Monthly salary must be greater than zero AFN.");
        if (request.MonthlySalary > 9999999999999999.99m)
            throw new ArgumentException(
                "Monthly salary exceeds the supported decimal(18,2) database range.");
    }

    private static void ValidateUpdateRequest(UpdateEmployeeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            throw new ArgumentException("Full name is required.");
        if (string.IsNullOrWhiteSpace(request.Position))
            throw new ArgumentException("Position is required.");
        if (request.HireDate == default)
            throw new ArgumentException("Hire date is required.");
        if (request.MonthlySalary <= 0)
            throw new ArgumentException(
                "Monthly salary must be greater than zero AFN.");
        if (request.MonthlySalary > 9999999999999999.99m)
            throw new ArgumentException(
                "Monthly salary exceeds the supported decimal(18,2) database range.");
    }

    private static byte[] CreateExcelFile(IReadOnlyCollection<EmployeeExportRow> employees)
    {
        var headers = new[]
        {
            "EmployeeId", "EmployeeName", "PhoneNumber", "Position",
            "IsActive", "CreatedByName", "CreatedAt"
        };
        var rows = employees.Select(employee => (IReadOnlyList<object?>)[
            employee.EmployeeId,
            employee.FullName,
            employee.PhoneNumber,
            employee.Position,
            employee.IsActive ? "Active" : "Inactive",
            employee.CreatedByName,
            employee.CreatedAt
        ]);

        return ExcelExportBuilder.Create(
            "Employees", headers, rows, dateColumns: [7]);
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
            CreatedByUserId = employee.CreatedByUserId,
            CreatedByName = employee.CreatedByUser?.FullName,
            CreatedAt = employee.CreatedAt,
            UpdatedAt = employee.UpdatedAt
        };
    }
}
