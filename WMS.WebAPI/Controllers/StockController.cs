
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Exceptions;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
    private const string ExcelContentType =
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private readonly IStockService _stockService;

    public StockController(IStockService stockService)
    {
        _stockService = stockService;
    }

    // GET: api/Stock/movements
    // GET: api/Stock/movements?productId=GUID
    [HttpGet("movements")]
    public async Task<ActionResult<List<StockMovementResponse>>> GetMovements(
        [FromQuery] Guid? productId)
    {
        var movements =
            await _stockService.GetMovementsAsync(productId);

        return Ok(movements);
    }

    // GET: api/Stock/{productId}/balance
    [HttpGet("{productId:guid}/balance")]
    public async Task<ActionResult<StockBalanceResponse>> GetBalance(
        Guid productId)
    {
        var balance =
            await _stockService.GetBalanceAsync(productId);

        if (balance == null)
            return NotFound(new { message = "Product not found." });

        return Ok(balance);
    }

    // POST: api/Stock/in
    [HttpPost("in")]
    public async Task<IActionResult> StockIn(
        StockInRequest request)
    {
        await _stockService.StockInAsync(request);

        return Ok(new { message = "Stock received successfully." });
    }

    // POST: api/Stock/out
    [HttpPost("out")]
    public async Task<IActionResult> StockOut(
        StockOutRequest request)
    {
        try
        {
            await _stockService.StockOutAsync(request);

            return Ok(new { message = "Stock removed successfully." });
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

    // POST: api/Stock/adjust
    [HttpPost("adjust")]
    public async Task<IActionResult> Adjust(
        StockAdjustmentRequest request)
    {
        await _stockService.AdjustAsync(request);

        return Ok(new { message = "Stock adjusted successfully." });
    }

    [HttpGet("export/inventory")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ExportInventory()
    {
        var file = await _stockService.ExportInventoryAsync();
        return File(
            file,
            ExcelContentType,
            $"inventory-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx");
    }
}
