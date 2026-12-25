using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

public sealed class UpdateProductRequestDto
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string DefaultMetric { get; set; } = "pcs";

    public List<string> PossibleMetrics { get; set; } = [];

    /// <summary>
    /// Null means conversion definitions were not supplied.
    /// An empty list means all conversion definitions should be removed.
    /// </summary>
    public List<ProductUnitConversionDto>? UnitConversions { get; set; }

    public string? ImagePath { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal ReorderQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    [Required]
    public byte[] RowVersion { get; set; } = [];
}