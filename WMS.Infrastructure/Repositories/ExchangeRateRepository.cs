using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories
{
    public class ExchangeRateRepository : IExchangeRateRepository
    {
        private readonly ApplicationDbContext _context;

        public ExchangeRateRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ExchangeRate>> GetAllAsync()
        {
            return await _context.ExchangeRates
                .OrderByDescending(e => e.EffectiveDate)
                .ToListAsync();
        }

        public async Task<ExchangeRate?> GetByIdAsync(Guid id)
        {
            return await _context.ExchangeRates.FindAsync(id);
        }

        // The USD rate for a business date: the latest one effective on or before
        // it. A date older than every recorded rate uses the earliest recorded
        // one, so past invoices and payments can still be entered; the rate's
        // own date is stored with them.
        public async Task<ExchangeRate?> GetUsdRateForDateAsync(DateTime effectiveDate)
        {
            var date = effectiveDate.Date;

            return await UsableUsdRates()
                    .Where(r => r.EffectiveDate <= date)
                    .OrderByDescending(r => r.EffectiveDate)
                    .ThenByDescending(r => r.CreatedAt)
                    .FirstOrDefaultAsync()
                ?? await UsableUsdRates()
                    .OrderBy(r => r.EffectiveDate)
                    .ThenByDescending(r => r.CreatedAt)
                    .FirstOrDefaultAsync();
        }

        // Positive rates of the active USD currency.
        private IQueryable<ExchangeRate> UsableUsdRates() =>
            _context.ExchangeRates.Where(r =>
                r.Rate > 0 &&
                _context.Currencies.Any(c =>
                    c.CurrencyId == r.CurrencyId &&
                    c.CurrencyCode == "USD" &&
                    c.IsActive));

        public async Task AddAsync(ExchangeRate exchangeRate)
        {
            await _context.ExchangeRates.AddAsync(exchangeRate);
        }

        public Task DeleteAsync(ExchangeRate exchangeRate)
        {
            _context.ExchangeRates.Remove(exchangeRate);
            return Task.CompletedTask;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}