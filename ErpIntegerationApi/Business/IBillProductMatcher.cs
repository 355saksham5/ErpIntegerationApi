using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

public interface IBillProductMatcher
{
    /// <summary>
    /// Matches extracted supplier invoice lines against products
    /// already available in the authenticated tenant's inventory.
    ///
    /// This method only suggests matches. It must never create,
    /// update, or modify inventory records.
    /// </summary>
    Task<IReadOnlyList<BillProductMatchResultDto>> MatchAsync(
        IReadOnlyCollection<BillDocumentExtractionLineDto> invoiceLines,
        IReadOnlyCollection<BillProductMatchCandidateDto> productCandidates,
        CancellationToken cancellationToken = default);
}