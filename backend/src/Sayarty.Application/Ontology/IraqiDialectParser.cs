using System.Globalization;
using System.Text.RegularExpressions;
using Sayarty.Application.Abstractions;
using Sayarty.Domain.Enums;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Ontology;

/// <summary>
/// Deterministic Iraqi dialect & automotive slang parser (SRP + DIP via IIraqiOntologyProvider).
/// </summary>
public sealed partial class IraqiDialectParser(IIraqiOntologyProvider ontology) : IIraqiDialectParser
{
    public ParsedIraqiQuery Parse(string transcript)
    {
        var result = new ParsedIraqiQuery { RawTranscript = transcript ?? string.Empty };
        var norm = ArabicTextNormalizer.Normalize(transcript ?? string.Empty);
        if (string.IsNullOrEmpty(norm)) return result;

        ExtractModelsAndMakes(norm, result);
        ExtractYears(norm, result);
        ExtractColor(norm, result);
        ExtractPlate(norm, result);
        ExtractImportSpec(norm, result);
        ExtractCondition(norm, result);
        ExtractNegotiationAndPreferences(norm, result);
        ExtractMileage(norm, result);
        ExtractIraqiPrice(norm, result);

        return result;
    }

    public ParsedIraqiQuery MergeFollowUp(ParsedIraqiQuery previous, string followUpTranscript)
    {
        var merged = new ParsedIraqiQuery
        {
            RawTranscript = followUpTranscript ?? string.Empty,
            MakeKeys = [.. previous.MakeKeys],
            ModelKeys = [.. previous.ModelKeys],
            MinYear = previous.MinYear,
            MaxYear = previous.MaxYear,
            ColorKey = previous.ColorKey,
            BodyType = previous.BodyType,
            MinPriceUsd = previous.MinPriceUsd,
            MaxPriceUsd = previous.MaxPriceUsd,
            ExactPriceUsd = previous.ExactPriceUsd,
            ImportSpec = previous.ImportSpec,
            PlateCityKey = previous.PlateCityKey,
            RequireZeroPaint = previous.RequireZeroPaint,
            RequireCleanChassis = previous.RequireCleanChassis,
            RequireIntactAirbags = previous.RequireIntactAirbags,
            RequireFloodFree = previous.RequireFloodFree,
            IsNegotiable = previous.IsNegotiable,
            AcceptsTradeIn = previous.AcceptsTradeIn,
            PreferFuelEfficient = previous.PreferFuelEfficient,
            PreferFamilyFriendly = previous.PreferFamilyFriendly,
            PreferPerformance = previous.PreferPerformance,
            PreferLoqta = previous.PreferLoqta,
            ListAllCars = previous.ListAllCars,
            RefineCheaper = previous.RefineCheaper,
            RefineNewer = previous.RefineNewer,
            MileageKm = previous.MileageKm
        };
        var delta = Parse(followUpTranscript ?? string.Empty);

        if (delta.ModelKeys.Count > 0)
        {
            merged.ModelKeys.Clear();
            merged.ModelKeys.AddRange(delta.ModelKeys);
            merged.MakeKeys.Clear();
            merged.MakeKeys.AddRange(delta.MakeKeys);
            merged.ListAllCars = false;
            merged.RefineCheaper = false;
            merged.RefineNewer = false;
        }
        else if (delta.MakeKeys.Count > 0)
        {
            merged.ModelKeys.Clear();
            merged.MakeKeys.Clear();
            merged.MakeKeys.AddRange(delta.MakeKeys);
            merged.ListAllCars = false;
            merged.RefineCheaper = false;
            merged.RefineNewer = false;
        }
        if (delta.MinYear.HasValue) merged.MinYear = delta.MinYear;
        if (delta.MaxYear.HasValue) merged.MaxYear = delta.MaxYear;
        if (delta.ColorKey is not null) merged.ColorKey = delta.ColorKey;
        if (delta.BodyType.HasValue) merged.BodyType = delta.BodyType;
        if (delta.ImportSpec.HasValue) merged.ImportSpec = delta.ImportSpec;
        if (delta.PlateCityKey is not null) merged.PlateCityKey = delta.PlateCityKey;
        if (delta.RequireZeroPaint.HasValue) merged.RequireZeroPaint = delta.RequireZeroPaint;
        if (delta.RequireCleanChassis.HasValue) merged.RequireCleanChassis = delta.RequireCleanChassis;
        if (delta.RequireIntactAirbags.HasValue) merged.RequireIntactAirbags = delta.RequireIntactAirbags;
        if (delta.RequireFloodFree.HasValue) merged.RequireFloodFree = delta.RequireFloodFree;
        if (delta.IsNegotiable.HasValue) merged.IsNegotiable = delta.IsNegotiable;
        if (delta.AcceptsTradeIn.HasValue) merged.AcceptsTradeIn = delta.AcceptsTradeIn;
        if (delta.PreferFuelEfficient) merged.PreferFuelEfficient = true;
        if (delta.PreferFamilyFriendly) merged.PreferFamilyFriendly = true;
        if (delta.PreferPerformance) { merged.PreferPerformance = true; merged.ListAllCars = false; }
        if (delta.PreferLoqta) merged.PreferLoqta = true;
        if (delta.ListAllCars)
        {
            merged.ModelKeys.Clear();
            merged.MakeKeys.Clear();
            merged.ColorKey = null;
            merged.MinYear = null;
            merged.MaxYear = null;
            merged.MaxPriceUsd = null;
            merged.MinPriceUsd = null;
            merged.ListAllCars = true;
            merged.RequireFloodFree = true;
        }
        if (delta.MinPriceUsd.HasValue) merged.MinPriceUsd = delta.MinPriceUsd;
        if (delta.MaxPriceUsd.HasValue) merged.MaxPriceUsd = delta.MaxPriceUsd;

        if (delta.RefineCheaper)
        {
            merged.RefineCheaper = true;
            if (merged.MaxPriceUsd is int currentMax)
            {
                merged.MaxPriceUsd = (int)Math.Round(currentMax * 0.88 / 100.0) * 100;
            }
        }

        if (delta.RefineNewer)
        {
            merged.RefineNewer = true;
            if (merged.MinYear is int minYear) merged.MinYear = Math.Min(2026, minYear + 1);
        }

        return merged;
    }

