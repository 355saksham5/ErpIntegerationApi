namespace ErpIntegerationApi.Models.Internal;

public sealed class UserDeviceSession
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string DeviceId { get; set; } = string.Empty;

    public string? DeviceName { get; set; }

    public string? Platform { get; set; }

    public byte[] RefreshTokenHash { get; set; } = [];

    public Guid TokenFamilyId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime LastSeenAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime IdleExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }
}