using System.ComponentModel.DataAnnotations;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Validates that a metric string is an exact, supported MetricEnum name.
/// String properties are retained to preserve the existing API JSON contract.
/// Numeric enum values and unsupported aliases are rejected.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ProductMetricEnumValueAttribute : ValidationAttribute
{
    private static readonly HashSet<string> SupportedMetricNames =
        Enum.GetNames<MetricEnum>().ToHashSet(StringComparer.Ordinal);

    public ProductMetricEnumValueAttribute()
        : base($"The metric must be one of: {string.Join(", ", SupportedMetricNames)}.")
    {
    }

    public override bool IsValid(object? value)
    {
        // [Required] is responsible for null/empty validation.
        if (value is null)
        {
            return true;
        }

        return value is string metric &&
               !string.IsNullOrWhiteSpace(metric) &&
               SupportedMetricNames.Contains(metric);
    }
}

/// <summary>
/// Defines a product-specific relationship between two supported metrics.
/// Example: 1 petti = 24 pcs.
/// </summary>
public sealed class ProductUnitConversionDto
{
    /// <summary>
    /// Source metric in the conversion relationship.
    /// Must be an exact MetricEnum name.
    /// </summary>
    [Required]
    [StringLength(50)]
    [ProductMetricEnumValue]
    public string FromMetric { get; set; } = string.Empty;

    /// <summary>
    /// Target metric in the conversion relationship.
    /// Must be an exact MetricEnum name.
    /// </summary>
    [Required]
    [StringLength(50)]
    [ProductMetricEnumValue]
    public string ToMetric { get; set; } = string.Empty;

    /// <summary>
    /// Number of target metric units represented by one source metric unit.
    /// </summary>
    [Range(
        typeof(decimal),
        "0.000001",
        "999999999999.999999")]
    public decimal ConversionRate { get; set; }
}