    private void ExtractModelsAndMakes(string norm, ParsedIraqiQuery q)
    {
        foreach (var model in ontology.Models)
        {
            if (model.IraqiAliases.Any(alias => norm.Contains(ArabicTextNormalizer.Normalize(alias), StringComparison.Ordinal)))
            {
                if (!q.ModelKeys.Contains(model.ModelKey)) q.ModelKeys.Add(model.ModelKey);
                if (!q.MakeKeys.Contains(model.MakeKey)) q.MakeKeys.Add(model.MakeKey);
            }
        }

        foreach (var (makeKey, aliases) in ontology.MakeAliases)
        {
            if (q.MakeKeys.Contains(makeKey)) continue;
            if (aliases.Any(a => norm.Contains(ArabicTextNormalizer.Normalize(a), StringComparison.Ordinal)))
                q.MakeKeys.Add(makeKey);
        }
    }

    private static void ExtractYears(string norm, ParsedIraqiQuery q)
    {
        var rangeMatch = YearRangeRegex().Match(norm);
        if (rangeMatch.Success)
        {
            int y1 = int.Parse(rangeMatch.Groups[1].Value);
            int y2 = int.Parse(rangeMatch.Groups[2].Value);
            q.MinYear = Math.Min(y1, y2);
            q.MaxYear = Math.Max(y1, y2);
            return;
        }

        var years = SingleYearRegex().Matches(norm)
            .Select(m => int.Parse(m.Value))
            .Where(y => y is >= 1995 and <= 2027)
            .Distinct()
            .OrderBy(y => y)
            .ToList();

        if (years.Count == 1)
        {
            int y = years[0];
            if (norm.Contains("فوك " + y) || norm.Contains("احدث من " + y) || norm.Contains("من " + y))
                q.MinYear = y;
            else
                q.MinYear = q.MaxYear = y;
        }
        else if (years.Count >= 2)
        {
            q.MinYear = years.First();
            q.MaxYear = years.Last();
        }
    }

