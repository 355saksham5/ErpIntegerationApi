using System.Text.Json;
using System.Text.Json.Serialization;
using ErpIntegerationApi.Models.Dtos;
using Microsoft.Extensions.Options;

namespace ErpIntegerationApi.Business;

/// <summary>
/// Matches supplier invoice lines against products belonging to the
/// authenticated tenant. This service only suggests matches and
/// never creates or modifies inventory records.
/// </summary>
public sealed class BillProductMatcher : IBillProductMatcher
{
    private const int MaximumAlternatives = 3;
    private const int MaximumReasonLength = 500;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ILlmClient _llmClient;
    private readonly BillProductMatchingOptions _options;
    private readonly ILogger<BillProductMatcher> _logger;

    public BillProductMatcher(
        ILlmClient llmClient,
        IOptions<BillProductMatchingOptions> options,
        ILogger<BillProductMatcher> logger)
    {
        _llmClient = llmClient ?? throw new ArgumentNullException(nameof(llmClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IReadOnlyList<BillProductMatchResultDto>> MatchAsync(
        IReadOnlyCollection<BillDocumentExtractionLineDto> invoiceLines,
        IReadOnlyCollection<BillProductMatchCandidateDto> productCandidates,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(invoiceLines);
        ArgumentNullException.ThrowIfNull(productCandidates);

        cancellationToken.ThrowIfCancellationRequested();
        ValidateOptions();

        var lines = invoiceLines.ToList();
        var candidates = productCandidates.ToList();

        if (lines.Count == 0)
            return Array.Empty<BillProductMatchResultDto>();

        if (candidates.Count == 0)
        {
            return lines.Select((line, index) =>
                CreateUnmatchedResult(
                    index,
                    line.ProductName,
                    "No existing inventory candidates were supplied."))
                .ToList();
        }

        ValidateCandidates(candidates);

        var candidateLookup = candidates.ToDictionary(
            candidate => candidate.CandidateKey,
            StringComparer.Ordinal);

        // Send only fields that are relevant to product identification.
        // Internal database IDs and tenant identifiers are not sent to the AI.
        var compactLines = lines.Select((line, index) => new
        {
            lineIndex = index,
            invoiceProductName = line.ProductName,
            invoiceUnit = line.Unit
        }).ToList();

        var compactCandidates = candidates.Select(candidate => new
        {
            candidateKey = candidate.CandidateKey,
            productName = candidate.ProductName,
            defaultMetric = candidate.DefaultMetric,
            possibleMetrics = candidate.PossibleMetrics,
            category = candidate.CategoryName
        }).ToList();

        const string systemPrompt = """
            You are a product matching assistant for a multi-tenant inventory system.

            Your task is to identify whether each supplier invoice product
            represents an existing product in the supplied inventory candidates.

            Match using semantic meaning, not exact text alone.

            Consider:
            - Product names and their common synonyms.
            - Common abbreviations and spelling variations.
            - Product type and intended use.
            - Unit and metric compatibility.
            - Product category.
            - Meaningful differences in product variants or pack sizes,
              when that information is available in the supplied data.

            Important rules:
            1. Match only against the supplied candidate products.
            2. Never invent candidate keys, product names or product attributes.
            3. Do not match products merely because they belong to the same broad category.
            4. Do not treat different product types or variants as identical.
            5. A unit difference alone does not necessarily mean that products differ.
               Consider whether the units are compatible or represent a conversion.
            6. If multiple candidates are plausible, return the strongest alternatives.
            7. If no candidate is suitable, set noSuitableMatch to true.
            8. If evidence is insufficient, do not force a match.
            9. Confidence must be a decimal between 0 and 1.
            10. Return exactly one result for every invoice line index.
            11. Return valid JSON only, without Markdown fences.

            Expected JSON structure:

            {
              "matches": [
                {
                  "lineIndex": 0,
                  "candidateKey": "PRODUCT_000001",
                  "noSuitableMatch": false,
                  "confidence": 0.95,
                  "reason": "The product name and metric are consistent.",
                  "alternatives": [
                    {
                      "candidateKey": "PRODUCT_000002",
                      "confidence": 0.40,
                      "reason": "Similar category, but product identity is less certain."
                    }
                  ]
                }
              ]
            }
            """;

        var userPrompt = JsonSerializer.Serialize(new
        {
            invoiceLines = compactLines,
            existingProducts = compactCandidates
        });

        string response;

        try
        {
            response = await _llmClient.GetCompletionAsync(
                systemPrompt,
                userPrompt,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AI product matching request failed.");
            throw;
        }

        var aiResponse = DeserializeResponse(response);

        return BuildValidatedResults(
            lines,
            aiResponse,
            candidateLookup);
    }

    private IReadOnlyList<BillProductMatchResultDto> BuildValidatedResults(
        IReadOnlyList<BillDocumentExtractionLineDto> invoiceLines,
        MatchingResponse aiResponse,
        IReadOnlyDictionary<string, BillProductMatchCandidateDto> candidates)
    {
        // Ignore invalid indexes and retain the first result for duplicate indexes.
        var responseByIndex = aiResponse.Matches
            .Where(match =>
                match.LineIndex >= 0 &&
                match.LineIndex < invoiceLines.Count)
            .GroupBy(match => match.LineIndex)
            .ToDictionary(
                group => group.Key,
                group => group.First());

        var results = new List<BillProductMatchResultDto>(
            invoiceLines.Count);

        for (var index = 0; index < invoiceLines.Count; index++)
        {
            var invoiceLine = invoiceLines[index];

            if (!responseByIndex.TryGetValue(index, out var match))
            {
                results.Add(CreateUnmatchedResult(
                    index,
                    invoiceLine.ProductName,
                    "The AI did not return a valid result for this invoice line."));

                continue;
            }

            var confidence = NormalizeConfidence(match.Confidence);

            var alternatives = ValidateAlternatives(
                match.Alternatives,
                candidates,
                match.CandidateKey);

            if (match.NoSuitableMatch)
            {
                results.Add(new BillProductMatchResultDto
                {
                    InvoiceLineIndex = index,
                    InvoiceProductName = invoiceLine.ProductName,
                    Confidence = confidence,
                    MatchStatus = "NewProductCandidate",
                    MatchReason = CleanReason(match.Reason),
                    Alternatives = alternatives
                });

                continue;
            }

            if (string.IsNullOrWhiteSpace(match.CandidateKey) ||
                !candidates.TryGetValue(
                    match.CandidateKey,
                    out var selectedCandidate))
            {
                results.Add(CreateUnmatchedResult(
                    index,
                    invoiceLine.ProductName,
                    "The suggested candidate could not be validated against the supplied tenant inventory."));

                continue;
            }

            var secondBestConfidence = alternatives.Count == 0
                ? 0m
                : alternatives.Max(alternative => alternative.Confidence);

            var confidenceGap = confidence - secondBestConfidence;

            var isConfident =
                confidence >= _options.AutoMatchConfidence &&
                confidenceGap >= _options.MinimumConfidenceGap;

            results.Add(new BillProductMatchResultDto
            {
                InvoiceLineIndex = index,
                InvoiceProductName = invoiceLine.ProductName,
                SuggestedCandidateKey = selectedCandidate.CandidateKey,
                SuggestedProductName = selectedCandidate.ProductName,
                Confidence = confidence,
                MatchStatus = isConfident ? "Matched" : "NeedsReview",
                MatchReason = CleanReason(match.Reason),
                Alternatives = alternatives
            });
        }

        return results;
    }

    private static List<BillProductMatchAlternativeDto> ValidateAlternatives(
        IEnumerable<AlternativeMatch>? alternatives,
        IReadOnlyDictionary<string, BillProductMatchCandidateDto> candidates,
        string? selectedCandidateKey)
    {
        if (alternatives == null)
            return [];

        return alternatives
            .Where(alternative =>
                !string.IsNullOrWhiteSpace(alternative.CandidateKey) &&
                !string.Equals(
                    alternative.CandidateKey,
                    selectedCandidateKey,
                    StringComparison.Ordinal) &&
                candidates.ContainsKey(alternative.CandidateKey))
            .GroupBy(
                alternative => alternative.CandidateKey,
                StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderByDescending(
                alternative => NormalizeConfidence(alternative.Confidence))
            .Take(MaximumAlternatives)
            .Select(alternative =>
            {
                var candidate = candidates[alternative.CandidateKey];

                return new BillProductMatchAlternativeDto
                {
                    CandidateKey = candidate.CandidateKey,
                    ProductId = candidate.ProductId,
                    ProductName = candidate.ProductName,
                    Confidence = NormalizeConfidence(alternative.Confidence),
                    Reason = CleanReason(alternative.Reason)
                };
            })
            .ToList();
    }

    private static MatchingResponse DeserializeResponse(string response)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            throw new InvalidOperationException(
                "AI product matching returned an empty response.");
        }

        var json = ExtractJson(response);

        try
        {
            var result = JsonSerializer.Deserialize<MatchingResponse>(
                json,
                JsonOptions);

            if (result?.Matches == null)
            {
                throw new InvalidOperationException(
                    "AI product matching returned an invalid structure.");
            }

            return result;
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                "AI product matching returned invalid JSON.",
                ex);
        }
    }

    private static string ExtractJson(string response)
    {
        var value = response.Trim();

        if (value.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = value.IndexOf('\n');

            if (firstNewLine >= 0)
                value = value[(firstNewLine + 1)..];

            var closingFence = value.LastIndexOf(
                "```",
                StringComparison.Ordinal);

            if (closingFence >= 0)
                value = value[..closingFence];
        }

        var start = value.IndexOf('{');
        var end = value.LastIndexOf('}');

        if (start < 0 || end < start)
        {
            throw new InvalidOperationException(
                "AI response did not contain a JSON object.");
        }

        return value[start..(end + 1)];
    }

    private static void ValidateCandidates(
        IReadOnlyCollection<BillProductMatchCandidateDto> candidates)
    {
        if (candidates.Any(candidate =>
                string.IsNullOrWhiteSpace(candidate.CandidateKey) ||
                string.IsNullOrWhiteSpace(candidate.ProductId) ||
                string.IsNullOrWhiteSpace(candidate.ProductName)))
        {
            throw new ArgumentException(
                "Every product candidate must have a candidate key, product ID and product name.");
        }

        if (candidates
            .GroupBy(
                candidate => candidate.CandidateKey,
                StringComparer.Ordinal)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Product candidate keys must be unique.");
        }

        if (candidates
            .GroupBy(
                candidate => candidate.ProductId,
                StringComparer.Ordinal)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Product candidate IDs must be unique.");
        }
    }

    private void ValidateOptions()
    {
        if (_options.ReviewConfidence < 0m ||
            _options.ReviewConfidence > 1m ||
            _options.AutoMatchConfidence < 0m ||
            _options.AutoMatchConfidence > 1m ||
            _options.ReviewConfidence > _options.AutoMatchConfidence ||
            _options.MinimumConfidenceGap < 0m ||
            _options.MinimumConfidenceGap > 1m)
        {
            throw new InvalidOperationException(
                "Bill product matching confidence settings must be between 0 and 1, and ReviewConfidence cannot exceed AutoMatchConfidence.");
        }
    }

    private static decimal NormalizeConfidence(decimal confidence)
    {
        return Math.Clamp(confidence, 0m, 1m);
    }

    private static string CleanReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return "No matching explanation was provided.";

        var cleaned = reason.Trim();

        return cleaned.Length <= MaximumReasonLength
            ? cleaned
            : cleaned[..MaximumReasonLength];
    }

    private static BillProductMatchResultDto CreateUnmatchedResult(
        int index,
        string productName,
        string reason)
    {
        return new BillProductMatchResultDto
        {
            InvoiceLineIndex = index,
            InvoiceProductName = productName ?? string.Empty,
            Confidence = 0m,
            MatchStatus = "NeedsReview",
            MatchReason = reason,
            Alternatives = []
        };
    }

    private sealed class MatchingResponse
    {
        [JsonPropertyName("matches")]
        public List<MatchItem> Matches { get; set; } = [];
    }

    private sealed class MatchItem
    {
        [JsonPropertyName("lineIndex")]
        public int LineIndex { get; set; }

        [JsonPropertyName("candidateKey")]
        public string? CandidateKey { get; set; }

        [JsonPropertyName("noSuitableMatch")]
        public bool NoSuitableMatch { get; set; }

        [JsonPropertyName("confidence")]
        public decimal Confidence { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }

        [JsonPropertyName("alternatives")]
        public List<AlternativeMatch> Alternatives { get; set; } = [];
    }

    private sealed class AlternativeMatch
    {
        [JsonPropertyName("candidateKey")]
        public string CandidateKey { get; set; } = string.Empty;

        [JsonPropertyName("confidence")]
        public decimal Confidence { get; set; }

        [JsonPropertyName("reason")]
        public string? Reason { get; set; }
    }
}
