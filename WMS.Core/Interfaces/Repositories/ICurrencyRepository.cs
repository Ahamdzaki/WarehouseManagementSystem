
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories
{
    public interface ICurrencyRepository
    {
        Task<List<Currency>> GetAllAsync();

        Task<Currency?> GetByIdAsync(Guid id);

        Task AddAsync(Currency currency);

        Task DeleteAsync(Currency currency);

        Task SaveChangesAsync();
    }
}
