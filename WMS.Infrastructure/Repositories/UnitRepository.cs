
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories
{
    public class UnitRepository : IUnitRepository
    {
        private readonly ApplicationDbContext _context;

        public UnitRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all units
        public async Task<List<Unit>> GetAllAsync()
        {
            return await _context.Units.ToListAsync();
        }

        // Get unit by ID
        public async Task<Unit?> GetByIdAsync(Guid id)
        {
            return await _context.Units.FindAsync(id);
        }

        // Add unit
        public async Task AddAsync(Unit unit)
        {
            await _context.Units.AddAsync(unit);
        }

        // Delete unit
        public Task DeleteAsync(Unit unit)
        {
            _context.Units.Remove(unit);

            return Task.CompletedTask;
        }

        // Save changes
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
