
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryService(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        // Get all categories
        public async Task<List<Category>> GetAllAsync()
        {
            return await _categoryRepository.GetAllAsync();
        }

        // Get category by ID
        public async Task<Category?> GetByIdAsync(Guid id)
        {
            return await _categoryRepository.GetByIdAsync(id);
        }

        // Create category
        public async Task<Category> CreateAsync(Category category)
        {
            category.CategoryId = Guid.NewGuid();

            await _categoryRepository.AddAsync(category);
            await _categoryRepository.SaveChangesAsync();

            return category;
        }

        // Update category
        public async Task<Category?> UpdateAsync(Guid id, Category category)
        {
            var existingCategory = await _categoryRepository.GetByIdAsync(id);

            if (existingCategory == null)
                return null;

            existingCategory.CategoryName = category.CategoryName;
            existingCategory.Description = category.Description;

            await _categoryRepository.SaveChangesAsync();

            return existingCategory;
        }

        // Delete category
        public async Task<Category?> DeleteAsync(Guid id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);

            if (category == null)
                return null;

            await _categoryRepository.DeleteAsync(category);
            await _categoryRepository.SaveChangesAsync();

            return category;
        }
    }
}
