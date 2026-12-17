using System.ComponentModel.DataAnnotations;

public sealed class RequestOtpDto
{
    [Required]
    public Guid TenantId { get; set; }

    [Required]
    [StringLength(15, MinimumLength = 10)]
    public string MobileNumber { get; set; } = string.Empty;
}