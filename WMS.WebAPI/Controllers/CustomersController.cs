using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerService _customerService;

        public CustomersController(ICustomerService customerService)
        {
            _customerService = customerService;
        }

        [HttpGet]
        public async Task<ActionResult<List<CustomerResponse>>> GetCustomers()
        {
            return Ok(await _customerService.GetAllAsync());
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<CustomerResponse>> GetCustomer(Guid id)
        {
            var customer = await _customerService.GetByIdAsync(id);

            if (customer == null)
                return NotFound();

            return Ok(customer);
        }

        [HttpPost]
        public async Task<ActionResult<CustomerResponse>> CreateCustomer(CreateCustomerRequest request)
        {
            var created = await _customerService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetCustomer),
                new { id = created.CustomerId },
                created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<CustomerResponse>> UpdateCustomer(Guid id, UpdateCustomerRequest request)
        {
            var updated = await _customerService.UpdateAsync(id, request);

            if (updated == null)
                return NotFound();

            return Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteCustomer(Guid id)
        {
            var deleted = await _customerService.DeleteAsync(id);

            if (!deleted)
                return NotFound();

            return NoContent();
        }

        [HttpPost("{id:guid}/activate")]
        public async Task<IActionResult> ActivateCustomer(Guid id)
        {
            var ok = await _customerService.ActivateAsync(id);

            if (!ok)
                return NotFound();

            return NoContent();
        }
    }
}