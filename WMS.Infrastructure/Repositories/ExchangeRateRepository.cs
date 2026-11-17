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

        // Find the latest USD rate that was effective on or before the invoice date.
        public async Task<ExchangeRate?> GetUsdRateForDateAsync(DateTime effectiveDate)
        {
            var date = effectiveDate.Date;

            return await _context.ExchangeRates
                .Where(r => r.EffectiveDate <= date)
                .Join(
                    _context.Currencies,
                    r => r.CurrencyId,
                    c => c.CurrencyId,
                    (r, c) => new { Rate = r, CurrencyCode = c.CurrencyCode })
                .Where(x => x.CurrencyCode == "USD" &&
                            _context.Currencies
                                .Where(c => c.CurrencyId == x.Rate.CurrencyId)
                                .Select(c => c.IsActive)
                                .FirstOrDefault() &&
                            x.Rate.Rate > 0)
                .OrderByDescending(x => x.Rate.EffectiveDate)
                .ThenByDescending(x => x.Rate.CreatedAt)
                .Select(x => x.Rate)
                .FirstOrDefaultAsync();
        }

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