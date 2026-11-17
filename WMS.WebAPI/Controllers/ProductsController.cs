
using Microsoft.AspNetCore.Mvc;
using WMS.Core.DTOs;
using WMS.Core.Interfaces.Services;

namespace WMS.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    // GET: api/Products
    [HttpGet]
    public async Task<ActionResult<List<ProductResponse>>> GetProducts()
    {
        var products = await _productService.GetAllAsync();

        return Ok(products);
    }

    // GET: api/Products/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> GetProduct(Guid id)
    {
        var product = await _productService.GetByIdAsync(id);

        if (product == null)
            return NotFound();

        return Ok(product);
    }

    // POST: api/Products
    [HttpPost]
    public async Task<ActionResult<ProductResponse>> CreateProduct(
        CreateProductRequest request)
    {
        try
        {
            var createdProduct = await _productService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetProduct),
                new { id = createdProduct.ProductId },
                createdProduct);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT: api/Products/{id}
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> UpdateProduct(
        Guid id, UpdateProductRequest request)
    {
        try
        {
            var updatedProduct = await _productService.UpdateAsync(id, request);

            if (updatedProduct == null)
                return NotFound();

            return Ok(updatedProduct);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // DELETE: api/Products/{id}
    // This deactivates the product, not permanently deletes it.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        var deleted = await _productService.DeleteAsync(id);

        if (!deleted)
            return NotFound();

        return NoContent();
    }

    // POST: api/Products/{id}/activate
    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> ActivateProduct(Guid id)
    {
        var activated = await _productService.ActivateAsync(id);

        if (!activated)
            return NotFound();

        return NoContent();
    }
}
