
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Services
{
    public interface ICategoryService
    {
        Task<List<Category>> GetAllAsync();

        Task<Category?> GetByIdAsync(Guid id);

        Task<Category> CreateAsync(Category category);

        Task<Category?> UpdateAsync(Guid id, Category category);

        Task<Category?> DeleteAsync(Guid id);
    }
}
