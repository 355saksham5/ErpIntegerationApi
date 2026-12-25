using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business;

public sealed class VoiceBillMatchingService : IVoiceBillMatchingService
{
    private readonly IBillProductMatcher _matcher;
    private readonly IProductRepository _productRepository;
    private readonly ITenantContext _tenantContext;

    public VoiceBillMatchingService(
        IBillProductMatcher matcher,
        IProductRepository productRepository,
        ITenantContext tenantContext)
    {
        _matcher = matcher ?? throw new ArgumentNullException(nameof(matcher));
        _productRepository = productRepository
            ?? throw new ArgumentNullException(nameof(productRepository));
        _tenantContext = tenantContext
            ?? throw new ArgumentNullException(nameof(tenantContext));
    }

    public async Task<VoiceBillMatchingResponseDto> MatchAsync(
        VoiceBillMatchingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Items == null || request.Items.Count == 0)
        {
            throw new ArgumentException(
                "At least one spoken product line is required.",
                nameof(request));
        }

        if (request.Items.Count > 100)
        {
            throw new ArgumentException(
                "A maximum of 100 product lines can be matched at once.",
                nameof(request));
        }

        var tenantId = _tenantContext.TenantId;

        // Only active products belonging to the authenticated tenant
        // are made available to the matcher.
        var products = (await _productRepository.GetAllAsync(tenantId))
            .Where(product =>
                product.TenantId == tenantId &&
                product.IsActive)
            .ToList();

        var candidateLookup =
            new Dictionary<string, string>(StringComparer.Ordinal);

        var candidates = new List<BillProductMatchCandidateDto>();

        for (var index = 0; index < products.Count; index++)
        {
            var product = products[index];
            var candidateKey = $"VOICE_PRODUCT_{index + 1:D6}";

            candidateLookup.Add(candidateKey, product.ProductId);

            candidates.Add(new BillProductMatchCandidateDto
            {
                CandidateKey = candidateKey,
                ProductId = product.ProductId,
                ProductName = product.Name,
                DefaultMetric = product.DefaultMetric.ToString(),
                PossibleMetrics = product.PossibleMetrics
                    .Select(metric => metric.ToString())
                    .ToList()
            });
        }

        var extractionLines = request.Items
            .Select(item => new BillDocumentExtractionLineDto
            {
                LineNumber = item.LineNumber,
                ProductName = item.ProductDescription.Trim(),
                Quantity = item.Quantity,
                Unit = item.Unit?.Trim()
            })
            .ToList();

        for (var index = 0; index < request.Items.Count; index++)
        {
            var item = request.Items[index];

            if (string.IsNullOrWhiteSpace(item.ProductDescription))
            {
                throw new ArgumentException(
                    $"Product description is required for line {index + 1}.",
                    nameof(request));
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentException(
                    $"Quantity must be greater than zero for line {index + 1}.",
                    nameof(request));
            }
        }

        var matches = await _matcher.MatchAsync(
            extractionLines,
            candidates,
            cancellationToken);

        var matchLookup = matches
            .Where(match =>
                match.InvoiceLineIndex >= 0 &&
                match.InvoiceLineIndex < request.Items.Count)
            .GroupBy(match => match.InvoiceLineIndex)
            .ToDictionary(group => group.Key, group => group.First());

        var response = new VoiceBillMatchingResponseDto();

        for (var index = 0; index < request.Items.Count; index++)
        {
            var spokenLine = request.Items[index];

            matchLookup.TryGetValue(index, out var match);

            var lineResult = new VoiceBillLineMatchDto
            {
                LineNumber = spokenLine.LineNumber > 0
                    ? spokenLine.LineNumber
                    : index + 1,

                SpokenProductDescription = spokenLine.ProductDescription,
                Quantity = spokenLine.Quantity,
                RequestedUnit = spokenLine.Unit,
                Match = match ?? new BillProductMatchResultDto
                {
                    InvoiceLineIndex = index,
                    InvoiceProductName = spokenLine.ProductDescription,
                    MatchStatus = "NeedsReview",
                    MatchReason = "No matching result was returned."
                }
            };

            // Validate the suggested candidate key against this request's
            // tenant-specific candidate list. Never trust an AI-supplied ID.
            if (match != null &&
                string.Equals(
                    match.MatchStatus,
                    "Matched",
                    StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(match.SuggestedCandidateKey) ||
                    !candidateLookup.ContainsKey(match.SuggestedCandidateKey))
                {
                    lineResult.Match.MatchStatus = "NeedsReview";
                    lineResult.Match.SuggestedCandidateKey = null;
                    lineResult.Match.SuggestedProductName = null;
                    lineResult.Match.MatchReason =
                        "The suggested product could not be validated against tenant inventory.";
                }
            }

            response.Items.Add(lineResult);
        }

        return response;
    }
}
