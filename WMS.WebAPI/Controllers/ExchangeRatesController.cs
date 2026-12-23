using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ExchangeRatesController : ControllerBase
    {
        private readonly IExchangeRateService _exchangeRateService;

        public ExchangeRatesController(IExchangeRateService exchangeRateService)
        {
            _exchangeRateService = exchangeRateService;
        }

        [HttpGet]
        public async Task<ActionResult<List<ExchangeRateResponse>>> GetExchangeRates()
        {
            return Ok(await _exchangeRateService.GetAllAsync());
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ExchangeRateResponse>> GetExchangeRate(Guid id)
        {
            var rate = await _exchangeRateService.GetByIdAsync(id);

            if (rate == null)
                return NotFound();

            return Ok(rate);
        }

        [HttpPost]
        public async Task<ActionResult<ExchangeRateResponse>> CreateExchangeRate(
            CreateExchangeRateRequest request)
        {
            ExchangeRateResponse? created;

            try
            {
                created = await _exchangeRateService.CreateAsync(request);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

            if (created == null)
                return BadRequest("Currency not found or inactive.");

            return CreatedAtAction(
                nameof(GetExchangeRate),
                new { id = created.ExchangeRateId },
                created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ExchangeRateResponse>> UpdateExchangeRate(
            Guid id, UpdateExchangeRateRequest request)
        {
            ExchangeRateResponse? updated;

            try
            {
                updated = await _exchangeRateService.UpdateAsync(id, request);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }

            if (updated == null)
                return NotFound();

            return Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteExchangeRate(Guid id)
        {
            var deleted = await _exchangeRateService.DeleteAsync(id);

            if (!deleted)
                return NotFound();

            return NoContent();
        }
    }
}