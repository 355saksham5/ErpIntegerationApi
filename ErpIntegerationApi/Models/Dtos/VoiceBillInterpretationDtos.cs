namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Raw text produced by browser speech recognition,
/// or entered manually by the admin.
/// </summary>
public sealed class VoiceBillInterpretationRequestDto
{
    public string Transcript { get; set; } = string.Empty;

    /// <summary>
    /// Optional language hint: en, hi, or auto.
    /// Mixed Hindi-English speech is supported.
    /// </summary>
    public string Language { get; set; } = "auto";
}

/// <summary>
/// Structured interpretation of the user's billing instruction.
/// This contains no database IDs or pricing information.
/// </summary>
public sealed class VoiceBillInterpretationResponseDto
{
    public List<VoiceBillInterpretedLineDto> Items { get; set; } = [];

    public List<string> Warnings { get; set; } = [];
}

public sealed class VoiceBillInterpretedLineDto
{
    public int LineNumber { get; set; }

    /// <summary>
    /// Product description exactly as understood from the instruction.
    /// Inventory matching happens separately.
    /// </summary>
    public string ProductDescription { get; set; } = string.Empty;

    /// <summary>
    /// Quantity explicitly understood from the instruction.
    /// Null means the quantity was not clear.
    /// </summary>
    public decimal? Quantity { get; set; }

    /// <summary>
    /// Unit explicitly understood from the instruction.
    /// Null means the unit was not clear.
    /// </summary>
    public string? Unit { get; set; }

    public List<string> Warnings { get; set; } = [];
}