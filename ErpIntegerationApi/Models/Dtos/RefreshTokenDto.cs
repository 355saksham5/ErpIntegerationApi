using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class RefreshTokenDto
{
    [Required]
    public Guid TenantId { get; set; }
}