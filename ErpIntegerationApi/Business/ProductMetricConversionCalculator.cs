using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business;

/// <summary>
/// Resolves product-specific metric conversions.
///
/// ConversionRate always means:
/// 1 FromMetric = ConversionRate ToMetric.
///
/// Inventory quantities are stored in the product's DefaultMetric.
/// </summary>
internal static class ProductMetricConversionCalculator
{
    private const decimal ConversionTolerance = 0.000001m;

    public static decimal GetRateBetweenMetrics(
        MetricEnum fromMetric,
        MetricEnum toMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        ArgumentNullException.ThrowIfNull(conversions);

        ValidateMetric(fromMetric, nameof(fromMetric));
        ValidateMetric(toMetric, nameof(toMetric));

        var graph = BuildValidatedGraph(conversions);
        ValidateGraphConsistency(graph);

        if (fromMetric == toMetric)
            return 1m;

        if (!graph.ContainsKey(fromMetric) ||
            !graph.ContainsKey(toMetric))
        {
            throw CreateMissingConversionException(fromMetric, toMetric);
        }

        var resolvedRates = new Dictionary<MetricEnum, decimal>
        {
            [fromMetric] = 1m
        };

        var queue = new Queue<MetricEnum>();
        queue.Enqueue(fromMetric);

        while (queue.Count > 0)
        {
            var currentMetric = queue.Dequeue();
            var currentRate = resolvedRates[currentMetric];

            foreach (var edge in graph[currentMetric])
            {
                var expectedRate = MultiplyRates(
                    currentRate,
                    edge.Rate);

                if (resolvedRates.TryGetValue(
                        edge.Metric,
                        out var existingRate))
                {
                    if (!AreRatesEquivalent(
                            existingRate,
                            expectedRate))
                    {
                        throw new InvalidOperationException(
                            "Product unit conversions contain contradictory relationships. " +
                            "Review the configured conversion rates before proceeding.");
                    }

                    continue;
                }

                resolvedRates.Add(edge.Metric, expectedRate);
                queue.Enqueue(edge.Metric);
            }
        }

        if (!resolvedRates.TryGetValue(
                toMetric,
                out var conversionRate))
        {
            throw CreateMissingConversionException(
                fromMetric,
                toMetric);
        }

        return conversionRate;
    }

    /// <summary>
    /// Converts a requested metric into the product's default inventory metric.
    /// Preserves the existing method signature for current callers.
    /// </summary>
    public static decimal GetRateToDefaultMetric(
        MetricEnum defaultMetric,
        MetricEnum requestedMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        return GetRateBetweenMetrics(
            requestedMetric,
            defaultMetric,
            conversions);
    }

    /// <summary>
    /// Converts a non-negative quantity between configured metrics.
    /// Zero is supported for inventory calculations.
    /// </summary>
    public static decimal ConvertQuantity(
        decimal quantity,
        MetricEnum fromMetric,
        MetricEnum toMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity cannot be negative.");
        }

        var conversionRate = GetRateBetweenMetrics(
            fromMetric,
            toMetric,
            conversions);

