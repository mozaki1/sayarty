using Sayarty.Core.Models;
using Sayarty.Core.Ontology;

namespace Sayarty.Core.Algorithms;

public sealed record RankerOutcome(
    bool ExactMatch,
    string? RelaxedReasonAr,
    string? RelaxedReasonEn,
    List<RankedCarDto> Cars
);

/// <summary>
/// Closed proprietary 5-Factor Ranking Engine (SayartyScore) + Smart "ماكو... بس أكو" Relaxer.
/// SayartyScore = 0.32*Intent + 0.23*DealValue + 0.22*Cleanliness + 0.13*ShowroomTrust + 0.10*Freshness
/// </summary>
public sealed class SayartyRanker
{
    public RankerOutcome Rank(IEnumerable<CarListing> catalog, ParsedIraqiQuery query, DateTimeOffset? nowUtc = null)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        var allCars = catalog.ToList();

        // 1. Strict pass
        var strictMatches = FilterCars(allCars, query).ToList();
        if (strictMatches.Count > 0)
        {
            return new RankerOutcome(
                ExactMatch: true,
                RelaxedReasonAr: null,
                RelaxedReasonEn: null,
                Cars: ScoreAndSort(strictMatches, query, now)
            );
        }

        // 2. Smart "ماكو ... بس أكو" progressive relaxation (1 soft constraint at a time)
        // Step A: Relax budget ceiling by +12%
        if (query.MaxPriceUsd is int strictMax)
        {
            var qBudget = query.Clone();
            qBudget.MaxPriceUsd = (int)Math.Round(strictMax * 1.12 / 100.0) * 100;
            var relaxed = FilterCars(allCars, qBudget).ToList();
            if (relaxed.Count > 0)
            {
                return new RankerOutcome(
                    ExactMatch: false,
                    RelaxedReasonAr: "بهذا السعر بالضبط ماكو هسه، بس أكو سيارات نظيفة بفرق بسيط — شوفهن:",
                    RelaxedReasonEn: "No exact match at that exact budget, but here are clean options slightly above:",
                    Cars: ScoreAndSort(relaxed, qBudget, now)
                );
            }
        }

        // Step B: Relax color & year ±1
        if (query.ColorKey is not null || query.MinYear.HasValue)
        {
            var qColorYear = query.Clone();
            qColorYear.ColorKey = null;
            if (qColorYear.MinYear.HasValue) qColorYear.MinYear -= 1;
            if (qColorYear.MaxYear.HasValue) qColorYear.MaxYear += 1;
            if (qColorYear.MaxPriceUsd.HasValue)
                qColorYear.MaxPriceUsd = (int)Math.Round(qColorYear.MaxPriceUsd.Value * 1.12 / 100.0) * 100;

            var relaxed = FilterCars(allCars, qColorYear).ToList();
            if (relaxed.Count > 0)
            {
                return new RankerOutcome(
                    ExactMatch: false,
                    RelaxedReasonAr: "بنفس اللون والموديل بالضبط ماكو هسه، بس أكو بدائل قريبة ونظيفة:",
                    RelaxedReasonEn: "No exact match for that color/year, but here are the closest clean matches:",
                    Cars: ScoreAndSort(relaxed, qColorYear, now)
                );
            }
        }

        // Step C: Relax plate governorate (keep make/model & safety constraints!)
        if (query.PlateCityKey is not null)
        {
            var qPlate = query.Clone();
            qPlate.PlateCityKey = null;
            qPlate.ColorKey = null;
            var relaxed = FilterCars(allCars, qPlate).ToList();
            if (relaxed.Count > 0)
            {
                return new RankerOutcome(
                    ExactMatch: false,
                    RelaxedReasonAr: "بهالمحافظة ماكو حالياً، بس أكو سيارات مطابقة بغير محافظات:",
                    RelaxedReasonEn: "None currently in that governorate, but matching cars are available nearby:",
                    Cars: ScoreAndSort(relaxed, qPlate, now)
                );
            }
        }

