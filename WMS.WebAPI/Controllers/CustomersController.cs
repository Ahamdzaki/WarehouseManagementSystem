using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class CustomersController : ControllerBase
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<CustomerResponse>>> GetCustomers(
        [FromQuery] CustomerQueryParameters query)
    {
        try
        {
            return Ok(await _customerService.GetAllAsync(query));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetCustomer(Guid id)
    {
        var customer = await _customerService.GetByIdAsync(id);
        return customer == null ? NotFound() : Ok(customer);
    }

    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> CreateCustomer(
        CreateCustomerRequest request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var createdByUserId))
            return Unauthorized(new { message = "Authenticated user ID is missing." });

        try
        {
            var created = await _customerService.CreateAsync(request, createdByUserId);
            return CreatedAtAction(
                nameof(GetCustomer),
                new { id = created.CustomerId },
                created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> UpdateCustomer(
        Guid id,
        UpdateCustomerRequest request)
    {
        var updated = await _customerService.UpdateAsync(id, request);
        return updated == null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCustomer(Guid id)
    {
        var deleted = await _customerService.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    [HttpPost("export/selected")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportSelected(
        ExportSelectedCustomersRequest request)
    {
        try
        {
            var file = await _customerService.ExportSelectedAsync(request.CustomerIds);
            return File(file, ExcelContentType, CreateFileName("selected"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("export/current-page")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportCurrentPage(
        [FromQuery] CustomerQueryParameters query)
    {
        try
        {
            var file = await _customerService.ExportCurrentPageAsync(query);
            return File(file, ExcelContentType, CreateFileName("page"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("export/all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportAll(
        [FromQuery] CustomerQueryParameters query)
    {
        try
        {
            var file = await _customerService.ExportAllAsync(query);
            return File(file, ExcelContentType, CreateFileName("all"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static string CreateFileName(string exportType)
    {
        return $"customers-{exportType}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";
    }
}
