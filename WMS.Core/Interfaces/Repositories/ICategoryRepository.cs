
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories
{
    public interface ICategoryRepository
    {
        Task<List<Category>> GetAllAsync();

        Task<Category?> GetByIdAsync(Guid id);

        Task AddAsync(Category category);

        Task DeleteAsync(Category category);

        Task SaveChangesAsync();
    }
}
