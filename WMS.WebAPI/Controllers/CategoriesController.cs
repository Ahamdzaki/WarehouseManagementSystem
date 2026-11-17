
using Microsoft.AspNetCore.Mvc;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // GET: api/Categories
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
        {
            var categories = await _categoryService.GetAllAsync();

            return Ok(categories);
        }

        // GET: api/Categories/{id}
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Category>> GetCategory(Guid id)
        {
            var category = await _categoryService.GetByIdAsync(id);

            if (category == null)
                return NotFound();

            return Ok(category);
        }

        // POST: api/Categories
        [HttpPost]
        public async Task<ActionResult<Category>> CreateCategory(Category category)
        {
            var createdCategory = await _categoryService.CreateAsync(category);

            return CreatedAtAction(
                nameof(GetCategory),
                new { id = createdCategory.CategoryId },
                createdCategory);
        }

        // PUT: api/Categories/{id}
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<Category>> UpdateCategory(Guid id, Category category)
        {
            var updatedCategory = await _categoryService.UpdateAsync(id, category);

            if (updatedCategory == null)
                return NotFound();

            return Ok(updatedCategory);
        }

        // DELETE: api/Categories/{id}
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult<Category>> DeleteCategory(Guid id)
        {
            var deletedCategory = await _categoryService.DeleteAsync(id);

            if (deletedCategory == null)
                return NotFound();

            return Ok(deletedCategory);
        }
    }
}
