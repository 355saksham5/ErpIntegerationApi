namespace ErpIntegerationApi.Models.Dtos;

public sealed class BillProductMatchingOptions
{
    public const string SectionName = "BillProductMatching";

    /// <summary>
    /// Minimum confidence required for an automatic match suggestion.
    /// </summary>
    public decimal AutoMatchConfidence { get; set; } = 0.90m;

    /// <summary>
    /// Matches below this confidence require admin review.
    /// </summary>
    public decimal ReviewConfidence { get; set; } = 0.65m;

    /// <summary>
    /// Minimum difference between the best and second-best candidate
    /// required to avoid an ambiguous match.
    /// </summary>
    public decimal MinimumConfidenceGap { get; set; } = 0.15m;
}