using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Represents a complete product inventory update request.
/// Product, margin and batch information are submitted together.
/// </summary>
public sealed class UpdateProductInventoryRequestDto
{
    [Required]
    public UpdateProductRequestDto Product { get; set; } = new();

    [Required]
    public MarginDataRequestDto Margins { get; set; } = new();

    public List<UpdateProductBatchInventoryRequestDto> Batches { get; set; } = [];
}