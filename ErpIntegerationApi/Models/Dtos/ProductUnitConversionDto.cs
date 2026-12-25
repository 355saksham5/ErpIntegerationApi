using System.ComponentModel.DataAnnotations;

namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Defines a product-specific relationship between two metrics.
/// Example: 1 petti = 24 pcs.
/// </summary>
public sealed class ProductUnitConversionDto
{
    [Required]
    [StringLength(50)]
    public string FromMetric { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string ToMetric { get; set; } = string.Empty;

    [Range(
        typeof(decimal),
        "0.000001",
        "999999999999.999999")]
    public decimal ConversionRate { get; set; }
}