using Sayarty.Core.Models;

namespace Sayarty.Core.Algorithms;

/// <summary>
/// Closed proprietary Iraqi Cleanliness & Damage Scorer (مقياس النظافة العراقي, 0–100).
/// Quantifies Iraqi vehicle condition nuances so buyers never get misled by cheap wrecked cars.
/// </summary>
public sealed class CleanlinessScorer
{
    public int CalculateScore(CarListing car, int referenceYear = 2026)
    {
        int score = 100;

        // 1. Paint & body repair deductions
        score -= car.PaintStatus switch
        {
            PaintStatus.ZeroPaint => 0,
            PaintStatus.ColdDentRepair => 3 * Math.Max(1, car.RepaintedPanels),
            PaintStatus.MinorCosmetic => 5 * Math.Max(1, car.RepaintedPanels),
            PaintStatus.PanelReplaced => 8 * Math.Max(1, car.RepaintedPanels),
            PaintStatus.HeavyRepaint => 22,
            _ => 0
        };

        // 2. Major Iraqi structural & safety checks
        if (!car.AirbagsIntact) score -= 18;
        if (!car.ChassisClean) score -= 30;
        if (!car.FloodFree) score -= 45;

        // 3. Age-adjusted mileage factor (Iraqi avg ~18,000 km/yr)
        int age = Math.Max(1, referenceYear - car.Year);
        double kmPerYear = car.MileageKm / (double)age;
        if (kmPerYear > 30000) score -= 8;
        else if (kmPerYear > 22000) score -= 4;
        else if (kmPerYear < 10000 && car.MileageKm > 0) score += 2;

        // 4. Verified showroom / GCC provenance confidence boost
        if (car.Showroom.IsVerified) score += 2;
        if (car.ImportSpec is ImportSpec.Gcc or ImportSpec.OfficialDealer) score += 1;

        return Math.Clamp(score, 0, 100);
    }
}
