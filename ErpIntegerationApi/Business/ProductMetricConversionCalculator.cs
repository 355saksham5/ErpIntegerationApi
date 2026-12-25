using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business;

/// <summary>
/// Resolves product-specific metric conversions.
/// ConversionRate means:
/// 1 FromMetric = ConversionRate ToMetric.
/// </summary>
internal static class ProductMetricConversionCalculator
{
    public static decimal GetRateToDefaultMetric(
        MetricEnum defaultMetric,
        MetricEnum requestedMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        ArgumentNullException.ThrowIfNull(conversions);

        if (!Enum.IsDefined(defaultMetric))
            throw new ArgumentException("Invalid default metric.");

        if (!Enum.IsDefined(requestedMetric))
            throw new ArgumentException("Invalid requested metric.");

        if (defaultMetric == requestedMetric)
            return 1m;

        var conversionList = conversions.ToList();

        var graph = new Dictionary<
            MetricEnum,
            List<(MetricEnum Metric, decimal Rate)>>();

        foreach (var conversion in conversionList)
        {
            if (!Enum.IsDefined(conversion.FromMetric) ||
                !Enum.IsDefined(conversion.ToMetric) ||
                conversion.FromMetric == conversion.ToMetric ||
                conversion.ConversionRate <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid product unit conversion configuration.");
            }

            if (!graph.ContainsKey(conversion.FromMetric))
                graph[conversion.FromMetric] = [];

            if (!graph.ContainsKey(conversion.ToMetric))
                graph[conversion.ToMetric] = [];

            graph[conversion.FromMetric].Add(
                (conversion.ToMetric, conversion.ConversionRate));

            graph[conversion.ToMetric].Add(
                (conversion.FromMetric, 1m / conversion.ConversionRate));
        }

        if (!graph.ContainsKey(requestedMetric))
        {
            throw new InvalidOperationException(
                $"No conversion is configured from '{requestedMetric}' " +
                $"to the default unit '{defaultMetric}'.");
        }

        var visited = new HashSet<MetricEnum>
        {
            requestedMetric
        };

        var queue = new Queue<(MetricEnum Metric, decimal Rate)>();

        queue.Enqueue((requestedMetric, 1m));

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (current.Metric == defaultMetric)
                return current.Rate;

            if (!graph.TryGetValue(current.Metric, out var neighbours))
                continue;

            foreach (var edge in neighbours)
            {
                if (!visited.Add(edge.Metric))
                    continue;

                decimal nextRate;

                try
                {
                    nextRate = checked(current.Rate * edge.Rate);
                }
                catch (OverflowException exception)
                {
                    throw new InvalidOperationException(
                        "The configured metric conversion exceeds the supported numeric range.",
                        exception);
                }

                if (nextRate <= 0)
                    throw new InvalidOperationException(
                        "The configured metric conversion is invalid.");

                queue.Enqueue((edge.Metric, nextRate));
            }
        }

        throw new InvalidOperationException(
            $"Cannot convert '{requestedMetric}' to the default unit " +
            $"'{defaultMetric}'. Configure a conversion relationship first.");
    }

    public static decimal ConvertToDefaultMetric(
        decimal quantity,
        MetricEnum defaultMetric,
        MetricEnum requestedMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");

        var conversionRate = GetRateToDefaultMetric(
            defaultMetric,
            requestedMetric,
            conversions);

        return checked(quantity * conversionRate);
    }
}
