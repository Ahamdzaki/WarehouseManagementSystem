
using WMS.Core.DTOs;
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories
{
    public interface ICustomerRepository
    {
        Task<(List<Customer> Items, int TotalCount)> GetPageAsync(
            CustomerQueryParameters query);

        Task<List<CustomerExportRow>> GetForExportAsync(
            CustomerQueryParameters query,
            bool currentPageOnly);

        Task<List<CustomerExportRow>> GetExportRowsByIdsAsync(
            IReadOnlyCollection<Guid> customerIds);

        Task<Customer?> GetByIdAsync(Guid id);
        Task<bool> UserExistsAsync(Guid userId);
        Task AddAsync(Customer customer);
        Task DeleteAsync(Customer customer);
        Task SaveChangesAsync();
    }
}
