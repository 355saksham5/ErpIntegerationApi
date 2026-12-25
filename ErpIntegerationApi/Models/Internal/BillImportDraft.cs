namespace ErpIntegerationApi.Models.Internal;

public sealed class BillImportDraft
{
    public Guid ImportDraftId { get; set; }

    public Guid TenantId { get; set; }

    public Guid TenantUserId { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    // Extracted invoice information.
    public string ExtractionJson { get; set; } = string.Empty;

    // AI product matching suggestions.
    public string MatchingJson { get; set; } = string.Empty;

    // Complete editable preview prepared by the backend.
    public string PreviewJson { get; set; } = string.Empty;

    public BillImportDraftStatus Status { get; set; } =
        BillImportDraftStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public byte[]? RowVersion { get; set; }
}

public enum BillImportDraftStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2,
    Expired = 3
}