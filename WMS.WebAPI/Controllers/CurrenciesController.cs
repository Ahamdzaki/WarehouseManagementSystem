
using Microsoft.AspNetCore.Mvc;
using WMS.Core.Entities;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CurrenciesController : ControllerBase
    {
        private readonly ICurrencyService _currencyService;

        public CurrenciesController(ICurrencyService currencyService)
        {
            _currencyService = currencyService;
        }

        // GET: api/Currencies
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Currency>>> GetCurrencies()
        {
            var currencies = await _currencyService.GetAllAsync();

            return Ok(currencies);
        }

        // GET: api/Currencies/{id}
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<Currency>> GetCurrency(Guid id)
        {
            var currency = await _currencyService.GetByIdAsync(id);

            if (currency == null)
                return NotFound();

            return Ok(currency);
        }

        // POST: api/Currencies
        [HttpPost]
        public async Task<ActionResult<Currency>> CreateCurrency(Currency currency)
        {
            var createdCurrency = await _currencyService.CreateAsync(currency);

            return CreatedAtAction(
                nameof(GetCurrency),
                new { id = createdCurrency.CurrencyId },
                createdCurrency);
        }

        // PUT: api/Currencies/{id}
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<Currency>> UpdateCurrency(
            Guid id, Currency currency)
        {
            var updatedCurrency = await _currencyService.UpdateAsync(id, currency);

            if (updatedCurrency == null)
                return NotFound();

            return Ok(updatedCurrency);
        }

        // DELETE: api/Currencies/{id}
        [HttpDelete("{id:guid}")]
        public async Task<ActionResult<Currency>> DeleteCurrency(Guid id)
        {
            var deletedCurrency = await _currencyService.DeleteAsync(id);

            if (deletedCurrency == null)
                return NotFound();

            return Ok(deletedCurrency);
        }
    }
}
