
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Repositories
{
    public interface IUnitRepository
    {
        Task<List<Unit>> GetAllAsync();

        Task<Unit?> GetByIdAsync(Guid id);

        Task AddAsync(Unit unit);

        Task DeleteAsync(Unit unit);

        Task SaveChangesAsync();
    }
}
