using ErpIntegerationApi.Models.Internal;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ErpIntegerationApi.Models.Dtos;

// ======================================================
// INVENTORY ONBOARDING PREVIEW
// ======================================================

public sealed class BillImportPreviewDto
{
    // Internal correlation value. Never display to admin.
    public Guid ImportId { get; set; }

    // Uploaded document metadata.
    public string FileName { get; set; } = string.Empty;

    // Document-wide interpretation and extraction context.
    public BillDocumentContextDto DocumentContext { get; set; } = new();

    // Original extracted inventory lines.
    public List<BillImportInvoiceLineDto> InvoiceLines { get; set; } = [];

    public List<BillImportExistingProductDto> ExistingProducts { get; set; } = [];

    public List<BillImportNewProductDto> NewProducts { get; set; } = [];

    public BillImportSummaryDto Summary { get; set; } = new();

    public List<BillImportValidationMessageDto> ValidationMessages { get; set; } = [];
}

// ======================================================
// EXISTING PRODUCT INVENTORY PREVIEW
// ======================================================

public sealed class BillImportExistingProductDto
{
    // Internal correlation values. Never display to admin.
    public Guid ItemId { get; set; }

    public string ProductId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    // Canonical inventory metric configuration for the matched tenant product.
    [Required]
    [MetricEnumValue]
    public string DefaultMetric { get; set; } = string.Empty;

    [Required]
    [MetricEnumList]
    public List<string> PossibleMetrics { get; set; } = [];

    public string MatchStatus { get; set; } = "Existing";

    public decimal? MatchConfidence { get; set; }

    public string? MatchReason { get; set; }

    public List<BillImportProductMatchAlternativeDto> MatchAlternatives { get; set; } = [];

    // Existing margins are loaded from the database for reference only.
    // Supplier onboarding must never modify existing product margins.
    public BillImportMarginDto Margins { get; set; } = new();

    public List<BillImportExistingBatchDto> Batches { get; set; } = [];

    public List<BillImportValidationMessageDto> ValidationMessages { get; set; } = [];
}

// ======================================================
// BATCH PREVIEW
// ======================================================

public sealed class BillImportExistingBatchDto
{
    // Internal correlation value. Never display to admin.
    public Guid ItemId { get; set; }

    // Internal reference. Null for every new supplier batch.
    public Guid? ExistingBatchId { get; set; }

    public bool IsNewBatch { get; set; }

    public int InvoiceLineNumber { get; set; }

    public string? InvoiceProductName { get; set; }

    // Stock comparison.
    public decimal BeforeStockQuantity { get; set; }

    public decimal InvoiceQuantity { get; set; }

    // Canonical metric printed on the supplier invoice.
    [Required]
    [MetricEnumValue]
    public string InvoiceMetric { get; set; } = string.Empty;

    // Canonical product metric in which inventory stock is maintained.
    [Required]
    [MetricEnumValue]
    public string InventoryMetric { get; set; } = string.Empty;

    // Backend-calculated conversion from InvoiceMetric to InventoryMetric.
    [Range(typeof(decimal), "0.000001", "999999999999.999999")]
    public decimal ConversionRateToInventoryMetric { get; set; } = 1m;

    // Backend-calculated quantity in InventoryMetric.
    [Range(typeof(decimal), "0", "999999999999.999999")]
    public decimal ConvertedQuantity { get; set; }

    // Verified, NotRequired or RequiresReview.
    [Required]
    public string ConversionStatus { get; set; } = "NotRequired";

    public decimal AfterStockQuantity { get; set; }

    // Purchase date comparison.
    public DateTime? BeforePurchaseDate { get; set; }

    public DateTime? InvoicePurchaseDate { get; set; }

    public DateTime? AfterPurchaseDate { get; set; }

    // Expiry date comparison.
    public DateTime? BeforeExpiryDate { get; set; }

    public DateTime? InvoiceExpiryDate { get; set; }

    public DateTime? AfterExpiryDate { get; set; }

    // Weight comparison.
    public decimal? BeforeWeight { get; set; }

    public decimal? InvoiceWeight { get; set; }

    public decimal? AfterWeight { get; set; }

    public string? WeightUnit { get; set; }

    // Legacy extraction details retained for backend compatibility only.
    [JsonIgnore]
    public decimal? PackQuantity { get; set; }

    [JsonIgnore]
    public string? PackUnit { get; set; }

