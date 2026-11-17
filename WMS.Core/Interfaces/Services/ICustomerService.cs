using WMS.Core.DTOs;

namespace WMS.Core.Interfaces.Services
{
    public interface ICustomerService
    {
        Task<List<CustomerResponse>> GetAllAsync();
        Task<CustomerResponse?> GetByIdAsync(Guid id);
        Task<CustomerResponse> CreateAsync(CreateCustomerRequest request);
        Task<CustomerResponse?> UpdateAsync(Guid id, UpdateCustomerRequest request);
        Task<bool> DeleteAsync(Guid id);
        Task<bool> ActivateAsync(Guid id);
    }
}