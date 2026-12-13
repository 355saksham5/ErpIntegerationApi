using AutoMapper;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Repository;
using System.Data;

namespace ErpIntegerationApi.Business
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<CategoryService> _logger;

        public CategoryService(ICategoryRepository categoryRepository, IMapper mapper,
            ILogger<CategoryService> logger)
        {
            _categoryRepository = categoryRepository;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<IEnumerable<Category>> GetAllCategoryOfTenantAsync(Guid tenantId, CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Fetching all categories for TenantId: {TenantId}",
                tenantId);

            return await _categoryRepository.GetAllAsync(tenantId);
        }

        public async Task<Category?> GetOrCreateAsync(Guid tenantId, CreateCategoryDto request,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "Getting or creating category for TenantId: {TenantId}, Name: {Name}",
                tenantId, request.Name);

            // Check whether category already exists.
            var existingCategory = await _categoryRepository.GetByNameAsync(tenantId,
                request.Name);

            if (existingCategory != null)
                return existingCategory;

            var category = _mapper.Map<Category>(request);
            category.TenantId = tenantId;
            category.Name = request.Name.Trim();

            var affectedRows = await _categoryRepository.CreateAsync(category);

            if (affectedRows <= 0)
            {
                _logger.LogWarning(
                    "Failed to create category for TenantId: {TenantId}",
                    tenantId);

                return null;
            }

            _logger.LogInformation(
                "Category created successfully. CategoryId: {CategoryId}",
                category.CategoryId);

            return category;
        }

        public async Task<bool> UpdateCategoryAsync(Category category, CancellationToken cancellationToken,
            IDbTransaction? transaction = null)
        {
            _logger.LogInformation(
                "Updating category. CategoryId: {CategoryId}, TenantId: {TenantId}",
                category.CategoryId,
                category.TenantId);

            if (!string.IsNullOrWhiteSpace(category.Name))
                category.Name = category.Name.Trim();

            var categoryEntity = await _categoryRepository.GetByNameAsync(category.TenantId, category.Name);
            if(categoryEntity is null)
            {
                _logger.LogWarning(
                    "Category not found. CategoryId: {CategoryId}",
                    category.CategoryId);
                return false;
            }

            PrepareUpdatedCategoryModel(categoryEntity, category);

            var result = await _categoryRepository.UpdateAsync(categoryEntity, transaction);

            if (!result)
            {
                _logger.LogWarning(
                    "Category update failed. CategoryId: {CategoryId}",
                    category.CategoryId);
            }

            return result;
        }

        public async Task<bool> DeleteCategoryAsync(Guid tenantId, string categoryName, byte[] rowVersion,
            CancellationToken cancellationToken,
            IDbTransaction? transaction = null)
        {
            _logger.LogInformation(
                "Deleting category. TenantId: {TenantId}, CategoryName: {CategoryName}",
                tenantId,
                categoryName);

            if (string.IsNullOrWhiteSpace(categoryName))
                throw new ArgumentException("Category name is required.");

            var result = await _categoryRepository.DeleteAsync(
                tenantId,
                categoryName.Trim(),
                rowVersion,
                transaction);

            if (!result)
            {
                _logger.LogWarning(
                    "Category deletion failed. TenantId: {TenantId}, CategoryName: {CategoryName}",
                    tenantId,
                    categoryName);
            }

            return result;
        }

        private void PrepareUpdatedCategoryModel(Category categoryEntity, Category category)
        {
            categoryEntity.ImagePath = category.ImagePath ?? categoryEntity.ImagePath;
            categoryEntity.IsActive = category.IsActive ?? categoryEntity.IsActive;
            categoryEntity.ProductCount = category.ProductCount ?? categoryEntity.ProductCount;
        }
    }
}