        // Step D: Fallback to top clean deals matching body/economy preference
        var fallback = allCars
            .Where(c => c.FloodFree && c.CleanlinessScore >= 80)
            .OrderByDescending(c => ComputeSayartyScore(c, query, now))
            .Take(5)
            .ToList();

        return new RankerOutcome(
            ExactMatch: false,
            RelaxedReasonAr: "بهالشروط كلها بالضبط ماكو هسه، بس أكو أنظف الصفقات المتوفرة حالياً على سيارتي:",
            RelaxedReasonEn: "No exact match right now, but here are the cleanest top deals on Sayarty:",
            Cars: ScoreAndSort(fallback, query, now)
        );
    }

    private static IEnumerable<CarListing> FilterCars(IEnumerable<CarListing> cars, ParsedIraqiQuery q)
    {
        return cars.Where(c =>
        {
            if (q.ModelKeys.Count > 0 && !q.ModelKeys.Contains(c.ModelKey)) return false;
            else if (q.ModelKeys.Count == 0 && q.MakeKeys.Count > 0 && !q.MakeKeys.Contains(c.MakeKey)) return false;

            if (q.MinYear.HasValue && c.Year < q.MinYear.Value) return false;
            if (q.MaxYear.HasValue && c.Year > q.MaxYear.Value) return false;
            if (q.ColorKey is not null && !c.ColorKey.Equals(q.ColorKey, StringComparison.OrdinalIgnoreCase)) return false;
            if (q.BodyType.HasValue && c.BodyType != q.BodyType.Value) return false;
            if (q.MinPriceUsd.HasValue && c.PriceUsd < q.MinPriceUsd.Value) return false;
            if (q.MaxPriceUsd.HasValue && c.PriceUsd > q.MaxPriceUsd.Value) return false;
            if (q.ImportSpec.HasValue && c.ImportSpec != q.ImportSpec.Value) return false;
            if (q.PlateCityKey is not null && !c.PlateCityKey.Equals(q.PlateCityKey, StringComparison.OrdinalIgnoreCase)) return false;
            if (q.RequireZeroPaint == true && c.PaintStatus != PaintStatus.ZeroPaint) return false;
            if (q.RequireCleanChassis == true && !c.ChassisClean) return false;
            if (q.RequireIntactAirbags == true && !c.AirbagsIntact) return false;
            if (q.RequireFloodFree == true && !c.FloodFree) return false;
            if (q.IsNegotiable.HasValue && c.IsNegotiable != q.IsNegotiable.Value) return false;
            if (q.AcceptsTradeIn == true && !c.AcceptsTradeIn) return false;

            return true;
        });
    }

    private static List<RankedCarDto> ScoreAndSort(List<CarListing> cars, ParsedIraqiQuery q, DateTimeOffset now)
    {
        var scored = cars.Select(c => (Car: c, Score: ComputeSayartyScore(c, q, now)));

        scored = q.RefineCheaper
            ? scored.OrderBy(x => x.Car.PriceUsd).ThenByDescending(x => x.Score)
            : q.RefineNewer
                ? scored.OrderByDescending(x => x.Car.Year).ThenByDescending(x => x.Score)
                : scored.OrderByDescending(x => x.Score);

        return scored.Select(x => ToDto(x.Car, x.Score)).ToList();
    }

    public static double ComputeSayartyScore(CarListing c, ParsedIraqiQuery q, DateTimeOffset now)
    {
        // 1. Intent & semantic alignment (0..1)
        double intent = 0.70;
        if (q.ModelKeys.Contains(c.ModelKey)) intent += 0.15;
        if (q.PreferFuelEfficient) intent += c.IsHybrid ? 0.15 : c.IsFuelEfficient ? 0.10 : -0.15;
        if (q.PreferFamilyFriendly) intent += c.IsFamilyFriendly ? 0.10 : -0.10;
        if (q.PreferLoqta && c.DealBadge == DealBadge.Loqta) intent += 0.12;
        intent = Math.Clamp(intent, 0.0, 1.0);

        // 2. Fair-price deal value (0..1)
        double dealValue = c.DealBadge switch
        {
            DealBadge.Loqta => 1.00,
            DealBadge.FairPrice => 0.72,
            _ => 0.35
        };

        // 3. Cleanliness score (0..1)
        double clean = c.CleanlinessScore / 100.0;

        // 4. Showroom trust score (0..1)
        double trust = Math.Clamp(c.Showroom.TrustScore + (c.Showroom.IsVerified ? 0.08 : 0), 0.0, 1.0);

        // 5. Freshness decay (1.0 today -> 0.50 at 30 days)
        double daysOld = Math.Max(0, (now - c.ListedAtUtc).TotalDays);
        double freshness = Math.Clamp(1.0 - (daysOld / 60.0), 0.35, 1.0);

        double weighted = (0.32 * intent)
                        + (0.23 * dealValue)
                        + (0.22 * clean)
                        + (0.13 * trust)
                        + (0.10 * freshness);

        return Math.Round(weighted * 100.0, 1);
    }

    public static RankedCarDto ToDto(CarListing c, double score)
    {
        var (badgeKey, badgeAr, badgeEn) = FairPriceEngine.FormatBadge(c.DealBadge);
        var (specAr, specEn) = FormatImport(c.ImportSpec);
        var (paintAr, paintEn) = FormatPaint(c.PaintStatus);

        return new RankedCarDto(
            Id: c.Id,
            MakeAr: c.MakeAr,
            MakeEn: c.MakeEn,
            ModelAr: c.ModelAr,
            ModelEn: c.ModelEn,
            Trim: c.Trim,
            Year: c.Year,
            ColorAr: c.ColorAr,
            ColorEn: c.ColorEn,
            PriceUsd: c.PriceUsd,
            PriceIraqiAr: IraqiPriceFormatter.ToIraqiArabic(c.PriceUsd),
            PriceIraqiEn: IraqiPriceFormatter.ToIraqiEnglish(c.PriceUsd),
            IsNegotiable: c.IsNegotiable,
            AcceptsTradeIn: c.AcceptsTradeIn,
            SpecAr: specAr,
            SpecEn: specEn,
            PlateAr: c.PlateAr,
            PlateEn: c.PlateEn,
            MileageKm: c.MileageKm,
            EngineAr: c.EngineAr,
            EngineEn: c.EngineEn,
            PaintAr: paintAr,
            PaintEn: paintEn,
            ConditionSummaryAr: c.ConditionSummaryAr,
            ConditionSummaryEn: c.ConditionSummaryEn,
            CleanlinessScore: c.CleanlinessScore,
            EstimatedFairPriceUsd: c.EstimatedFairPriceUsd,
            DealBadgeKey: badgeKey,
            DealBadgeAr: badgeAr,
            DealBadgeEn: badgeEn,
            SayartyScore: score,
            Showroom: c.Showroom
        );
    }

    public static (string Ar, string En) FormatImport(ImportSpec spec) => spec switch
    {
        ImportSpec.Gcc => ("وارد خليجي", "GCC Spec"),
        ImportSpec.Us => ("وارد أمريكي", "US Spec"),
        ImportSpec.Canada => ("وارد كندي", "Canadian Spec"),
        ImportSpec.Korea => ("وارد كوري", "Korean Spec"),
        ImportSpec.OfficialDealer => ("ضمان شركة (وكالة)", "Official Dealer"),
        _ => ("غير محدد", "Unspecified")
    };

    public static (string Ar, string En) FormatPaint(PaintStatus paint) => paint switch
    {
        PaintStatus.ZeroPaint => ("بدون صبغ", "Zero Paint"),
        PaintStatus.ColdDentRepair => ("تعديل بارد", "Cold Dent Repair"),
        PaintStatus.MinorCosmetic => ("صبغ تجميلي بسيط", "Minor Cosmetic Paint"),
        PaintStatus.PanelReplaced => ("تبديل قطعة", "Replaced Panel"),
        _ => ("صبغ عام", "Full Repaint")
    };
}
