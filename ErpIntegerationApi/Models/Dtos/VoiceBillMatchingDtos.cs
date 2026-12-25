namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Structured product lines obtained from speech-to-text
/// and interpreted for a sales bill.
/// </summary>
public sealed class VoiceBillMatchingRequestDto
{
    public List<VoiceBillLineRequestDto> Items { get; set; } = [];
}

public sealed class VoiceBillLineRequestDto
{
    public int LineNumber { get; set; }

    public string ProductDescription { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public string? Unit { get; set; }
}

/// <summary>
/// Response containing the original spoken line details
/// and the existing inventory match results.
/// </summary>
public sealed class VoiceBillMatchingResponseDto
{
    public List<VoiceBillLineMatchDto> Items { get; set; } = [];
}

public sealed class VoiceBillLineMatchDto
{
    public int LineNumber { get; set; }

    public string SpokenProductDescription { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public string? RequestedUnit { get; set; }

    /// <summary>
    /// Existing BillProductMatchResultDto from the
    /// supplier invoice product matching workflow.
    /// </summary>
    public BillProductMatchResultDto Match { get; set; } = new();
}