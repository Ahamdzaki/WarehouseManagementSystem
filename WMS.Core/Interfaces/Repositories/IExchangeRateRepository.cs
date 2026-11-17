using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories
{
    public interface IExchangeRateRepository
    {
        Task<List<ExchangeRate>> GetAllAsync();
        Task<ExchangeRate?> GetByIdAsync(Guid id);
        Task<ExchangeRate?> GetUsdRateForDateAsync(DateTime effectiveDate);
        Task AddAsync(ExchangeRate exchangeRate);
        Task DeleteAsync(ExchangeRate exchangeRate);
        Task SaveChangesAsync();
    }
}