using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Application.Options;
using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;
using Sayarty.Domain.Services;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Algorithms;

/// <summary>
/// Closed 5-factor SayartyScore Ranker (OCP via RankingWeightsOptions + IEnumerable&lt;IRelaxationStrategy&gt;).
/// </summary>
public sealed class SayartyRanker(
    RankingWeightsOptions weights,
    IEnumerable<IRelaxationStrategy> relaxationStrategies) : ISayartyRanker
{
    private readonly IReadOnlyList<IRelaxationStrategy> _strategies =
        relaxationStrategies.OrderBy(s => s.Priority).ToList();

    public RankerOutcome Rank(IEnumerable<CarListing> catalog, ParsedIraqiQuery query, DateTimeOffset? nowUtc = null)
    {
        var now = nowUtc ?? DateTimeOffset.UtcNow;
        var allCars = catalog.ToList();

        // Guard: if user spoke something non-empty, but NO car filter or intent was understood at all,
        // tell them honestly instead of pretending it was an exact match for all 21 cars!
        if (!string.IsNullOrWhiteSpace(query.RawTranscript) && !HasAnyRecognizedIntent(query))
        {
            var topClean = allCars
                .Where(c => c.FloodFree && c.CleanlinessScore >= 85)
                .OrderByDescending(c => ComputeScore(c, query, now))
                .Take(4)
                .ToList();

            return new RankerOutcome(
                ExactMatch: false,
                RelaxedReasonAr: $"ما التقطت نوع السيارة بوضوح من: «{query.RawTranscript}» — تأكد المايك على العراقي وجرّب مرة ثانية!",
                RelaxedReasonEn: $"Didn't catch a car name from \"{query.RawTranscript}\" — make sure Mic is set to Iraqi Arabic (ar-IQ) and try again!",
                Cars: ScoreAndSort(topClean, query, now));
        }

        var strictMatches = FilterCars(allCars, query).ToList();
        if (strictMatches.Count > 0)
        {
            return new RankerOutcome(true, null, null, ScoreAndSort(strictMatches, query, now));
        }

        // Open/Closed "ماكو ... بس أكو" strategy pipeline
        foreach (var strategy in _strategies)
        {
            var candidate = strategy.TryRelax(query);
            if (candidate is null) continue;

            var matches = FilterCars(allCars, candidate.RelaxedQuery).ToList();
            if (matches.Count > 0)
            {
                return new RankerOutcome(
                    ExactMatch: false,
                    RelaxedReasonAr: candidate.ReasonAr,
                    RelaxedReasonEn: candidate.ReasonEn,
                    Cars: ScoreAndSort(matches, candidate.RelaxedQuery, now));
            }
        }

        // Final clean-deal safety net
        var fallback = allCars
            .Where(c => c.FloodFree && c.CleanlinessScore >= 80)
            .OrderByDescending(c => ComputeScore(c, query, now))
            .Take(5)
            .ToList();

        return new RankerOutcome(
            ExactMatch: false,
            RelaxedReasonAr: "بهالشروط كلها بالضبط ماكو هسه، بس أكو أنظف الصفقات المتوفرة حالياً على سيارتي:",
            RelaxedReasonEn: "No exact match right now, but here are the cleanest top deals on Sayarty:",
            Cars: ScoreAndSort(fallback, query, now));
    }

    public double ComputeScore(CarListing c, ParsedIraqiQuery q, DateTimeOffset now)
    {
        double intent = 0.70;
        if (q.ModelKeys.Contains(c.ModelKey)) intent += 0.15;
        if (q.PreferFuelEfficient) intent += c.IsHybrid ? 0.15 : c.IsFuelEfficient ? 0.10 : -0.15;
        if (q.PreferFamilyFriendly) intent += c.IsFamilyFriendly ? 0.10 : -0.10;
        if (q.PreferPerformance) intent += IsPerformanceCar(c) ? 0.18 : -0.12;
        if (q.PreferLoqta && c.DealBadge == DealBadge.Loqta) intent += 0.12;
        intent = Math.Clamp(intent, 0.0, 1.0);

        double dealValue = c.DealBadge switch
        {
            DealBadge.Loqta => 1.00,
            DealBadge.FairPrice => 0.72,
            _ => 0.35
        };

        double clean = c.CleanlinessScore / 100.0;
        double trust = Math.Clamp(c.Showroom.TrustScore + (c.Showroom.IsVerified ? 0.08 : 0), 0.0, 1.0);
        double daysOld = Math.Max(0, (now - c.ListedAtUtc).TotalDays);
        double freshness = Math.Clamp(1.0 - (daysOld / 60.0), 0.35, 1.0);

        double weighted = (weights.IntentWeight * intent)
                        + (weights.DealValueWeight * dealValue)
                        + (weights.CleanlinessWeight * clean)
                        + (weights.ShowroomTrustWeight * trust)
                        + (weights.FreshnessWeight * freshness);

        return Math.Round(weighted * 100.0, 1);
    }

    public RankedCarDto MapToDto(CarListing c, double sayartyScore)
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
            SayartyScore: sayartyScore,
            Showroom: c.Showroom,
            PhotoUrls: c.PhotoUrls);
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
            if (q.PreferFamilyFriendly && q.ModelKeys.Count == 0 && !c.IsFamilyFriendly) return false;
            if (q.PreferFuelEfficient && q.ModelKeys.Count == 0 && !c.IsFuelEfficient) return false;
            if (q.PreferPerformance && q.ModelKeys.Count == 0 && !IsPerformanceCar(c)) return false;

            return true;
        });
    }

    private static bool IsPerformanceCar(CarListing c) =>
        c.EngineEn.Contains("V8", StringComparison.OrdinalIgnoreCase) ||
        c.EngineEn.Contains("V6", StringComparison.OrdinalIgnoreCase) ||
        (c.Trim?.Contains("GT", StringComparison.OrdinalIgnoreCase) ?? false) ||
        c.ModelKey is "charger" or "challenger" or "300" or "tahoe" or "land_cruiser" or "patrol" or "grand_cherokee";

    private static bool HasAnyRecognizedIntent(ParsedIraqiQuery q) =>
        q.ModelKeys.Count > 0 ||
        q.MakeKeys.Count > 0 ||
        q.MinYear.HasValue ||
        q.MaxYear.HasValue ||
        q.ColorKey is not null ||
        q.BodyType.HasValue ||
        q.MinPriceUsd.HasValue ||
        q.MaxPriceUsd.HasValue ||
        q.ImportSpec.HasValue ||
        q.PlateCityKey is not null ||
        q.RequireZeroPaint == true ||
        q.RequireCleanChassis == true ||
        q.RequireIntactAirbags == true ||
        q.RequireFloodFree == true ||
        q.IsNegotiable.HasValue ||
        q.AcceptsTradeIn == true ||
        q.PreferFuelEfficient ||
        q.PreferFamilyFriendly ||
        q.PreferPerformance ||
        q.PreferLoqta ||
        q.ListAllCars ||
        q.RefineCheaper ||
        q.RefineNewer;

    private List<RankedCarDto> ScoreAndSort(List<CarListing> cars, ParsedIraqiQuery q, DateTimeOffset now)
    {
        var scored = cars.Select(c => (Car: c, Score: ComputeScore(c, q, now)));

        scored = q.RefineCheaper
            ? scored.OrderBy(x => x.Car.PriceUsd).ThenByDescending(x => x.Score)
            : q.RefineNewer
                ? scored.OrderByDescending(x => x.Car.Year).ThenByDescending(x => x.Score)
                : scored.OrderByDescending(x => x.Score);

        return scored.Select(x => MapToDto(x.Car, x.Score)).ToList();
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
