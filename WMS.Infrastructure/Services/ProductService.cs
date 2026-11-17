
using WMS.Core.DTOs;
using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Interfaces.Repositories;
using WMS.Core.Interfaces.Services;

namespace WMS.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IStockService _stockService;

    public ProductService(
        IProductRepository productRepository,
        IStockService stockService)
    {
        _productRepository = productRepository;
        _stockService = stockService;
    }

    // Get all active products.
    public async Task<List<ProductResponse>> GetAllAsync()
    {
        var products = await _productRepository.GetAllAsync();

        return products.Select(ToResponse).ToList();
    }

    // Get one product by ID.
    public async Task<ProductResponse?> GetByIdAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null || !product.IsActive)
            return null;

        return ToResponse(product);
    }

    // Create a new product.
    public async Task<ProductResponse> CreateAsync(
        CreateProductRequest request)
    {
        // Validate opening stock.
        if (request.OpeningStock < 0)
            throw new ArgumentException(
                "Opening stock cannot be negative.");

        // Check whether the selected category exists.
        if (!await _productRepository.CategoryExistsAsync(request.CategoryId))
            throw new ArgumentException("Category does not exist.");

        // Check whether the selected unit exists.
        if (!await _productRepository.UnitExistsAsync(request.UnitId))
            throw new ArgumentException("Unit does not exist.");

        // Check whether the selected currency exists.
        if (!await _productRepository.CurrencyExistsAsync(request.CurrencyId))
            throw new ArgumentException("Currency does not exist.");

        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            ProductName = request.ProductName.Trim(),
            Description = request.Description,

            CategoryId = request.CategoryId,
            UnitId = request.UnitId,
            CurrencyId = request.CurrencyId,

            PurchasePrice = request.PurchasePrice,
            SellingPrice = request.SellingPrice,

            QuantityInStock = request.OpeningStock,

            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };

        // Add product to the database context.
        await _productRepository.AddAsync(product);

        // Record opening stock in stock movement history.
        // This does not save separately.
        if (request.OpeningStock > 0)
        {
            await _stockService.RecordMovementAsync(
                product,
                StockMovementType.OpeningStock,
                request.OpeningStock,
                null,
                "Initial stock when product was created.");
        }

        // Save product and opening stock movement together.
        await _productRepository.SaveChangesAsync();

        // Load product again with its related information.
        var createdProduct =
            await _productRepository.GetByIdAsync(product.ProductId);

        return ToResponse(createdProduct!);
    }

    // Update an existing product.
    public async Task<ProductResponse?> UpdateAsync(
        Guid id,
        UpdateProductRequest request)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null || !product.IsActive)
            return null;

        if (!await _productRepository.CategoryExistsAsync(request.CategoryId))
            throw new ArgumentException("Category does not exist.");

        if (!await _productRepository.UnitExistsAsync(request.UnitId))
            throw new ArgumentException("Unit does not exist.");

        if (!await _productRepository.CurrencyExistsAsync(request.CurrencyId))
            throw new ArgumentException("Currency does not exist.");

        product.ProductName = request.ProductName.Trim();
        product.Description = request.Description;

        product.CategoryId = request.CategoryId;
        product.UnitId = request.UnitId;
        product.CurrencyId = request.CurrencyId;

        product.PurchasePrice = request.PurchasePrice;
        product.SellingPrice = request.SellingPrice;

        // Stock is not changed through product update.
        product.UpdatedAt = DateTime.UtcNow;

        await _productRepository.SaveChangesAsync();

        var updatedProduct =
            await _productRepository.GetByIdAsync(id);

        return ToResponse(updatedProduct!);
    }

    // Deactivate a product.
    public async Task<bool> DeleteAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null || !product.IsActive)
            return false;

        await _productRepository.DeleteAsync(product);

        product.UpdatedAt = DateTime.UtcNow;

        await _productRepository.SaveChangesAsync();

        return true;
    }

    // Reactivate a product.
    public async Task<bool> ActivateAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);

        if (product == null)
            return false;

        if (product.IsActive)
            return true;

        product.IsActive = true;
        product.UpdatedAt = DateTime.UtcNow;

        await _productRepository.SaveChangesAsync();

        return true;
    }

    // Convert Product entity into ProductResponse DTO.
    private static ProductResponse ToResponse(Product product)
    {
        return new ProductResponse
        {
            ProductId = product.ProductId,
            ProductName = product.ProductName,
            Description = product.Description,

            CategoryId = product.CategoryId,
            CategoryName = product.Category?.CategoryName,

            UnitId = product.UnitId,
            UnitName = product.Unit?.UnitName,

            CurrencyId = product.CurrencyId,
            CurrencyCode = product.Currency?.CurrencyCode,

            PurchasePrice = product.PurchasePrice,
            SellingPrice = product.SellingPrice,
            QuantityInStock = product.QuantityInStock,

            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }
}
