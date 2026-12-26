using Sayarty.Application.Abstractions;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Algorithms;

/// <summary>
/// OCP Strategy 1: Relaxes a tight budget ceiling by +12% (~15–20 Waraqa margin).
/// </summary>
public sealed class BudgetRelaxationStrategy : IRelaxationStrategy
{
    public int Priority => 10;

    public RelaxationCandidate? TryRelax(ParsedIraqiQuery original)
    {
        if (original.MaxPriceUsd is not int maxPrice) return null;

        var relaxed = original.Clone();
        relaxed.MaxPriceUsd = (int)Math.Round(maxPrice * 1.12 / 100.0) * 100;
        return new RelaxationCandidate(
            relaxed,
            "بهذا السعر بالضبط ماكو هسه، بس أكو سيارات نظيفة بفرق بسيط — شوفهن:",
            "No exact match at that exact budget, but here are clean options slightly above:");
    }
}

/// <summary>
/// OCP Strategy 2: Relaxes exact color and widens year window by ±1 year.
/// </summary>
public sealed class ColorAndYearRelaxationStrategy : IRelaxationStrategy
{
    public int Priority => 20;

    public RelaxationCandidate? TryRelax(ParsedIraqiQuery original)
    {
        if (original.ColorKey is null && !original.MinYear.HasValue) return null;

        var relaxed = original.Clone();
        relaxed.ColorKey = null;
        if (relaxed.MinYear is int minY) relaxed.MinYear = minY - 1;
        if (relaxed.MaxYear is int maxY) relaxed.MaxYear = maxY + 1;
        if (relaxed.MaxPriceUsd is int maxP)
            relaxed.MaxPriceUsd = (int)Math.Round(maxP * 1.12 / 100.0) * 100;

        return new RelaxationCandidate(
            relaxed,
            "بنفس اللون والموديل بالضبط ماكو هسه، بس أكو بدائل قريبة ونظيفة:",
            "No exact match for that color/year, but here are the closest clean matches:");
    }
}

/// <summary>
/// OCP Strategy 3: Relaxes plate governorate while preserving make/model and safety constraints.
/// </summary>
public sealed class PlateGovernorateRelaxationStrategy : IRelaxationStrategy
{
    public int Priority => 30;

    public RelaxationCandidate? TryRelax(ParsedIraqiQuery original)
    {
        if (original.PlateCityKey is null) return null;

        var relaxed = original.Clone();
        relaxed.PlateCityKey = null;
        relaxed.ColorKey = null;
        return new RelaxationCandidate(
            relaxed,
            "بهالمحافظة ماكو حالياً، بس أكو سيارات مطابقة بغير محافظات:",
            "None currently in that governorate, but matching cars are available nearby:");
    }
}
