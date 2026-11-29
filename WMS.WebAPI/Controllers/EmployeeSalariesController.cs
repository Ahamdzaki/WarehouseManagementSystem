using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeeSalariesController : ControllerBase
{
    private readonly IEmployeeSalaryService _salaryService;

    public EmployeeSalariesController(IEmployeeSalaryService salaryService)
    {
        _salaryService = salaryService;
    }

    [HttpPost("generate")]
    public async Task<ActionResult<SalaryResponse>> Generate(
        GenerateSalaryRequest request)
    {
        try
        {
            var salary = await _salaryService.GenerateAsync(request);
            return CreatedAtAction(nameof(GetById),
                new { id = salary.EmployeeSalaryId }, salary);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<SalaryResponse>>> GetAll(
        [FromQuery] Guid? employeeId,
        [FromQuery] DateOnly? salaryDate,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate)
    {
        var query = new SalaryQueryParameters
        {
            EmployeeId = employeeId,
            SalaryDate = salaryDate,
            FromDate = fromDate,
            ToDate = toDate
        };

        try
        {
            return Ok(await _salaryService.GetAllAsync(query));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SalaryResponse>> GetById(Guid id)
    {
        var salary = await _salaryService.GetByIdAsync(id);
        return salary == null ? NotFound() : Ok(salary);
    }

    [HttpGet("employee/{employeeId:guid}")]
    public async Task<ActionResult<List<SalaryResponse>>> GetByEmployee(
        Guid employeeId)
    {
        return Ok(await _salaryService.GetByEmployeeAsync(employeeId));
    }

    [HttpGet("{id:guid}/payments")]
    public async Task<ActionResult<List<SalaryPaymentResponse>>> GetPayments(Guid id)
    {
        var salary = await _salaryService.GetByIdAsync(id);

        if (salary == null)
            return NotFound();

        return Ok(await _salaryService.GetPaymentsAsync(id));
    }

    [HttpPost("{id:guid}/payments")]
    public async Task<ActionResult<SalaryResponse>> AddPayment(
        Guid id,
        SalaryPaymentRequest request)
    {
        try
        {
            var salary = await _salaryService.AddPaymentAsync(id, request);

            if (salary == null)
                return NotFound();

            return Ok(salary);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
