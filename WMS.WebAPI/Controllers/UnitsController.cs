
using Microsoft.AspNetCore.Mvc;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UnitsController : ControllerBase
    {
        private readonly IUnitService _unitService;

        public UnitsController(IUnitService unitService)
        {
            _unitService = unitService;
        }

        // GET: api/Units
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Unit>>> GetUnits()
        {
            var units = await _unitService.GetAllAsync();

            return Ok(units);
        }

        // GET: api/Units/{id}
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Unit>> GetUnit(Guid id)
        {
            var unit = await _unitService.GetByIdAsync(id);

            if (unit == null)
                return NotFound();

            return Ok(unit);
        }

        // POST: api/Units
        [HttpPost]
        public async Task<ActionResult<Unit>> CreateUnit(Unit unit)
        {
            var createdUnit = await _unitService.CreateAsync(unit);

            return CreatedAtAction(
                nameof(GetUnit),
                new { id = createdUnit.UnitId },
                createdUnit);
        }

        // PUT: api/Units/{id}
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<Unit>> UpdateUnit(Guid id, Unit unit)
        {
            var updatedUnit = await _unitService.UpdateAsync(id, unit);

            if (updatedUnit == null)
                return NotFound();

            return Ok(updatedUnit);
        }

        // DELETE: api/Units/{id}
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult<Unit>> DeleteUnit(Guid id)
        {
            var deletedUnit = await _unitService.DeleteAsync(id);

            if (deletedUnit == null)
                return NotFound();

            return Ok(deletedUnit);
        }
    }
}
