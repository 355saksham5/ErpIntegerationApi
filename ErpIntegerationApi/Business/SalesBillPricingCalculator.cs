using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business;

internal static class SalesBillPricingCalculator
{
    public static SalesBillPricingResult Calculate(
        IEnumerable<decimal> batchCostPrices,
        MarginData productMargins,
        UserTypeEnum customerType)
    {
        ArgumentNullException.ThrowIfNull(batchCostPrices);
        ArgumentNullException.ThrowIfNull(productMargins);

        var costPrices = batchCostPrices.ToList();

        if (costPrices.Count == 0)
        {
            throw new InvalidOperationException(
                "At least one batch cost price is required.");
        }

        if (costPrices.Any(price => price < 0))
        {
            throw new InvalidOperationException(
                "Batch cost price cannot be negative.");
        }

        var highestCostPrice = costPrices.Max();
        var marginPercent = GetMargin(productMargins, customerType);

        if (marginPercent < 0 || marginPercent > 100)
        {
            throw new InvalidOperationException(
                "Product margin must be between 0 and 100 percent.");
        }

        var sellingPrice = decimal.Round(
            highestCostPrice * (1 + marginPercent / 100m),
            2,
            MidpointRounding.AwayFromZero);

        return new SalesBillPricingResult
        {
            CostPrice = highestCostPrice,
            MarginPercent = marginPercent,
            SellingPrice = sellingPrice
        };
    }

    private static decimal GetMargin(
        MarginData margins,
        UserTypeEnum customerType)
    {
        return customerType switch
        {
            UserTypeEnum.Admin => margins.MarginAdmin ?? 0m,
            UserTypeEnum.Salesman => margins.MarginSalesman ?? 0m,
            UserTypeEnum.DiamondRetailer => margins.MarginDiamondRetailer ?? 0m,
            UserTypeEnum.GoldRetailer => margins.MarginGoldRetailer ?? 0m,
            UserTypeEnum.SilverRetailer => margins.MarginSilverRetailer ?? 0m,
            UserTypeEnum.Customer => margins.MarginCustomer ?? 0m,

            _ => throw new InvalidOperationException(
                "Unsupported customer type for sales billing.")
        };
    }
}

internal sealed class SalesBillPricingResult
{
    public decimal CostPrice { get; init; }

    public decimal MarginPercent { get; init; }

    public decimal SellingPrice { get; init; }
}
