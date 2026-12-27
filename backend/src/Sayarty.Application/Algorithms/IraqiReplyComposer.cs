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
        var top = outcome.Cars.FirstOrDefault();

        if (!outcome.ExactMatch)
        {
            string baseAr = outcome.RelaxedReasonAr ?? "هسه بهالشروط بالضبط ماكو، بس أكو بدائل كلش نظيفة وقريبة.";
            if (top is not null && !baseAr.Contains("ما التقطت"))
            {
                string cleanModel = CleanModelForSpeech(top.ModelAr);
                baseAr = $"هسه بهالسعر بالضبط ماكو، بس أكو سيارات كلش نظيفة وقريبة، أول وحدة {top.MakeAr} {cleanModel} موديل {top.Year} بسعر {top.PriceIraqiAr}، شوفها بلكي تعجبك.";
            }

            return (
                baseAr,
                outcome.RelaxedReasonEn ?? "No exact match right now, but here are close clean options.");
        }

        int count = outcome.Cars.Count;
        if (top is null)
            return ("هسه ماكو سيارات مطابقة، جرّب تغيّر السعر أو الموديل.", "No matching cars found right now.");

        string spokenModel = CleanModelForSpeech(top.ModelAr);
        string dealSpoken = top.DealBadgeKey == "loqta" ? "وهذي لقطة أقل من السوق" : "وسعرها كلش عادل";

        string replyAr = count switch
        {
            1 => $"أي أكو وتدلل خوية! لكيتلك {top.MakeAr} {spokenModel} موديل {top.Year}، {top.SpecAr}، {top.PaintAr}، بسعر {top.PriceIraqiAr}، {dealSpoken}.",
            2 => $"أي أكو وتدلل خوية! لكيتلك سيارتين كلش نظيفة، أول وحدة {top.MakeAr} {spokenModel} موديل {top.Year} بسعر {top.PriceIraqiAr}. تريد أرتبهن إلك من الأرخص؟",
            _ => $"أي أكو وتدلل! لكيتلك {count} سيارات كلش نظيفة، أنظف وحدة {top.MakeAr} {spokenModel} موديل {top.Year} بسعر {top.PriceIraqiAr}. إذا تريد نضيّق البحث كولّي أرخص شوية أو حدد اللون."
        };

        string replyEn = $"Yes, Akow! Found {count} clean match{(count == 1 ? "" : "es")}, led by a {top.Year} {top.MakeEn} {top.ModelEn} at ${top.PriceUsd:N0} ({top.DealBadgeEn}).";
        return (replyAr, replyEn);
    }

    private static string CleanModelForSpeech(string modelAr) =>
        string.Join(' ', modelAr
            .Replace("(", " ")
            .Replace(")", " ")
            .Replace("/", " ")
            .Replace("·", " ")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
