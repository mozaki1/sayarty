using Sayarty.Application.Abstractions;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Algorithms;

/// <summary>
/// Single-Responsibility Iraqi Arabic & English reply + understood filter chip composer.
/// </summary>
public sealed class IraqiReplyComposer(IIraqiOntologyProvider ontology) : IIraqiReplyComposer
{
    public (List<string> ChipsAr, List<string> ChipsEn) BuildUnderstoodChips(ParsedIraqiQuery q)
    {
        var ar = new List<string>();
        var en = new List<string>();

        foreach (var mk in q.ModelKeys)
        {
            var def = ontology.FindModel(mk);
            if (def is not null) { ar.Add(def.ModelAr); en.Add(def.ModelEn); }
        }
        if (q.MinYear.HasValue && q.MaxYear.HasValue)
        {
            string y = q.MinYear == q.MaxYear ? q.MinYear.Value.ToString() : $"{q.MinYear}-{q.MaxYear}";
            ar.Add(y); en.Add(y);
        }
        else if (q.MinYear.HasValue)
        {
            ar.Add($"{q.MinYear}+"); en.Add($"{q.MinYear}+");
        }
        if (q.ColorKey is not null)
        {
            var c = ontology.FindColor(q.ColorKey);
            if (c is not null) { ar.Add(c.Ar); en.Add(c.En); }
        }
        if (q.ImportSpec.HasValue)
        {
            var (ia, ie) = SayartyRanker.FormatImport(q.ImportSpec.Value);
            ar.Add(ia); en.Add(ie);
        }
        if (q.RequireZeroPaint == true) { ar.Add("بدون صبغ"); en.Add("Zero Paint"); }
        if (q.RequireCleanChassis == true) { ar.Add("شاصي سليم"); en.Add("Clean Chassis"); }
        if (q.RequireFloodFree == true) { ar.Add("مو غركانة"); en.Add("No Flood"); }
        if (q.PlateCityKey is not null)
        {
            var p = ontology.FindPlate(q.PlateCityKey);
            if (p is not null) { ar.Add(p.Ar); en.Add(p.En); }
        }
        if (q.MaxPriceUsd.HasValue)
        {
            ar.Add($"≤ ${q.MaxPriceUsd.Value:N0} ({IraqiPriceFormatter.ToIraqiArabic(q.MaxPriceUsd.Value)})");
            en.Add($"≤ ${q.MaxPriceUsd.Value:N0}");
        }
        if (q.IsNegotiable == true) { ar.Add("بيها مجال"); en.Add("Negotiable"); }
        if (q.AcceptsTradeIn == true) { ar.Add("تقبل مراوس"); en.Add("Trade-In"); }
        if (q.PreferFuelEfficient) { ar.Add("اقتصادية بالبنزين"); en.Add("Fuel-Efficient"); }
        if (q.PreferFamilyFriendly) { ar.Add("عائلية"); en.Add("Family"); }

        if (ar.Count == 0) { ar.Add("كل السيارات النظيفة"); en.Add("All Clean Cars"); }
        return (ar, en);
    }

    public (string ReplyAr, string ReplyEn) ComposeSpokenReply(RankerOutcome outcome, ParsedIraqiQuery q)
    {
        if (!outcome.ExactMatch)
        {
            return (
                outcome.RelaxedReasonAr ?? "بهالشروط بالضبط ماكو هسه، بس أكو بدائل قريبة ونظيفة.",
                outcome.RelaxedReasonEn ?? "No exact match right now, but here are close clean options.");
        }

        int count = outcome.Cars.Count;
        var top = outcome.Cars.FirstOrDefault();
        if (top is null)
            return ("ماكو سيارات مطابقة حالياً، جرّب تغيّر السعر أو الموديل.", "No matching cars found right now.");

        string countWordAr = count switch
        {
            1 => "سيارة وحدة نظيفة",
            2 => "سيارتين نظيفة",
            <= 10 => $"{count} سيارات نظيفة",
            _ => $"{count} سيارة نظيفة"
        };

        return (
            $"أي أكو! لكيتلك {countWordAr}، أولها {top.MakeAr} {top.ModelAr} {top.Year} بسعر {top.PriceIraqiAr} ({top.DealBadgeAr}).",
            $"Yes, Akow! Found {count} clean match{(count == 1 ? "" : "es")}, led by a {top.Year} {top.MakeEn} {top.ModelEn} at ${top.PriceUsd:N0} ({top.DealBadgeEn}).");
    }
}
