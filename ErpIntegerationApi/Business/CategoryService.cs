using AutoMapper;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Repository;
using System.Data;

namespace ErpIntegerationApi.Business;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(
        ICategoryRepository categoryRepository,
        IMapper mapper,
        ILogger<CategoryService> logger)
    {
        _categoryRepository = categoryRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IEnumerable<Category>> GetAllCategoryOfTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _logger.LogInformation(
            "Fetching categories for tenant {TenantId}",
            tenantId);

        return await _categoryRepository.GetAllAsync(tenantId);
    }

    public async Task<Category?> GetOrCreateAsync(
        Guid tenantId,
        CreateCategoryDto request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("Category name is required.");
        }

        var categoryName = request.Name.Trim();

        _logger.LogInformation(
            "Checking category {CategoryName} for tenant {TenantId}",
            categoryName,
            tenantId);

        var existingCategory = await _categoryRepository.GetByNameAsync(
            tenantId,
            categoryName);

        if (existingCategory is not null)
        {
            return existingCategory;
        }

        var category = _mapper.Map<Category>(request);

        category.TenantId = tenantId;
        category.Name = categoryName;
        category.ProductCount = 0;
        category.IsActive = true;

        var affectedRows = await _categoryRepository.CreateAsync(category);

        if (affectedRows <= 0)
        {
            _logger.LogWarning(
                "Category creation failed for {CategoryName}, tenant {TenantId}",
                categoryName,
                tenantId);

            return null;
        }

        return category;
    }

    public async Task<bool> UpdateCategoryAsync(
        string originalCategoryName,
        Category category,
        CancellationToken cancellationToken,
        IDbTransaction? transaction = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(originalCategoryName))
        {
            throw new ArgumentException("Original category name is required.");
        }

        if (string.IsNullOrWhiteSpace(category.Name))
        {
            throw new ArgumentException("New category name is required.");
        }

        if (category.RowVersion is null || category.RowVersion.Length == 0)
        {
            throw new ArgumentException("Category row version is required.");
        }

        originalCategoryName = originalCategoryName.Trim();
        category.Name = category.Name.Trim();

        var existingCategory = await _categoryRepository.GetByNameAsync(
            category.TenantId,
            originalCategoryName,
            transaction);

        if (existingCategory is null)
        {
            _logger.LogWarning(
                "Category {CategoryName} was not found for tenant {TenantId}",
                originalCategoryName,
                category.TenantId);

            return false;
        }

        existingCategory.Name = category.Name;
        existingCategory.ImagePath = category.ImagePath
            ?? existingCategory.ImagePath;
        existingCategory.IsActive = category.IsActive;
        existingCategory.RowVersion = category.RowVersion;

        // ProductCount is intentionally preserved.
        // It is managed by product creation/deletion operations.

        var updated = await _categoryRepository.UpdateAsync(
            existingCategory,
            transaction);

        if (!updated)
        {
            _logger.LogWarning(
                "Category update failed or row version conflict occurred for {CategoryName}, tenant {TenantId}",
                originalCategoryName,
                category.TenantId);
        }

        return updated;
    }

    public async Task<bool> DeleteCategoryAsync(
        Guid tenantId,
        string categoryName,
        byte[] rowVersion,
        CancellationToken cancellationToken,
        IDbTransaction? transaction = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(categoryName))
        {
            throw new ArgumentException("Category name is required.");
        }

        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("Category row version is required.");
        }

        categoryName = categoryName.Trim();

        var existingCategory = await _categoryRepository.GetByNameAsync(
            tenantId,
            categoryName,
            transaction);

        if (existingCategory is null)
        {
            return false;
        }

        if (existingCategory.ProductCount.GetValueOrDefault() > 0)
        {
            throw new InvalidOperationException(
                "This category cannot be deleted because it contains products. Move or remove its products first.");
        }

        var deleted = await _categoryRepository.DeleteAsync(
            tenantId,
            categoryName,
            rowVersion,
            transaction);

        if (!deleted)
        {
            _logger.LogWarning(
                "Category deletion failed or row version conflict occurred for {CategoryName}, tenant {TenantId}",
                categoryName,
                tenantId);
        }

        return deleted;
    }
}
