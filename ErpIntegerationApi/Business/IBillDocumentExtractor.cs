using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

/// <summary>
/// Extracts structured supplier invoice information from an uploaded document.
/// Implementations must not access or modify inventory data.
/// </summary>
public interface IBillDocumentExtractor
{
    /// <summary>
    /// Reads a supplier invoice and returns its extracted information.
    /// </summary>
    /// <param name="document">Readable invoice document stream.</param>
    /// <param name="fileName">Original uploaded file name.</param>
    /// <param name="contentType">Verified document content type.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<BillDocumentExtractionDto> ExtractAsync(
        Stream document,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
}