    private void ExtractColor(string norm, ParsedIraqiQuery q)
    {
        foreach (var color in ontology.Colors)
        {
            if (color.Aliases.Any(a => norm.Contains(ArabicTextNormalizer.Normalize(a), StringComparison.Ordinal)))
            {
                q.ColorKey = color.Key;
                return;
            }
        }
    }

    private void ExtractPlate(string norm, ParsedIraqiQuery q)
    {
        foreach (var plate in ontology.Plates)
        {
            if (plate.Aliases.Any(a => norm.Contains(ArabicTextNormalizer.Normalize(a), StringComparison.Ordinal)))
            {
                q.PlateCityKey = plate.Key;
                return;
            }
        }
    }

    private static void ExtractImportSpec(string norm, ParsedIraqiQuery q)
    {
        if (ContainsAny(norm, ["خليجي", "خليجيه", "gcc"])) q.ImportSpec = ImportSpec.Gcc;
        else if (ContainsAny(norm, ["امريكي", "امريكيه", "اميركي", "us spec"])) q.ImportSpec = ImportSpec.Us;
        else if (ContainsAny(norm, ["كندي", "كنديه", "canada"])) q.ImportSpec = ImportSpec.Canada;
        else if (ContainsAny(norm, ["كوري", "كوريه", "korea"])) q.ImportSpec = ImportSpec.Korea;
        else if (ContainsAny(norm, ["وكاله", "شركه", "ضمان شركه"])) q.ImportSpec = ImportSpec.OfficialDealer;
    }

    private static void ExtractCondition(string norm, ParsedIraqiQuery q)
    {
        if (ContainsAny(norm, ["بدون صبغ", "بلا صبغ", "ما بيها صبغ", "دعاميه لدعاميه", "صفر صبغ", "zero paint"]))
            q.RequireZeroPaint = true;
        if (ContainsAny(norm, ["شاصي سليم", "بدون ضرر شاصي", "شاصي نظيف", "clean chassis"]))
            q.RequireCleanChassis = true;
        if (ContainsAny(norm, ["ايرباك سليم", "ايرباكات سليمه", "بدون ايرباك"]))
            q.RequireIntactAirbags = true;
        if (ContainsAny(norm, ["مو غركانه", "مو غرقانه", "بدون غرك", "بدون غرق", "نظيفه", "نظافه", "نضافه", "مكفوله"]))
            q.RequireFloodFree = true;
    }

