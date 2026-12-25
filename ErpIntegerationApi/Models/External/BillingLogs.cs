namespace ErpIntegerationApi.Models.External;

internal class BillingLogs
{
    public Guid BillingLogId { get; set; }

    public Guid TenantId { get; set; }

    public string BillId { get; set; } = string.Empty;

    // Null when the customer is entered independently
    // and is not associated with a registered tenant user.
    public Guid? TenantUserId { get; set; }

    public string BillData { get; set; } = string.Empty;

    // Identifies the original create request and prevents duplicate bills on retries.
    public Guid? RequestId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}