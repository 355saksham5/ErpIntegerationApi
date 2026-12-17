using System.ComponentModel.DataAnnotations;

public sealed class VerifyOtpDto
{
    [Required]
    public Guid TenantId { get; set; }

    [Required]
    [StringLength(15, MinimumLength = 10)]
    public string MobileNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{6}$")]
    public string Otp { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string DeviceId { get; set; } = string.Empty;

    [StringLength(150)]
    public string? DeviceName { get; set; }

    [StringLength(30)]
    public string? Platform { get; set; }
}