    private static void ExtractNegotiationAndPreferences(string norm, ParsedIraqiQuery q)
    {
        if (ContainsAny(norm, ["بيها مجال", "اكو مجال", "قابل للتفاوض", "مجال بالسعر", "negotiable"]))
            q.IsNegotiable = true;
        else if (ContainsAny(norm, ["قفل", "سعر نهائي", "ثابت"]))
            q.IsNegotiable = false;

        if (ContainsAny(norm, ["مراوس", "مراوسه", "بدل", "trade"])) q.AcceptsTradeIn = true;
        if (ContainsAny(norm, ["عائليه", "عائله", "للعائله", "family"])) q.PreferFamilyFriendly = true;
        if (ContainsAny(norm, ["اقتصاديه", "اقتصادي", "تصرف قليل", "قليل بنزين", "هايبرد", "هجين", "4 سلندر", "للدوام", "fuel"])) q.PreferFuelEfficient = true;
        if (ContainsAny(norm, ["شلعه", "سرعه", "سريعه", "سياره سبورت", "سبورتيه", "رياضيه", "عزم", "قويه", "توب", "8 سلندر", "6 سلندر", "v8", "v6", "fast"]))
        {
            q.PreferPerformance = true;
            q.RequireFloodFree ??= true;
        }
        if (ContainsAny(norm, ["لسته", "ليسته", "قائمه", "كل السيارات", "راويني السيارات", "شوفني السيارات", "طلع لي السيارات", "شنو عدكم", "شنو موجود", "list all", "show all"]))
        {
            q.ListAllCars = true;
            q.RequireFloodFree ??= true;
        }
        if (ContainsAny(norm, ["لقطه", "لقطات", "صيده", "سعر زين", "رخيصه", "احسن صفقه", "deal"])) q.PreferLoqta = true;
        if (ContainsAny(norm, ["ارخص شويه", "ماكو ارخص", "ارخص منها", "ارخص وحده", "اقل سعر", "انزل بالسعر", "ارخص", "cheaper"])) q.RefineCheaper = true;
        if (ContainsAny(norm, ["احدث", "موديل اعلى", "موديل احدث", "newer"])) q.RefineNewer = true;

        if (q.ModelKeys.Count == 0)
        {
            if (ContainsAny(norm, ["عاليه", "عالي", "دفع رباعي", "جيب", "suv"])) q.BodyType = BodyType.Suv;
            else if (ContainsAny(norm, ["صالون", "سيدان", "sedan"])) q.BodyType = BodyType.Sedan;
            else if (ContainsAny(norm, ["بيك اب", "حمل", "pickup"])) q.BodyType = BodyType.Pickup;
        }
    }

    private static void ExtractMileage(string norm, ParsedIraqiQuery q)
    {
        var mThousand = MileageThousandRegex().Match(norm);
        if (mThousand.Success)
        {
            q.MileageKm = int.Parse(mThousand.Groups[1].Value) * 1000;
            return;
        }

        var mExact = MileageExactRegex().Match(norm);
        if (mExact.Success)
            q.MileageKm = int.Parse(mExact.Groups[1].Value.Replace(",", ""));
    }

    private void ExtractIraqiPrice(string norm, ParsedIraqiQuery q)
    {
        int? totalUsd = ParseShaddaAndWaraqa(norm)
            ?? ParseStandaloneWaraqa(norm)
            ?? ParseMillionIqd(norm)
            ?? ParsePlainUsd(norm);

        if (totalUsd is not > 0) return;

        int value = totalUsd.Value;
        q.ExactPriceUsd = value;

        if (ContainsAny(norm, ["جوه", "جوة", "اقل من", "تحت", "ما يتجاوز", "حد اقصى", "under", "below"]))
            q.MaxPriceUsd = value;
        else if (ContainsAny(norm, ["فوك", "فوق", "اكثر من", "اعلى من", "above", "over"]))
            q.MinPriceUsd = value;
        else if (ContainsAny(norm, ["بحدود", "حوالي", "تقريبا", "بمبلغ", "around"]))
        {
            q.MinPriceUsd = (int)Math.Round(value * 0.85 / 100.0) * 100;
            q.MaxPriceUsd = (int)Math.Round(value * 1.12 / 100.0) * 100;
        }
        else
            q.MaxPriceUsd = (int)Math.Round(value * 1.10 / 100.0) * 100;
    }

