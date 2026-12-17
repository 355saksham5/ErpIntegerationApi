using Microsoft.AspNetCore.Http;

namespace ErpIntegerationApi.Infrastructure.Storage;

public interface IFileStorageService
{
    Task<string> SaveCategoryImageAsync(
        Guid tenantId,
        IFormFile file,
        CancellationToken cancellationToken = default);
}