
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Services
{
    public interface ICurrencyService
    {
        Task<List<Currency>> GetAllAsync();

        Task<Currency?> GetByIdAsync(Guid id);

        Task<Currency> CreateAsync(Currency currency);

        Task<Currency?> UpdateAsync(Guid id, Currency currency);

        Task<Currency?> DeleteAsync(Guid id);
    }
}