    [JsonIgnore]
    public string? MetricRelationship { get; set; }

    [JsonIgnore]
    public string? PackagingEvidence { get; set; }

    [JsonIgnore]
    public decimal? PackagingConfidence { get; set; }

    // MRP comparison.
    public decimal? BeforeMrp { get; set; }

    public decimal? InvoiceMrp { get; set; }

    public decimal? AfterMrp { get; set; }

    // Cost price comparison.
    public decimal? BeforeCostPrice { get; set; }

    public decimal? InvoiceCostPrice { get; set; }

    public decimal? AfterCostPrice { get; set; }

    // Internal concurrency values. Never display to admin.
    public byte[]? BatchRowVersion { get; set; }

    public byte[]? StockRowVersion { get; set; }

    public List<BillImportValidationMessageDto> ValidationMessages { get; set; } = [];
}

// ======================================================
// NEW PRODUCT / MATCH REVIEW PREVIEW
// ======================================================

public sealed class BillImportNewProductDto
{
    // Internal correlation value. Never display to admin.
    public Guid ItemId { get; set; }

    public int InvoiceLineNumber { get; set; }

    public string ExtractedProductName { get; set; } = string.Empty;

    // Product setup fields.
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [MetricEnumValue]
    public string DefaultMetric { get; set; } = "pcs";

    [Required]
    [MetricEnumList]
    public List<string> PossibleMetrics { get; set; } = [];

    /// <summary>
    /// Product-specific conversions from each additional metric to the default metric.
    /// BaseQuantity represents how many default units are contained in one selected unit.
    /// </summary>
    public List<ProductUnitConversionDto> UnitConversions { get; set; } = [];

    public string? CategoryName { get; set; }

    public decimal? CategoryConfidence { get; set; }

    public string? CategoryEvidence { get; set; }

    // Internal category reference. Never display to admin.
    public Guid? CategoryId { get; set; }

    public decimal ReorderQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    // Product matching information.
    // Matched, NeedsReview or NewProductCandidate.
    public string MatchStatus { get; set; } = "NeedsReview";

    // Expected range: 0 to 1.
    public decimal MatchConfidence { get; set; }

    public string? SuggestedCandidateKey { get; set; }

    // Backend reference only.
    public string? SuggestedProductId { get; set; }

    public string? MatchReason { get; set; }

    public List<BillImportProductMatchAlternativeDto> MatchAlternatives { get; set; } = [];

    // Initial inventory and batch information.
    public decimal InitialQuantity { get; set; }

    // Canonical metric in which the supplier invoice quantity was supplied.
    [Required]
    [MetricEnumValue]
    public string InitialMetric { get; set; } = string.Empty;

    // Backend-calculated conversion from InitialMetric to DefaultMetric.
    [Range(typeof(decimal), "0.000001", "999999999999.999999")]
    public decimal InitialConversionRateToDefaultMetric { get; set; } = 1m;

    [Range(typeof(decimal), "0", "999999999999.999999")]
    public decimal ConvertedInitialQuantity { get; set; }

    // Verified, NotRequired or RequiresReview.
    [Required]
    public string InitialConversionStatus { get; set; } = "NotRequired";

    public decimal? Weight { get; set; }

    public string? WeightUnit { get; set; }

    // Legacy extraction details retained for backend compatibility only.
    [JsonIgnore]
    public decimal? PackQuantity { get; set; }

    [JsonIgnore]
    public string? PackUnit { get; set; }

    [JsonIgnore]
    public string? MetricRelationship { get; set; }

    [JsonIgnore]
    public string? PackagingEvidence { get; set; }

    [JsonIgnore]
    public decimal? PackagingConfidence { get; set; }

    public DateTime? PurchaseDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public decimal? Mrp { get; set; }

    public decimal CostPrice { get; set; }

    // Required only when creating a genuinely new product.
    public BillImportMarginDto Margins { get; set; } = new();

    public List<BillImportValidationMessageDto> ValidationMessages { get; set; } = [];
}

// ======================================================
// PRODUCT MATCH ALTERNATIVES
// ======================================================

public sealed class BillImportProductMatchAlternativeDto
{
    public string CandidateKey { get; set; } = string.Empty;

    // Backend-only reference to a tenant inventory product.
    public string ProductId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    // Canonical inventory metric configuration for this candidate product.
    [Required]
    [MetricEnumValue]
    public string DefaultMetric { get; set; } = string.Empty;