        return MultiplyRates(quantity, conversionRate);
    }

    /// <summary>
    /// Preserves the existing positive-quantity conversion contract.
    /// </summary>
    public static decimal ConvertToDefaultMetric(
        decimal quantity,
        MetricEnum defaultMetric,
        MetricEnum requestedMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");
        }

        return ConvertQuantity(
            quantity,
            requestedMetric,
            defaultMetric,
            conversions);
    }

    private static Dictionary<
        MetricEnum,
        List<(MetricEnum Metric, decimal Rate)>> BuildValidatedGraph(
        IEnumerable<ProductUnitConversion> conversions)
    {
        var graph = new Dictionary<
            MetricEnum,
            List<(MetricEnum Metric, decimal Rate)>>();

        var configuredPairs =
            new HashSet<(MetricEnum From, MetricEnum To)>();

        foreach (var conversion in conversions)
        {
            if (conversion is null)
            {
                throw new InvalidOperationException(
                    "Product unit conversion configuration contains an empty relationship.");
            }

            ValidateMetric(
                conversion.FromMetric,
                nameof(conversion.FromMetric));

            ValidateMetric(
                conversion.ToMetric,
                nameof(conversion.ToMetric));

            if (conversion.FromMetric == conversion.ToMetric)
            {
                throw new InvalidOperationException(
                    "A product cannot have a conversion from a metric to itself.");
            }

            if (conversion.ConversionRate <= 0)
            {
                throw new InvalidOperationException(
                    "Product conversion rates must be greater than zero.");
            }

            if (!configuredPairs.Add(
                    (conversion.FromMetric, conversion.ToMetric)))
            {
                throw new InvalidOperationException(
                    "Product unit conversions contain duplicate relationships.");
            }

            var reverseRate = GetReciprocalRate(
                conversion.ConversionRate);

            AddEdge(
                graph,
                conversion.FromMetric,
                conversion.ToMetric,
                conversion.ConversionRate);

            AddEdge(
                graph,
                conversion.ToMetric,
                conversion.FromMetric,
                reverseRate);
        }

        return graph;
    }

    private static void ValidateGraphConsistency(
        Dictionary<
            MetricEnum,
            List<(MetricEnum Metric, decimal Rate)>> graph)
    {
        var resolvedMetrics = new HashSet<MetricEnum>();

        foreach (var startMetric in graph.Keys)
        {
            if (resolvedMetrics.Contains(startMetric))
                continue;

            var componentRates = new Dictionary<MetricEnum, decimal>
            {
                [startMetric] = 1m
            };

            var queue = new Queue<MetricEnum>();
            queue.Enqueue(startMetric);

            while (queue.Count > 0)
            {
                var currentMetric = queue.Dequeue();
                var currentRate = componentRates[currentMetric];

                foreach (var edge in graph[currentMetric])
                {
                    var expectedRate = MultiplyRates(
                        currentRate,
                        edge.Rate);

                    if (componentRates.TryGetValue(
                            edge.Metric,
                            out var existingRate))
                    {
                        if (!AreRatesEquivalent(
                                existingRate,
                                expectedRate))
                        {
                            throw new InvalidOperationException(
                                "Product unit conversions contain contradictory relationships. " +
                                "Review the configured conversion rates before proceeding.");
                        }

                        continue;
                    }

                    componentRates.Add(
                        edge.Metric,
                        expectedRate);

                    queue.Enqueue(edge.Metric);
                }
            }

            foreach (var metric in componentRates.Keys)
                resolvedMetrics.Add(metric);
        }
    }

    private static void AddEdge(
        Dictionary<
            MetricEnum,
            List<(MetricEnum Metric, decimal Rate)>> graph,
        MetricEnum fromMetric,
        MetricEnum toMetric,
        decimal rate)
    {
        if (!graph.TryGetValue(fromMetric, out var edges))
        {
            edges = [];
            graph.Add(fromMetric, edges);
        }

        edges.Add((toMetric, rate));
    }

    private static decimal GetReciprocalRate(decimal rate)
    {
        try
        {
            var reciprocalRate = checked(1m / rate);

            // Decimal division can underflow to zero for an extremely large
            // configured rate. A zero reverse rate would silently corrupt
            // quantities, so reject it instead of adding an invalid graph edge.
            if (reciprocalRate <= 0)
            {
                throw new InvalidOperationException(
                    "The reverse metric conversion is outside the supported numeric precision.");
            }

            return reciprocalRate;
        }
        catch (OverflowException exception)
        {
            throw new InvalidOperationException(
                "The configured metric conversion exceeds the supported numeric range.",
                exception);
        }
    }

    private static decimal MultiplyRates(
        decimal first,
        decimal second)
    {
        try
        {
            var result = checked(first * second);

            if (first > 0 && second > 0 && result <= 0)
            {
                throw new InvalidOperationException(
                    "The calculated unit conversion is outside the supported numeric precision.");
            }

            if (first < 0 || second < 0)
            {
                throw new InvalidOperationException(
                    "The calculated unit conversion is invalid.");
            }

            return result;
        }
        catch (OverflowException exception)
        {
            throw new InvalidOperationException(
                "The configured metric conversion exceeds the supported numeric range.",
                exception);
        }
    }

    private static bool AreRatesEquivalent(
        decimal first,
        decimal second)
    {
        var difference = Math.Abs(first - second);

        var scale = Math.Max(
            1m,
            Math.Max(Math.Abs(first), Math.Abs(second)));

        return difference <= ConversionTolerance * scale;
    }

    private static void ValidateMetric(
        MetricEnum metric,
        string parameterName)
    {
        if (!Enum.IsDefined(metric))
        {
            throw new ArgumentException(
                $"Unsupported inventory metric: '{metric}'.",
                parameterName);
        }
    }

    private static InvalidOperationException CreateMissingConversionException(
        MetricEnum fromMetric,
        MetricEnum toMetric)
    {
        return new InvalidOperationException(
            $"No valid conversion exists from '{fromMetric}' to '{toMetric}'. " +
            "Configure a verified product unit conversion before proceeding.");
    }
}
