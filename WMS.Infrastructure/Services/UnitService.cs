
using WMS.Core.Entities;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services
{
    public class UnitService : IUnitService
    {
        private readonly IUnitRepository _unitRepository;

        public UnitService(IUnitRepository unitRepository)
        {
            _unitRepository = unitRepository;
        }

        // Get all units
        public async Task<List<Unit>> GetAllAsync()
        {
            return await _unitRepository.GetAllAsync();
        }

        // Get unit by ID
        public async Task<Unit?> GetByIdAsync(Guid id)
        {
            return await _unitRepository.GetByIdAsync(id);
        }

        // Create unit
        public async Task<Unit> CreateAsync(Unit unit)
        {
            unit.UnitId = Guid.NewGuid();

            await _unitRepository.AddAsync(unit);
            await _unitRepository.SaveChangesAsync();

            return unit;
        }

        // Update unit
        public async Task<Unit?> UpdateAsync(Guid id, Unit unit)
        {
            var existingUnit = await _unitRepository.GetByIdAsync(id);

            if (existingUnit == null)
                return null;

            existingUnit.UnitName = unit.UnitName;
            existingUnit.Abbreviation = unit.Abbreviation;

            await _unitRepository.SaveChangesAsync();

            return existingUnit;
        }

        // Delete unit
        public async Task<Unit?> DeleteAsync(Guid id)
        {
            var unit = await _unitRepository.GetByIdAsync(id);

            if (unit == null)
                return null;

            await _unitRepository.DeleteAsync(unit);
            await _unitRepository.SaveChangesAsync();

            return unit;
        }
    }
}