    [Required]
    [MetricEnumList]
    public List<string> PossibleMetrics { get; set; } = [];

    // Expected range: 0 to 1.
    public decimal Confidence { get; set; }

    public string Reason { get; set; } = string.Empty;
}

// ======================================================
// PRODUCT MARGINS
// ======================================================

public sealed class BillImportMarginDto
{
    [Range(typeof(decimal), "0", "100")]
    public decimal MarginAdmin { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal MarginSalesman { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal MarginDiamondRetailer { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal MarginGoldRetailer { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal MarginSilverRetailer { get; set; }

    [Range(typeof(decimal), "0", "100")]
    public decimal MarginCustomer { get; set; }
}

// ======================================================
// DATABASE-ALIGNED INVOICE LINE
// ======================================================

public sealed class BillImportInvoiceLineDto
{
    public int LineNumber { get; set; }

    // Original name from supplier invoice.
    public string ProductName { get; set; } = string.Empty;

    // Total physical quantity including identified free quantity.
    public decimal Quantity { get; set; }

    [Required]
    [MetricEnumValue]
    public string Unit { get; set; } = string.Empty;

    public DateTime? PurchaseDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public decimal? Weight { get; set; }

    public string? WeightUnit { get; set; }

    public string? CategoryName { get; set; }

    public decimal? CategoryConfidence { get; set; }

    public string? CategoryEvidence { get; set; }

    // Legacy extraction details retained for backend compatibility only.
    [JsonIgnore]
    public decimal? PackQuantity { get; set; }

    [JsonIgnore]
    public string? PackUnit { get; set; }

    [JsonIgnore]
    public string? MetricRelationship { get; set; }

    [JsonIgnore]
    public string? PackagingEvidence { get; set; }

    [JsonIgnore]
    public decimal? PackagingConfidence { get; set; }

    public decimal? Mrp { get; set; }

    public decimal? CostPrice { get; set; }

    public List<string> Warnings { get; set; } = [];
}

// ======================================================
// IMPORT SUMMARY
// ======================================================

public sealed class BillImportSummaryDto
{
    public int TotalInvoiceItems { get; set; }

    public int ExistingProducts { get; set; }

    public int NewProducts { get; set; }

    public int NewBatches { get; set; }

    // Retained for compatibility with the existing preview UI.
    // Supplier onboarding does not update existing batches.
    public int UpdatedBatches { get; set; }

    public int ItemsNeedingReview { get; set; }

    public int ValidationErrors { get; set; }

    public int ValidationWarnings { get; set; }
}

// ======================================================
// VALIDATION
// ======================================================

public sealed class BillImportValidationMessageDto
{
    public string Code { get; set; } = string.Empty;

    // Error, Warning or Info.
    public string Severity { get; set; } = "Warning";

    public string Message { get; set; } = string.Empty;

    // Internal correlation value.
    public Guid? ItemId { get; set; }

    public string? Field { get; set; }
}

// ======================================================
// ADMIN APPROVAL
// ======================================================

public sealed class ConfirmBillImportRequestDto
{
    [Required]
    public Guid ImportId { get; set; }

    public List<ConfirmExistingProductImportDto> ExistingProducts { get; set; } = [];

    public List<ConfirmNewProductImportDto> NewProducts { get; set; } = [];
}

// ======================================================
// EXISTING PRODUCT CONFIRMATION
// ======================================================

public sealed class ConfirmExistingProductImportDto
{
    public Guid ItemId { get; set; }

    // Backend validates against the saved preview and tenant.
    public string ProductId { get; set; } = string.Empty;

    /// <summary>
    /// Canonical metrics approved by the admin for this existing product.
    /// The default inventory metric must remain included. The backend validates
    /// and persists additions in the same transaction as the bill import.
    /// </summary>
    public List<string> PossibleMetrics { get; set; } = [];

    // Retained for request compatibility.
    // The confirmation service must ignore this field.
    // Existing product margins are never modified by onboarding.
    public BillImportMarginDto? Margins { get; set; }

    /// <summary>
    /// Explicit conversion rules approved by the admin for this existing product.
    /// The backend must validate these rules against the tenant-owned product,
    /// reject conflicting or duplicate relationships, and persist them in the
    /// same transaction as the bill import before calculating stock quantities.
    /// No conversion rate may be inferred by the AI or frontend.
    /// </summary>
    public List<ProductUnitConversionDto> UnitConversions { get; set; } = [];

    public List<ConfirmBatchImportDto> Batches { get; set; } = [];
}

// ======================================================
// NEW BATCH CONFIRMATION
// ======================================================

public sealed class ConfirmBatchImportDto
{
    public Guid ItemId { get; set; }

    // Must remain null for supplier onboarding.
    // Backend rejects attempts to update existing batches.
    public Guid? ExistingBatchId { get; set; }

    [Range(typeof(decimal), "0.000001", "999999999")]
    public decimal InvoiceQuantity { get; set; }

    // Canonical supplier invoice metric. Stock is persisted in the product default metric.
    [Required]
    [MetricEnumValue]
    public string InvoiceMetric { get; set; } = string.Empty;

    public DateTime? PurchaseDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal? Weight { get; set; }

    [Range(typeof(decimal), "0.000001", "999999999")]
    public decimal Mrp { get; set; }

    [Range(typeof(decimal), "0.000001", "999999999")]
    public decimal CostPrice { get; set; }

    // Internal concurrency values.
    public byte[]? BatchRowVersion { get; set; }

    public byte[]? StockRowVersion { get; set; }
}

// ======================================================
// NEW PRODUCT CONFIRMATION
// ======================================================

public sealed class ConfirmNewProductImportDto
{
    public Guid ItemId { get; set; }

    // NewProduct or ExistingProduct.
    // ExistingProduct means the admin selected an existing
    // tenant product for this invoice line.
    public string Resolution { get; set; } = "NewProduct";

    // Required when Resolution is ExistingProduct.
    public string? SelectedProductId { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [MetricEnumValue]
    public string DefaultMetric { get; set; } = "pcs";

    [Required]
    [MetricEnumList]
    public List<string> PossibleMetrics { get; set; } = [];

    /// <summary>
    /// Product-specific conversions from each additional metric to the default metric.
    /// BaseQuantity represents how many default units are contained in one selected unit.
    /// </summary>
    public List<ProductUnitConversionDto> UnitConversions { get; set; } = [];

    [Required]
    public Guid CategoryId { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal ReorderQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(typeof(decimal), "0.000001", "999999999")]
    public decimal InitialQuantity { get; set; }

    // Original invoice unit for the initial quantity.
    [Required]
    [MetricEnumValue]
    public string InitialMetric { get; set; } = string.Empty;

    public DateTime? PurchaseDate { get; set; }

    public DateTime? ExpiryDate { get; set; }

    [Range(typeof(decimal), "0", "999999999")]
    public decimal? Weight { get; set; }

    [Range(typeof(decimal), "0.000001", "999999999")]
    public decimal Mrp { get; set; }

    [Range(typeof(decimal), "0.000001", "999999999")]
    public decimal CostPrice { get; set; }

    // Margins are required only for genuinely new products.
    [Required]
    public BillImportMarginDto Margins { get; set; } = new();
}


/// <summary>
/// Validates that a string is an exact canonical name from MetricEnum.
/// Keeps the existing string-based JSON API contract while preventing
/// unsupported or numeric metric values from entering API models.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MetricEnumValueAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not string metricName || string.IsNullOrWhiteSpace(metricName))
            return false;

        return Enum.GetNames<MetricEnum>().Contains(
            metricName,
            StringComparer.Ordinal);
    }

    public override string FormatErrorMessage(string name)
    {
        var supportedMetrics = string.Join(", ", Enum.GetNames<MetricEnum>());
        return $"{name} must be one of the supported inventory metrics: {supportedMetrics}.";
    }
}

/// <summary>
/// Validates that every string in a metric collection is an exact canonical
/// MetricEnum name and that the collection contains no duplicates.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class MetricEnumListAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is not IEnumerable<string> metrics)
            return value is null;

        var allowedMetrics = new HashSet<string>(
            Enum.GetNames<MetricEnum>(),
            StringComparer.Ordinal);

        var suppliedMetrics = metrics.ToList();

        return suppliedMetrics.All(metric =>
                   !string.IsNullOrWhiteSpace(metric) &&
                   allowedMetrics.Contains(metric))
               && suppliedMetrics.Distinct(StringComparer.Ordinal).Count()
                   == suppliedMetrics.Count;
    }

    public override string FormatErrorMessage(string name)
    {
        var supportedMetrics = string.Join(", ", Enum.GetNames<MetricEnum>());
        return $"{name} must contain unique values from the supported inventory metrics: {supportedMetrics}.";
    }
}
