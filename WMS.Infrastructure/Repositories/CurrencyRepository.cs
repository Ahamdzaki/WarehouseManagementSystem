
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories
{
    public class CurrencyRepository : ICurrencyRepository
    {
        private readonly ApplicationDbContext _context;

        public CurrencyRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all currencies
        public async Task<List<Currency>> GetAllAsync()
        {
            return await _context.Currencies.ToListAsync();
        }

        // Get currency by ID
        public async Task<Currency?> GetByIdAsync(Guid id)
        {
            return await _context.Currencies.FindAsync(id);
        }

        // Add currency
        public async Task AddAsync(Currency currency)
        {
            await _context.Currencies.AddAsync(currency);
        }

        // Deactivate currency
        public Task DeleteAsync(Currency currency)
        {
            currency.IsActive = false;

            return Task.CompletedTask;
        }

        // Save changes
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
