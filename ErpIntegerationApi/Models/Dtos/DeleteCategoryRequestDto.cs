using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class DeleteCategoryRequestDto
{
    [Required]
    public byte[] RowVersion { get; set; } = [];
}