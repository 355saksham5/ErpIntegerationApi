using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class DeleteProductRequestDto
{
    [Required]
    public byte[] RowVersion { get; set; } = [];
}