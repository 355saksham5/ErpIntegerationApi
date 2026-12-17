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
        _tenantContext = tenantContext;
        _categoryService = categoryService;
        _marginDataService = marginDataService;
        _productInventoryService = productInventoryService;
        _productService = productService;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    #region Category

    /// <summary>
    /// Retrieves all active categories for the current tenant.
    /// </summary>
    [HttpGet("Category")]
    [ProducesResponseType(typeof(IEnumerable<Category>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllCategoriesAsync(
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;

        var result = await _categoryService.GetAllCategoryOfTenantAsync(
            tenantId,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Creates a category for the current tenant.
    /// </summary>
    [HttpPost("Category")]
    [ProducesResponseType(typeof(Category), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetOrCreateAsync(
        [FromBody] CreateCategoryDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;

        var result = await _categoryService.GetOrCreateAsync(
            tenantId,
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

    /// <summary>
    /// Uploads a category image for the current tenant.
    /// </summary>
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
            var tenantId = _tenantContext.TenantId;

            var imagePath = await _fileStorageService.SaveCategoryImageAsync(
                tenantId,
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

    /// <summary>
    /// Updates a category, including its name and image.
    /// </summary>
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

    /// <summary>
    /// Soft-deletes a category if it contains no products.
    /// </summary>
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
            var tenantId = _tenantContext.TenantId;

            var result = await _categoryService.DeleteCategoryAsync(
                tenantId,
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

    /// <summary>
    /// Creates a product in the specified category for the current tenant.
    /// Product ID is generated by the backend.
    /// </summary>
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
            var tenantId = _tenantContext.TenantId;

            var product = await _productService.CreateAsync(
                tenantId,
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
                    message = ex.Message
                });
        }
    }

    /// <summary>
    /// Updates an existing product belonging to the current tenant.
    /// </summary>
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
            var tenantId = _tenantContext.TenantId;

            var updated = await _productService.UpdateAsync(
                tenantId,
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

    #endregion

    #region Inventory

    /// <summary>
    /// Retrieves inventory products belonging to a category.
    /// Stock is aggregated across all batches.
    /// MRP and cost price are taken from the oldest purchased batch.
    /// </summary>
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

        var tenantId = _tenantContext.TenantId;

        var result = await _productInventoryService.GetByCategoryAsync(
            tenantId,
            categoryId,
            cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Retrieves batch-wise inventory details for a product.
    /// </summary>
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

        var tenantId = _tenantContext.TenantId;

        var result = await _productInventoryService.GetBatchesByProductAsync(
            tenantId,
            productId,
            cancellationToken);

        return Ok(result);
    }

    #endregion

    #region MarginData

    /// <summary>
    /// Retrieves margin data for a product of a tenant.
    /// </summary>
    [HttpGet("MarginData/{productId}")]
    [ProducesResponseType(typeof(MarginData), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMarginDataByProductIdAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;

        var result = await _marginDataService.GetByProductIdAsync(
            tenantId,
            productId.ToString());

        if (result is null)
        {
            return NotFound("Margin data not found.");
        }

        return Ok(result);
    }

    /// <summary>
    /// Updates margin data for a product of a tenant.
    /// </summary>
    [HttpPatch("MarginData/{productId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateMarginDataAsync(
        Guid productId,
        [FromBody] MarginDataRequestDto request,
        CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId;

        var result = await _marginDataService.UpdateAsync(
            tenantId,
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
