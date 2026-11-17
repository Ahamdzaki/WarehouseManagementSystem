
using WMS.Core.Entities;

namespace WMS.Core.Interfaces.Services
{
    public interface IUnitService
    {
        Task<List<Unit>> GetAllAsync();

        Task<Unit?> GetByIdAsync(Guid id);

        Task<Unit> CreateAsync(Unit unit);

        Task<Unit?> UpdateAsync(Guid id, Unit unit);

        Task<Unit?> DeleteAsync(Guid id);
    }
}
