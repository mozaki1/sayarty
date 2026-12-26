using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;

namespace Sayarty.Domain.Services;

public interface ICleanlinessScorer
{
    int CalculateScore(CarListing car, int referenceYear = 2026);
}

/// <summary>
/// Pure Domain Service: Closed Iraqi Cleanliness & Damage Scorer (مقياس النظافة العراقي, 0–100).
/// </summary>
public sealed class CleanlinessScorer : ICleanlinessScorer
{
    public int CalculateScore(CarListing car, int referenceYear = 2026)
    {
        int score = 100;

        score -= car.PaintStatus switch
        {
            PaintStatus.ZeroPaint => 0,
            PaintStatus.ColdDentRepair => 3 * Math.Max(1, car.RepaintedPanels),
            PaintStatus.MinorCosmetic => 5 * Math.Max(1, car.RepaintedPanels),
            PaintStatus.PanelReplaced => 8 * Math.Max(1, car.RepaintedPanels),
            PaintStatus.HeavyRepaint => 22,
            _ => 0
        };

        if (!car.AirbagsIntact) score -= 18;
        if (!car.ChassisClean) score -= 30;
        if (!car.FloodFree) score -= 45;

        int age = Math.Max(1, referenceYear - car.Year);
        double kmPerYear = car.MileageKm / (double)age;
        if (kmPerYear > 30000) score -= 8;
        else if (kmPerYear > 22000) score -= 4;
        else if (kmPerYear < 10000 && car.MileageKm > 0) score += 2;

        if (car.Showroom.IsVerified) score += 2;
        if (car.ImportSpec is ImportSpec.Gcc or ImportSpec.OfficialDealer) score += 1;

        return Math.Clamp(score, 0, 100);
    }
}
