using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<ActionResult<List<EmployeeResponse>>> GetEmployees()
    {
        return Ok(await _employeeService.GetAllAsync());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmployeeResponse>> GetEmployee(Guid id)
    {
        var employee = await _employeeService.GetByIdAsync(id);

        if (employee == null)
            return NotFound();

        return Ok(employee);
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeResponse>> CreateEmployee(
        CreateEmployeeRequest request)
    {
        try
        {
            var created = await _employeeService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetEmployee),
                new { id = created.EmployeeId },
                created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EmployeeResponse>> UpdateEmployee(
        Guid id,
        UpdateEmployeeRequest request)
    {
        try
        {
            var updated = await _employeeService.UpdateAsync(id, request);

            if (updated == null)
                return NotFound();

            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteEmployee(Guid id)
    {
        var deleted = await _employeeService.DeleteAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }
}
