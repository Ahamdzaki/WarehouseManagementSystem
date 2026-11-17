
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services
{
    public class CurrencyService : ICurrencyService
    {
        private readonly ICurrencyRepository _currencyRepository;

        public CurrencyService(ICurrencyRepository currencyRepository)
        {
            _currencyRepository = currencyRepository;
        }

        // Get all currencies
        public async Task<List<Currency>> GetAllAsync()
        {
            return await _currencyRepository.GetAllAsync();
        }

        // Get currency by ID
        public async Task<Currency?> GetByIdAsync(Guid id)
        {
            return await _currencyRepository.GetByIdAsync(id);
        }

        // Create currency
        public async Task<Currency> CreateAsync(Currency currency)
        {
            currency.CurrencyId = Guid.NewGuid();

            await _currencyRepository.AddAsync(currency);
            await _currencyRepository.SaveChangesAsync();

            return currency;
        }

        // Update currency
        public async Task<Currency?> UpdateAsync(Guid id, Currency currency)
        {
            var existingCurrency = await _currencyRepository.GetByIdAsync(id);

            if (existingCurrency == null)
                return null;

            existingCurrency.CurrencyCode = currency.CurrencyCode;
            existingCurrency.CurrencyName = currency.CurrencyName;
            existingCurrency.Symbol = currency.Symbol;
            existingCurrency.IsActive = currency.IsActive;

            await _currencyRepository.SaveChangesAsync();

            return existingCurrency;
        }

        // Deactivate currency
        public async Task<Currency?> DeleteAsync(Guid id)
        {
            var currency = await _currencyRepository.GetByIdAsync(id);

            if (currency == null)
                return null;

            await _currencyRepository.DeleteAsync(currency);
            await _currencyRepository.SaveChangesAsync();

            return currency;
        }
    }
}
