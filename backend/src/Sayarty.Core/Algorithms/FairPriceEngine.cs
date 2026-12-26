using Sayarty.Core.Models;

namespace Sayarty.Core.Algorithms;

/// <summary>
/// Closed Iraqi Fair-Price & "Loqta" Valuation Engine (تقييم السعر العادل).
/// Accounts for Iraqi market reality: GCC vs US import spread, Baghdad vs Erbil plate premiums,
/// model-year depreciation, and CleanlinessScore gating (wrecked cars are never labeled "لقطة").
/// </summary>
public sealed class FairPriceEngine
{
    // Base Iraqi market benchmark (2021 GCC clean reference in USD)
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

    public (int EstimatedFairPriceUsd, DealBadge Badge) Evaluate(CarListing car)
    {
        int basePrice = ModelBase2021GccUsd.GetValueOrDefault(car.ModelKey, 22000);

        // 1. Model year adjustment (~7% per year from 2021 baseline)
        int yearDiff = car.Year - 2021;
        double yearMultiplier = Math.Pow(1.075, yearDiff);

        // 2. Iraqi Import Spec spread (GCC & Official Dealer command a clear premium over US salvage imports)
        double importMultiplier = car.ImportSpec switch
        {
            ImportSpec.OfficialDealer => 1.05,
            ImportSpec.Gcc => 1.00,
            ImportSpec.Korea => 0.92,
            ImportSpec.Canada => 0.87,
            ImportSpec.Us => 0.82,
            _ => 0.90
        };

        // 3. Plate / Registration adjustment (registered Baghdad/Erbil vs Manifest)
        double plateMultiplier = car.IsManifestOnly ? 0.88 : car.PlateCityKey switch
        {
            "baghdad" => 1.02,
            "erbil" or "sulaymaniyah" => 1.00,
            _ => 0.99
        };

        // 4. Cleanliness adjustment (normalized around 92)
        double cleanMultiplier = 1.0 + ((car.CleanlinessScore - 92) * 0.0055);
        cleanMultiplier = Math.Clamp(cleanMultiplier, 0.62, 1.06);

        // 5. Hybrid fuel-economy premium in Iraq
        double hybridMultiplier = car.IsHybrid ? 1.06 : 1.0;

        int estimated = (int)Math.Round(
            basePrice * yearMultiplier * importMultiplier * plateMultiplier * cleanMultiplier * hybridMultiplier / 500.0
        ) * 500;

        double deltaPct = estimated > 0 ? (car.PriceUsd - estimated) / (double)estimated : 0;

        // Guardrail: a wrecked/flooded car (Cleanliness < 80) can NEVER earn a "لقطة" badge!
        DealBadge badge;
        if (deltaPct <= -0.055 && car.CleanlinessScore >= 80)
            badge = DealBadge.Loqta;
        else if (deltaPct <= 0.065)
            badge = DealBadge.FairPrice;
        else
            badge = DealBadge.AboveMarket;

        return (estimated, badge);
    }

    public static (string Key, string Ar, string En) FormatBadge(DealBadge badge) => badge switch
    {
        DealBadge.Loqta => ("loqta", "لقطة · أقل من السوق", "Great Deal (Loqta)"),
        DealBadge.FairPrice => ("fair", "سعر عادل", "Fair Price"),
        _ => ("above", "أعلى من السوق", "Above Market")
    };
}