    private static int? ParseShaddaAndWaraqa(string norm)
    {
        double shaddas = 0;
        bool foundShadda = false;

        if (ContainsAny(norm, ["نص شده", "نصف شده", "نص دفتر", "نصف دفتر"]))
        {
            shaddas = 0.5;
            foundShadda = true;
        }

        var numShadda = NumericShaddaRegex().Match(norm);
        if (numShadda.Success)
        {
            shaddas = double.Parse(numShadda.Groups[1].Value, CultureInfo.InvariantCulture);
            foundShadda = true;
        }

        if (!foundShadda)
        {
            if (ContainsAny(norm, ["شدتين", "دفترين"])) { shaddas = 2; foundShadda = true; }
            else if (ContainsAny(norm, ["ثلاث شدات", "ثلاثه شدات", "تلت شدات"])) { shaddas = 3; foundShadda = true; }
            else if (ContainsAny(norm, ["اربع شدات", "اربعه شدات"])) { shaddas = 4; foundShadda = true; }
            else if (ContainsAny(norm, ["خمس شدات", "خمسه شدات"])) { shaddas = 5; foundShadda = true; }
            else if (ContainsAny(norm, ["ست شدات", "سته شدات"])) { shaddas = 6; foundShadda = true; }
            else if (ContainsAny(norm, ["سبع شدات"])) { shaddas = 7; foundShadda = true; }
            else if (ContainsAny(norm, ["شده", "شدة", "دفتر"])) { shaddas = 1; foundShadda = true; }
        }

        if (!foundShadda) return null;

        int usd = (int)Math.Round(shaddas * 10000);
        if (ContainsAny(norm, ["ونص", "و نص", "ونصف", "و نصف"])) usd += 5000;
        else if (ContainsAny(norm, ["وربع", "و ربع"])) usd += 2500;

        var waraqaMatch = NumericWaraqaRegex().Match(norm);
        if (waraqaMatch.Success) usd += int.Parse(waraqaMatch.Groups[1].Value) * 100;
        else if (ContainsAny(norm, ["ورقتين"])) usd += 200;

        return usd;
    }

    private static int? ParseStandaloneWaraqa(string norm)
    {
        var m = NumericWaraqaRegex().Match(norm);
        if (m.Success) return int.Parse(m.Groups[1].Value) * 100;
        return ContainsAny(norm, ["ورقتين"]) ? 200 : null;
    }

    private int? ParseMillionIqd(string norm)
    {
        var m = MillionIqdRegex().Match(norm);
        if (!m.Success) return null;
        double millions = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        if (ContainsAny(norm, ["ونص", "و نص"])) millions += 0.5;
        int iqd = (int)Math.Round(millions * 1_000_000);
        return (int)Math.Round(iqd / (double)ontology.DefaultIqdPerUsd / 100.0) * 100;
    }

    private static int? ParsePlainUsd(string norm)
    {
        var m = PlainUsdRegex().Match(norm);
        if (!m.Success) return null;
        string raw = (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Replace(",", "");
        return int.TryParse(raw, out int val) && val is >= 1000 and <= 300000 ? val : null;
    }

    private static bool ContainsAny(string text, string[] terms) =>
        terms.Any(t => text.Contains(ArabicTextNormalizer.Normalize(t), StringComparison.Ordinal));

    [GeneratedRegex(@"\b(20\d{2})\s*(?:-|الى|لحد|ل)\s*(20\d{2})\b")]
    private static partial Regex YearRangeRegex();

    [GeneratedRegex(@"\b(199\d|20[0-2]\d)\b")]
    private static partial Regex SingleYearRegex();

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*(?:شده|شدات|شدة|دفتر|دفاتر|shadda)")]
    private static partial Regex NumericShaddaRegex();

    [GeneratedRegex(@"(\d+)\s*(?:ورقه|ورقة|اوراق|أوراق|waraqa)")]
    private static partial Regex NumericWaraqaRegex();

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*(?:مليون|ملايين)")]
    private static partial Regex MillionIqdRegex();

    [GeneratedRegex(@"(?:\$\s*(\d{4,6}(?:,\d{3})?)|(\d{4,6})\s*(?:دولار|usd))")]
    private static partial Regex PlainUsdRegex();

    [GeneratedRegex(@"(?:ماشيه|ماشية|عداد|مسافه)\s*(\d{1,3})\s*(?:الف|ألف|k)")]
    private static partial Regex MileageThousandRegex();

    [GeneratedRegex(@"(?:ماشيه|ماشية|عداد)\s*(\d{4,6})")]
    private static partial Regex MileageExactRegex();
}
