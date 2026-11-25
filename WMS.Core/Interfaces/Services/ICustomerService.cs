using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services
{
    public interface ICustomerService
    {
        Task<PagedResponse<CustomerResponse>> GetAllAsync(
            CustomerQueryParameters query);
        Task<CustomerResponse?> GetByIdAsync(Guid id);
        Task<CustomerResponse> CreateAsync(
            CreateCustomerRequest request,
            Guid createdByUserId);
        Task<CustomerResponse?> UpdateAsync(Guid id, UpdateCustomerRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<byte[]> ExportSelectedAsync(IReadOnlyCollection<Guid> customerIds);
        Task<byte[]> ExportCurrentPageAsync(CustomerQueryParameters query);
        Task<byte[]> ExportAllAsync(CustomerQueryParameters query);
    }
}