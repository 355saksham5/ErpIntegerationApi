using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class UpdateCategoryRequestDto
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? ImagePath { get; set; }

    public bool IsActive { get; set; }

    [Required]
    public byte[] RowVersion { get; set; } = [];
}