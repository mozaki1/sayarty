using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;

namespace Sayarty.Domain.Services;

public sealed record FairPriceValuation(int EstimatedFairPriceUsd, DealBadge Badge);

public interface IFairPriceEngine
{
    FairPriceValuation Evaluate(CarListing car, int cleanlinessScore);
}

/// <summary>
/// Pure Domain Service: Closed Iraqi Fair-Price & "Loqta" Valuation Engine (تقييم السعر العادل).
/// Swappable via IFairPriceEngine for a V2 ML pricing model without modifying callers (OCP/DIP).
/// </summary>
public sealed class FairPriceEngine : IFairPriceEngine
{
    private static readonly Dictionary<string, int> ModelBase2021GccUsd = new(StringComparer.OrdinalIgnoreCase)
    {
        ["land_cruiser"] = 67000,
        ["lx570"] = 84000,
        ["patrol"] = 58000,
        ["tahoe"] = 52000,
        ["prado"] = 45000,
        ["grand_cherokee"] = 33000,
        ["santafe"] = 31500,
        ["sorento"] = 31000,
        ["hilux"] = 34000,
        ["rav4"] = 29500,
        ["camry"] = 27000,
        ["tucson"] = 25500,
        ["sportage"] = 24000,
        ["charger"] = 25000,
        ["challenger"] = 26500,
        ["300"] = 23000,
        ["k5"] = 23500,
        ["sonata"] = 22500,
        ["altima"] = 20000,
        ["malibu"] = 18500,
        ["corolla"] = 18000,
        ["elantra"] = 17500,
        ["cerato"] = 17000,
        ["sentra"] = 15500
    };

    public FairPriceValuation Evaluate(CarListing car, int cleanlinessScore)
    {
        int basePrice = ModelBase2021GccUsd.GetValueOrDefault(car.ModelKey, 22000);

        int yearDiff = car.Year - 2021;
        double yearMultiplier = Math.Pow(1.075, yearDiff);

        double importMultiplier = car.ImportSpec switch
        {
            ImportSpec.OfficialDealer => 1.05,
            ImportSpec.Gcc => 1.00,
            ImportSpec.Korea => 0.92,
            ImportSpec.Canada => 0.87,
            ImportSpec.Us => 0.82,
            _ => 0.90
        };

        double plateMultiplier = car.IsManifestOnly ? 0.88 : car.PlateCityKey switch
        {
            "baghdad" => 1.02,
            "erbil" or "sulaymaniyah" => 1.00,
            _ => 0.99
        };

        double cleanMultiplier = Math.Clamp(1.0 + ((cleanlinessScore - 92) * 0.0055), 0.62, 1.06);
        double hybridMultiplier = car.IsHybrid ? 1.06 : 1.0;

        int estimated = (int)Math.Round(
            basePrice * yearMultiplier * importMultiplier * plateMultiplier * cleanMultiplier * hybridMultiplier / 500.0
        ) * 500;

        double deltaPct = estimated > 0 ? (car.PriceUsd - estimated) / (double)estimated : 0;

        // Guardrail: low-cleanliness salvaged/flooded vehicles NEVER receive a "لقطة" badge.
        DealBadge badge;
        if (deltaPct <= -0.055 && cleanlinessScore >= 80)
            badge = DealBadge.Loqta;
        else if (deltaPct <= 0.065)
            badge = DealBadge.FairPrice;
        else
            badge = DealBadge.AboveMarket;

        return new FairPriceValuation(estimated, badge);
    }

    public static (string Key, string Ar, string En) FormatBadge(DealBadge badge) => badge switch
    {
        DealBadge.Loqta => ("loqta", "لقطة · أقل من السوق", "Great Deal (Loqta)"),
        DealBadge.FairPrice => ("fair", "سعر عادل", "Fair Price"),
        _ => ("above", "أعلى من السوق", "Above Market")
    };
}
