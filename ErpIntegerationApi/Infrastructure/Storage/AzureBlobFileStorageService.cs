using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace ErpIntegerationApi.Infrastructure.Storage;

public sealed class AzureBlobFileStorageService : IFileStorageService
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private const string ContainerName = "erp-images";

    private static readonly byte[] PngSignature =
        [137, 80, 78, 71, 13, 10, 26, 10];

    private readonly BlobContainerClient _containerClient;
    private readonly ILogger<AzureBlobFileStorageService> _logger;

    public AzureBlobFileStorageService(
        IConfiguration configuration,
        ILogger<AzureBlobFileStorageService> logger)
    {
        _logger = logger;

        var connectionString = configuration[
            "AzureStorage:ConnectionString"];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Azure Storage connection string is not configured.");
        }

        var blobServiceClient = new BlobServiceClient(connectionString);

        _containerClient = blobServiceClient.GetBlobContainerClient(
            ContainerName);
    }

    public async Task<string> SaveCategoryImageAsync(
        Guid tenantId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Invalid tenant ID.");

        if (file is null || file.Length == 0)
            throw new ArgumentException("Please select an image.");

        if (file.Length > MaxFileSize)
            throw new ArgumentException(
                "Image size cannot exceed 5 MB.");

        var extension = await GetValidatedExtensionAsync(
            file,
            cancellationToken);

        var fileName = $"{Guid.NewGuid():N}{extension}";

        var blobName =
            $"categories/{tenantId:N}/{fileName}";

        var blobClient = _containerClient.GetBlobClient(blobName);

        var contentType = extension switch
        {
            ".jpg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => throw new ArgumentException(
                "Unsupported image format.")
        };

        try
        {
            await using var stream = file.OpenReadStream();

            var uploadOptions = new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = contentType,
                    CacheControl = "public, max-age=31536000"
                }
            };

            await blobClient.UploadAsync(
                stream,
                uploadOptions,
                cancellationToken);

            var imageUrl = blobClient.Uri.AbsoluteUri;

            _logger.LogInformation(
                "Category image uploaded to Azure Blob Storage. TenantId: {TenantId}, BlobName: {BlobName}",
                tenantId,
                blobName);

            return imageUrl;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to upload category image to Azure Blob Storage. TenantId: {TenantId}",
                tenantId);

            throw;
        }
    }

    private static async Task<string> GetValidatedExtensionAsync(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        var buffer = new byte[12];

        await using var stream = file.OpenReadStream();

        var bytesRead = await stream.ReadAsync(
            buffer.AsMemory(),
            cancellationToken);

        // JPEG
        if (bytesRead >= 3 &&
            buffer[0] == 0xFF &&
            buffer[1] == 0xD8 &&
            buffer[2] == 0xFF)
        {
            return ".jpg";
        }

        // PNG
        if (bytesRead >= 8 &&
            buffer.AsSpan(0, 8).SequenceEqual(PngSignature))
        {
            return ".png";
        }

        // WebP
        if (bytesRead >= 12 &&
            buffer[0] == (byte)'R' &&
            buffer[1] == (byte)'I' &&
            buffer[2] == (byte)'F' &&
            buffer[3] == (byte)'F' &&
            buffer[8] == (byte)'W' &&
            buffer[9] == (byte)'E' &&
            buffer[10] == (byte)'B' &&
            buffer[11] == (byte)'P')
        {
            return ".webp";
        }

        throw new ArgumentException(
            "Unsupported image format. Only JPEG, PNG and WebP are allowed.");
    }
}
