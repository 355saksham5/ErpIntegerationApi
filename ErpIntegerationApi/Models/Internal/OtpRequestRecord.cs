namespace ErpIntegerationApi.Models.Internal;

public sealed class OtpRequestRecord
{
    public Guid Id { get; set; }

    public string MobNo { get; set; } = string.Empty;

    public byte[] CodeHash { get; set; } = [];

    public Guid CodeSalt { get; set; }

    public string Channel { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public int Attempts { get; set; }

    public int MaxAttempts { get; set; }

    public DateTime? ConsumedAtUtc { get; set; }
    public Guid TenantId { get; set; }

    public string DeliveryStatus { get; set; } = string.Empty;
}