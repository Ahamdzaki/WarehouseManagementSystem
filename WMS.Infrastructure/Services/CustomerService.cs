using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private static readonly int[] SupportedPageSizes = [20, 50, 100];
    private static readonly string[] SupportedSortFields =
        ["CustomerName", "PhoneNumber", "CreatedAt"];

    private readonly ICustomerRepository _customerRepository;

    public CustomerService(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<PagedResponse<CustomerResponse>> GetAllAsync(
        CustomerQueryParameters query)
    {
        await ValidateQueryAsync(query, validatePagination: true);

        var (customers, totalCount) = await _customerRepository.GetPageAsync(query);
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<CustomerResponse>
        {
            Items = customers.Select(ToResponse).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = query.PageNumber > 1,
            HasNextPage = query.PageNumber < totalPages
        };
    }

    public async Task<CustomerResponse?> GetByIdAsync(Guid id)
    {
        var customer = await _customerRepository.GetByIdAsync(id);
        return customer == null ? null : ToResponse(customer);
    }

    public async Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        Guid createdByUserId)
    {
        if (createdByUserId == Guid.Empty ||
            !await _customerRepository.UserExistsAsync(createdByUserId))
        {
            throw new ArgumentException(
                "The authenticated user could not be verified.");
        }

        var customer = new Customer
        {
            CustomerName = request.CustomerName.Trim(),
            Address = request.Address,
            PhoneNumber = request.PhoneNumber,
            IsActive = true,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };

        await _customerRepository.AddAsync(customer);
        await _customerRepository.SaveChangesAsync();

        var savedCustomer = await _customerRepository.GetByIdAsync(customer.CustomerId);
        return ToResponse(savedCustomer ?? customer);
    }

    public async Task<CustomerResponse?> UpdateAsync(
        Guid id,
        UpdateCustomerRequest request)
    {
        var customer = await _customerRepository.GetByIdAsync(id);

        if (customer == null)
            return null;

        customer.CustomerName = request.CustomerName.Trim();
        customer.Address = request.Address;
        customer.PhoneNumber = request.PhoneNumber;
        customer.IsActive = request.IsActive;
        customer.UpdatedAt = DateTime.UtcNow;

        await _customerRepository.SaveChangesAsync();
        return ToResponse(customer);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var customer = await _customerRepository.GetByIdAsync(id);

        if (customer == null)
            return false;

        await _customerRepository.DeleteAsync(customer);
        customer.UpdatedAt = DateTime.UtcNow;
        await _customerRepository.SaveChangesAsync();
        return true;
    }

    public async Task<byte[]> ExportSelectedAsync(
        IReadOnlyCollection<Guid> customerIds)
    {
        if (customerIds == null || customerIds.Count == 0 ||
            customerIds.Any(id => id == Guid.Empty))
        {
            throw new ArgumentException(
                "Select at least one valid customer to export.");
        }

        var distinctIds = customerIds.Distinct().ToArray();
        var customers = await _customerRepository.GetExportRowsByIdsAsync(distinctIds);

        if (customers.Count != distinctIds.Length)
            throw new ArgumentException(
                "One or more selected customers do not exist.");

        return CreateExcelFile(customers);
    }

    public async Task<byte[]> ExportCurrentPageAsync(
        CustomerQueryParameters query)
    {
        await ValidateQueryAsync(query, validatePagination: true);
        var customers = await _customerRepository.GetForExportAsync(
            query,
            currentPageOnly: true);
        return CreateExcelFile(customers);
    }

    public async Task<byte[]> ExportAllAsync(CustomerQueryParameters query)
    {
        await ValidateQueryAsync(query, validatePagination: false);
        var customers = await _customerRepository.GetForExportAsync(
            query,
            currentPageOnly: false);
        return CreateExcelFile(customers);
    }

    private async Task ValidateQueryAsync(
        CustomerQueryParameters query,
        bool validatePagination)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue &&
            query.FromDate.Value.Date > query.ToDate.Value.Date)
        {
            throw new ArgumentException(
                "The start date cannot be later than the end date.");
        }

        if (string.IsNullOrWhiteSpace(query.SortBy) ||
            !SupportedSortFields.Contains(
                query.SortBy,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "SortBy must be CustomerName, PhoneNumber, or CreatedAt.");
        }

        if (string.IsNullOrWhiteSpace(query.SortDirection) ||
            (!query.SortDirection.Equals("asc", StringComparison.OrdinalIgnoreCase) &&
             !query.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException(
                "SortDirection must be asc or desc.");
        }

        if (validatePagination)
        {
            if (query.PageNumber < 1)
                throw new ArgumentException("PageNumber must be greater than zero.");

            if ((long)(query.PageNumber - 1) * query.PageSize > int.MaxValue)
                throw new ArgumentException("PageNumber is too large.");

            if (!SupportedPageSizes.Contains(query.PageSize))
                throw new ArgumentException(
                    "PageSize must be 20, 50, or 100.");
        }

        if (query.CreatedByUserId.HasValue &&
            !await _customerRepository.UserExistsAsync(query.CreatedByUserId.Value))
        {
            throw new ArgumentException(
                "CreatedByUserId does not identify an existing user.");
        }
    }

    private static byte[] CreateExcelFile(IReadOnlyCollection<CustomerExportRow> customers)
    {
        var headers = new[]
        {
            "CustomerName", "PhoneNumber", "IsActive", "CreatedByName", "CreatedAt"
        };
        var rows = customers.Select(customer => (IReadOnlyList<object?>)[
            customer.CustomerName,
            customer.PhoneNumber,
            customer.IsActive ? "Active" : "Inactive",
            customer.CreatedByName,
            customer.CreatedAt
        ]);

        return ExcelExportBuilder.Create(
            "Customers", headers, rows, dateColumns: [5]);
    }

    private static CustomerResponse ToResponse(Customer customer) => new()
    {
        CustomerId = customer.CustomerId,
        CustomerName = customer.CustomerName,
        Address = customer.Address,
        PhoneNumber = customer.PhoneNumber,
        IsActive = customer.IsActive,
        CreatedByUserId = customer.CreatedByUserId,
        CreatedByName = customer.CreatedByUser?.FullName,
        CreatedAt = customer.CreatedAt,
        UpdatedAt = customer.UpdatedAt
    };
}
