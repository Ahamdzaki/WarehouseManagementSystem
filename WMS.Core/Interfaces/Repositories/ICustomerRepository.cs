
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories
{
    public interface ICustomerRepository
    {
        Task<List<Customer>> GetAllAsync();

        Task<Customer?> GetByIdAsync(Guid id);

        Task AddAsync(Customer customer);

        Task DeleteAsync(Customer customer);

        Task SaveChangesAsync();
    }
}
