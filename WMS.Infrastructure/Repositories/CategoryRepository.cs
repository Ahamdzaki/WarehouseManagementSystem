
using Microsoft.EntityFrameworkCore;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Infrastructure.DatabaseContext;

namespace WMS.Infrastructure.Repositories
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly ApplicationDbContext _context;

        public CategoryRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all categories
        public async Task<List<Category>> GetAllAsync()
        {
            return await _context.Categories.ToListAsync();
        }

        // Get category by ID
        public async Task<Category?> GetByIdAsync(Guid id)
        {
            return await _context.Categories.FindAsync(id);
        }

        // Add category
        public async Task AddAsync(Category category)
        {
            await _context.Categories.AddAsync(category);
        }

        // Delete category
        public Task DeleteAsync(Category category)
        {
            _context.Categories.Remove(category);

            return Task.CompletedTask;
        }

        // Save changes
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
