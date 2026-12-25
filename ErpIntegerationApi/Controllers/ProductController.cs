using ErpIntegerationApi.Business;
using ErpIntegerationApi.Infrastructure.Storage;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
[ProducesErrorResponseType(typeof(ProblemDetails))]
[Authorize]
public sealed class ProductController : ControllerBase
{
    private readonly ITenantContext _tenantContext;
    private readonly ICategoryService _categoryService;
    private readonly IMarginDataService _marginDataService;
    private readonly IProductInventoryService _productInventoryService;
    private readonly IProductService _productService;
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<ProductController> _logger;

    public ProductController(
        ICategoryService categoryService,
        IMarginDataService marginDataService,
        IProductInventoryService productInventoryService,
        IProductService productService,
        ITenantContext tenantContext,
        IFileStorageService fileStorageService,
        ILogger<ProductController> logger)
    {
        _categoryService = categoryService;
        _marginDataService = marginDataService;
        _productInventoryService = productInventoryService;
        _productService = productService;
        _tenantContext = tenantContext;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    #region Category

    [HttpGet("Category")]
    [ProducesResponseType(typeof(IEnumerable<Category>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCategoriesAsync(
        CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetAllCategoryOfTenantAsync(
            _tenantContext.TenantId,
            cancellationToken);

        return Ok(result);
    }

    [HttpPost("Category")]
    [ProducesResponseType(typeof(Category), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetOrCreateAsync(
        [FromBody] CreateCategoryDto request,
        CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetOrCreateAsync(
            _tenantContext.TenantId,
            request,
            cancellationToken);

        if (result is null)
        {
            return BadRequest(new
            {
                message = "Unable to create category."
            });
        }

        return Ok(result);
    }

    [HttpPost("Category/UploadImage")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UploadCategoryImageAsync(
        [FromForm(Name = "image")] IFormFile? image,
        CancellationToken cancellationToken)
    {
        if (image is null || image.Length == 0)
        {
            return BadRequest(new
            {
                message = "Please select an image to upload."
            });
        }

        try
        {
            var imagePath = await _fileStorageService.SaveCategoryImageAsync(
                _tenantContext.TenantId,
                image,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Category image uploaded successfully.",
                imagePath
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    [HttpPut("Category/{categoryName}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        string categoryName,
        [FromBody] UpdateCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var category = new Category
        {
            Name = request.Name,
            TenantId = _tenantContext.TenantId,
            ImagePath = request.ImagePath,
            IsActive = request.IsActive,
            RowVersion = request.RowVersion
        };

        var result = await _categoryService.UpdateCategoryAsync(
            categoryName,
            category,
            cancellationToken);

        if (!result)
        {
            return Conflict(new
            {
                message = "Category was modified or could not be found. Please refresh and try again."
            });
        }

        return NoContent();
    }

    [HttpDelete("Category/{categoryName}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        string categoryName,
        [FromBody] DeleteCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _categoryService.DeleteCategoryAsync(
                _tenantContext.TenantId,
                categoryName,
                request.RowVersion,
                cancellationToken);

            if (!result)
            {
                return Conflict(new
                {
                    message = "Category was modified or no longer exists. Please refresh and try again."
                });
            }

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
    }

    #endregion

    #region Products

    [HttpPost("Category/{categoryId:guid}/Products")]
    [ProducesResponseType(typeof(Product), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateProductAsync(
        Guid categoryId,
        [FromBody] CreateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        if (categoryId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "A valid category ID is required."
            });
        }

        try
        {
            var product = await _productService.CreateAsync(
                _tenantContext.TenantId,
                categoryId,
                request,
                cancellationToken);

            if (product is null)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new { message = "Product could not be created." });
            }

            return StatusCode(
                StatusCodes.Status201Created,
                new
                {
                    success = true,
                    message = "Product created successfully.",
                    data = product
                });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while creating a product in category {CategoryId}.",
                categoryId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "An unexpected error occurred while creating the product."
                });
        }
    }

    /// <summary>
    /// Retrieves the configured unit conversion relationships for a product.
    /// Tenant scope is taken from the authenticated tenant context.
    /// </summary>
    [HttpGet("{productId}/UnitConversions")]
    [ProducesResponseType(typeof(IEnumerable<ProductUnitConversionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetProductUnitConversionsAsync(
        string productId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            return BadRequest(new
            {
                success = false,
                message = "A valid product ID is required."
            });
        }

        try
        {
            var conversions = await _productService.GetUnitConversionsAsync(
                _tenantContext.TenantId,
                productId,
                cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Product unit conversions retrieved successfully.",
                data = conversions
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                success = false,
                message = ex.Message
            });
        }
    }

    [HttpPut("{productId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProductAsync(
        string productId,
        [FromBody] UpdateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            return BadRequest(new
            {
                message = "A valid product ID is required."
            });
        }

        try
        {
            var updated = await _productService.UpdateAsync(
                _tenantContext.TenantId,
                productId,
                request,
                cancellationToken);

            if (!updated)
            {
                return Conflict(new
                {
                    message = "Product was modified or could not be found. Please refresh and try again."
                });
            }

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    /// <summary>
    /// Updates product details, margins and batch-wise stock in one transaction.
    /// </summary>
    [HttpPut("{productId}/Inventory")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateProductInventoryAsync(
        string productId,
        [FromBody] UpdateProductInventoryRequestDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            return BadRequest(new
            {
                message = "A valid product ID is required."
            });
        }

        try
        {
            var updated = await _productService.UpdateInventoryAsync(
                _tenantContext.TenantId,
                productId,
                request,
                cancellationToken);

            if (!updated)
            {
                return Conflict(new
                {
                    message = "Product or inventory data was modified or could not be found. Refresh the data and try again."
                });
            }

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while updating inventory for product {ProductId}.",
                productId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "An unexpected error occurred while updating product inventory."
                });
        }
    }

    /// <summary>
    /// Soft-deletes a product using optimistic concurrency.
    /// </summary>
    [HttpDelete("{productId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteProductAsync(
        string productId,
        [FromBody] DeleteProductRequestDto request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            return BadRequest(new
            {
                message = "A valid product ID is required."
            });
        }

        if (request.RowVersion is null || request.RowVersion.Length == 0)
        {
            return BadRequest(new
            {
                message = "Product RowVersion is required."
            });
        }

        try
        {
            var deleted = await _productService.DeleteAsync(
                _tenantContext.TenantId,
                productId,
                request.RowVersion,
                cancellationToken);

            if (!deleted)
            {
                return Conflict(new
                {
                    message = "Product was modified or could not be found. Refresh the data and try again."
                });
            }

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Unexpected error while deleting product {ProductId}.",
                productId);

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new
                {
                    message = "An unexpected error occurred while deleting the product."
                });
        }
    }

    #endregion

    #region Inventory

    [HttpGet("Category/{categoryId:guid}/Inventory")]
    [ProducesResponseType(typeof(IEnumerable<ProductInventoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetCategoryInventoryAsync(
        Guid categoryId,
        CancellationToken cancellationToken)
    {
        if (categoryId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "A valid category ID is required."
            });
        }

        var result = await _productInventoryService.GetByCategoryAsync(
            _tenantContext.TenantId,
            categoryId,
            cancellationToken);

        return Ok(result);
    }

    [HttpGet("{productId}/Batches")]
    [ProducesResponseType(typeof(IEnumerable<ProductBatchInventoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetProductBatchesAsync(
        string productId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(productId))
        {
            return BadRequest(new
            {
                message = "A valid product ID is required."
            });
        }

        var result = await _productInventoryService.GetBatchesByProductAsync(
            _tenantContext.TenantId,
            productId,
            cancellationToken);

        return Ok(result);
    }

    #endregion

    #region MarginData

    [HttpGet("MarginData/{productId}")]
    [ProducesResponseType(typeof(MarginData), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMarginDataByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var result = await _marginDataService.GetByProductIdAsync(
            _tenantContext.TenantId,
            productId.ToString());

        if (result is null)
        {
            return NotFound("Margin data not found.");
        }

        return Ok(result);
    }

    [HttpPatch("MarginData/{productId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateMarginDataAsync(
        Guid productId,
        [FromBody] MarginDataRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _marginDataService.UpdateAsync(
            _tenantContext.TenantId,
            productId,
            request);

        if (result is null)
        {
            return Conflict(new
            {
                message = "Margin data was modified or could not be found. Please refresh and try again."
            });
        }

        return NoContent();
    }

    #endregion
}
