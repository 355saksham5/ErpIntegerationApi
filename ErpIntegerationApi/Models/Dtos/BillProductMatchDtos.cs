namespace ErpIntegerationApi.Models.Dtos;

public sealed class BillProductMatchCandidateDto
{
    // Internal matching key; never displayed to the admin.
    public string CandidateKey { get; set; } = string.Empty;

    // Backend-only database reference.
    public string ProductId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string? DefaultMetric { get; set; }

    public List<string> PossibleMetrics { get; set; } = [];

    // Backend-only category reference.
    public Guid? CategoryId { get; set; }

    public string? CategoryName { get; set; }
}

public sealed class BillProductMatchResultDto
{
    public int InvoiceLineIndex { get; set; }

    public string InvoiceProductName { get; set; } = string.Empty;

    public string? SuggestedCandidateKey { get; set; }

    public string? SuggestedProductName { get; set; }

    public decimal Confidence { get; set; }

    public string MatchStatus { get; set; } = "NeedsReview";

    public string MatchReason { get; set; } = string.Empty;

    public List<BillProductMatchAlternativeDto> Alternatives { get; set; } = [];
}

public sealed class BillProductMatchAlternativeDto
{
    // Internal matching key; never displayed to the admin.
    public string CandidateKey { get; set; } = string.Empty;

    // Backend-only database reference.
    public string ProductId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal Confidence { get; set; }

    public string Reason { get; set; } = string.Empty;
}