using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;

namespace ErpIntegerationApi.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<LocalFileStorageService> _logger;

    private static readonly byte[] PngSignature =
        [137, 80, 78, 71, 13, 10, 26, 10];

    public LocalFileStorageService(
        IWebHostEnvironment environment,
        ILogger<LocalFileStorageService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public async Task<string> SaveCategoryImageAsync(
        Guid tenantId,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        // Validate tenant.
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Invalid tenant ID.");

        // Validate file.
        if (file is null || file.Length == 0)
            throw new ArgumentException("Please select an image.");

        if (file.Length > MaxFileSize)
            throw new ArgumentException(
                "Image size cannot exceed 5 MB.");

        // Validate actual image format.
        var extension = await GetValidatedExtensionAsync(
            file,
            cancellationToken);

        // Resolve wwwroot.
        var webRootPath = _environment.WebRootPath
            ?? Path.Combine(
                _environment.ContentRootPath,
                "wwwroot");

        var tenantFolder = Path.Combine(
            webRootPath,
            "uploads",
            "categories",
            tenantId.ToString("N"));

        Directory.CreateDirectory(tenantFolder);

        _logger.LogInformation(
            "Category storage diagnostic. WebRootPath: {WebRootPath}, ContentRootPath: {ContentRootPath}, TenantFolder: {TenantFolder}, Exists: {Exists}",
            _environment.WebRootPath,
            _environment.ContentRootPath,
            tenantFolder,
            Directory.Exists(tenantFolder));

        // Generate a unique filename.
        var fileName = $"{Guid.NewGuid():N}{extension}";

        var physicalPath = Path.Combine(
            tenantFolder,
            fileName);

        var relativePath =
            $"/uploads/categories/{tenantId:N}/{fileName}";

        try
        {
            await using var fileStream = new FileStream(
                physicalPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                options: FileOptions.Asynchronous);

            await file.CopyToAsync(
                fileStream,
                cancellationToken);

            await fileStream.FlushAsync(cancellationToken);

            _logger.LogInformation(
                "Category image uploaded successfully. TenantId: {TenantId}",
                tenantId);

            _logger.LogInformation(
                "Category image saved. PhysicalPath: {PhysicalPath}, Exists: {Exists}, FileSize: {FileSize}", physicalPath,
                File.Exists(physicalPath),
                new FileInfo(physicalPath).Length);

            return relativePath;
        }
        catch
        {
            // Remove partially uploaded files.
            try
            {
                if (File.Exists(physicalPath))
                    File.Delete(physicalPath);
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(
                    cleanupException,
                    "Failed to clean up incomplete category image upload.");
            }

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
