using ErpIntegerationApi.Business;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers
{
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
        private readonly ILogger<ProductController> _logger;

        public ProductController(ICategoryService categoryService, IMarginDataService marginDataService,
            ITenantContext tenantContext, ILogger<ProductController> logger)
        {
            _tenantContext = tenantContext;
            _categoryService = categoryService;
            _marginDataService = marginDataService;
            _logger = logger;
        }

        #region Category

        /// <summary>
        /// Retrieves all Categories of tenant.
        /// </summary>
        [HttpGet("Category")]
        [ProducesResponseType(typeof(IEnumerable<Category>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetAllCategoriesAsync(CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId;

            var result = await _categoryService
                .GetAllCategoryOfTenantAsync(tenantId, cancellationToken);

            return Ok(result);
        }

        /// <summary>
        /// Get or create Category for a tenant.
        /// </summary>
        [HttpPost("Category")]
        [ProducesResponseType(typeof(Category), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetOrCreateAsync([FromBody] CreateCategoryDto request,
            CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId;

            var result = await _categoryService.GetOrCreateAsync(
                tenantId,
                request,
                cancellationToken);

            if (result == null)
                return BadRequest("Unable to create category.");

            return Ok(result);
        }

        /// <summary>
        /// Update Category of tenant.
        /// </summary>
        [HttpPut("Category/{categoryName}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(string categoryName, [FromBody] UpdateCategoryRequestDto request,
            CancellationToken cancellationToken)
        {

            var category = new Category()
            {
                Name = categoryName,
                TenantId = _tenantContext.TenantId,
                ImagePath = request.ImagePath,
                IsActive = request.IsActive,
                ProductCount = request.ProductCount
            };

            var result = await _categoryService.UpdateCategoryAsync(category,
                cancellationToken);

            if (!result)
            {
                return Conflict(new
                {
                    message = "Category was modified or could not be found." +
                              " Please refresh and try again."
                });
            }

            return NoContent();
        }

        /// <summary>
        /// Update Category of tenant.
        /// </summary>
        [HttpDelete("Category/{categoryName}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete(string categoryName, byte[] rowVersion, CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId;

            var result = await _categoryService.DeleteCategoryAsync(
                tenantId,
                categoryName,
                rowVersion,
                cancellationToken);

            if (!result)
            {
                return Conflict(new
                {
                    message = "Category was modified or no longer exists." +
                              " Please refresh and try again."
                });
            }

            return NoContent();
        }

        #endregion

        #region MarginData

        /// <summary>
        /// Retrieves margin data for a product of a tenant.
        /// </summary>
        [HttpGet("MarginData/{productId}")]
        [ProducesResponseType(typeof(MarginData), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetMarginDataByProductIdAsync(Guid productId, CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId;

            var result = await _marginDataService
                .GetByProductIdAsync(tenantId, productId.ToString());

            if (result == null)
            {
                return NotFound("Margin data not found.");
            }

            return Ok(result);
        }

        /// <summary>
        /// Update Margin data for a product of a tenant.
        /// </summary>
        [HttpPatch("MarginData/{productId}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(Guid productId, [FromBody] MarginDataRequestDto request,
            CancellationToken cancellationToken)
        {
            var tenantId = _tenantContext.TenantId;

            var result = await _marginDataService.UpdateAsync(tenantId, productId, request);

            if (result == null)
            {
                return Conflict(new
                {
                    message = "Margin data was modified or could not be found." +
                              " Please refresh and try again."
                });
            }

            return NoContent();
        }

        #endregion
    }
}
