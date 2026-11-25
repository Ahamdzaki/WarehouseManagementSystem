using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<EmployeeResponse>>> GetEmployees(
        [FromQuery] EmployeeQueryParameters query)
    {
        try
        {
            return Ok(await _employeeService.GetAllAsync(query));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EmployeeResponse>> GetEmployee(Guid id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        return employee == null ? NotFound() : Ok(employee);
    }

    [HttpPost]
    public async Task<ActionResult<EmployeeResponse>> CreateEmployee(
        CreateEmployeeRequest request)
    {
        var userIdValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var createdByUserId))
            return Unauthorized(new { message = "Authenticated user ID is missing." });

        try
        {
            var created = await _employeeService.CreateAsync(request, createdByUserId);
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
            return updated == null ? NotFound() : Ok(updated);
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
        return deleted ? NoContent() : NotFound();
    }

    [HttpPost("export/selected")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportSelected(
        ExportSelectedEmployeesRequest request)
    {
        try
        {
            var file = await _employeeService.ExportSelectedAsync(request.EmployeeIds);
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
        [FromQuery] EmployeeQueryParameters query)
    {
        try
        {
            var file = await _employeeService.ExportCurrentPageAsync(query);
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
        [FromQuery] EmployeeQueryParameters query)
    {
        try
        {
            var file = await _employeeService.ExportAllAsync(query);
            return File(file, ExcelContentType, CreateFileName("all"));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private static string CreateFileName(string exportType)
    {
        return $"employees-{exportType}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";
    }
}
