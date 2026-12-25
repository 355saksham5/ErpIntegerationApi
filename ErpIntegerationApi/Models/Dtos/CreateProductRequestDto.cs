using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class CreateProductRequestDto
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string DefaultMetric { get; set; } = "pcs";

    public List<string> PossibleMetrics { get; set; } = [];

    public List<ProductUnitConversionDto> UnitConversions { get; set; } = [];

    public string? ImagePath { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal ReorderQuantity { get; set; }

    public bool IsActive { get; set; } = true;
}