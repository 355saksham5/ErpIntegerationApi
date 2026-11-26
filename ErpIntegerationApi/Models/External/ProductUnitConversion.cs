using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.External
{
    internal class ProductUnitConversion
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string ProductId { get; set; } = string.Empty;
        public MetricEnum FromMetric { get; set; }
        public MetricEnum ToMetric { get; set; }
        public decimal ConversionRate { get; set; }
    }
}
