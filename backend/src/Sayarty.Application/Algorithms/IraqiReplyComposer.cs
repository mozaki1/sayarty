using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Application.Ontology;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Algorithms;

/// <summary>
/// Single-Responsibility Iraqi Arabic & English reply, follow-up Q&A, and understood filter chip composer.
/// </summary>
public sealed class IraqiReplyComposer(IIraqiOntologyProvider ontology) : IIraqiReplyComposer
{
    public (List<string> ChipsAr, List<string> ChipsEn) BuildUnderstoodChips(ParsedIraqiQuery q)
    {
        var ar = new List<string>();
        var en = new List<string>();

        if (q.ModelKeys.Count > 0)
        {
            foreach (var mk in q.ModelKeys)
            {
                var def = ontology.FindModel(mk);
                if (def is not null) { ar.Add(def.ModelAr); en.Add(def.ModelEn); }
            }
        }
        else if (q.MakeKeys.Count > 0)
        {
            foreach (var makeKey in q.MakeKeys)
            {
                var def = ontology.Models.FirstOrDefault(m => m.MakeKey.Equals(makeKey, StringComparison.OrdinalIgnoreCase));
                if (def is not null) { ar.Add(def.MakeAr); en.Add(def.MakeEn); }
            }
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
        if (q.PreferPerformance) { ar.Add("شلعة وسرعة (أداء قوي)"); en.Add("High Performance"); }
        if (q.ListAllCars) { ar.Add("قائمة كل السيارات النظيفة"); en.Add("Full Clean List"); }
        if (q.RefineCheaper) { ar.Add("الأرخص أولاً"); en.Add("Cheapest First"); }
        if (q.RefineNewer) { ar.Add("الأحدث أولاً"); en.Add("Newest First"); }

        if (ar.Count == 0) { ar.Add("كل السيارات النظيفة"); en.Add("All Clean Cars"); }
        return (ar, en);
    }

    public (string ReplyAr, string ReplyEn)? TryAnswerFollowUpQuestion(
        string followUpTranscript,
        IReadOnlyList<RankedCarDto> currentCars)
    {
        if (string.IsNullOrWhiteSpace(followUpTranscript) || currentCars.Count == 0)
            return null;

        var norm = ArabicTextNormalizer.Normalize(followUpTranscript);
        var top = currentCars[0];
        string model = CleanModelForSpeech(top.ModelAr);

        // 1. Price question ("شقد سعرها هذي الله يخليك؟", "بيش؟", "شكد سعرها؟")
        if (ContainsAny(norm, ["شقد سعر", "شكد سعر", "سعرها", "بيش", "كم سعر", "بكم", "السعر شكد", "السعر شقد", "how much", "price"]))
        {
            string negAr = top.IsNegotiable ? "وبيها مجال بالتفاوض" : "وسعرها قفل نهائي";
            string dealAr = top.DealBadgeKey == "loqta" ? "وهاي لقطة أقل من السوق" : "وسعرها عادل حسب السوق";
            return (
                $"تدلل خويه! سعر {top.MakeAr} {model} موديل {top.Year} هو {top.PriceIraqiAr}، يعني {top.PriceUsd:N0} دولار، {negAr}، {dealAr}.",
                $"The {top.Year} {top.MakeEn} {top.ModelEn} is ${top.PriceUsd:N0} ({top.PriceIraqiEn}), {(top.IsNegotiable ? "negotiable" : "fixed price")}.");
        }

        // 2. Paint, accident & cleanliness question ("بيها صبغ؟", "شلون نظافتها؟", "مكفولة؟")
        if (ContainsAny(norm, ["بيها صبغ", "مصبوغه", "صبغها", "نظافتها", "شلون نظافتها", "مقياس النظافه", "حادث", "ضرر", "غركانه", "غرقانه", "شاصيها", "مكفوله", "clean", "paint"]))
        {
            return (
                $"خويه {top.MakeAr} {model} موديل {top.Year} حالتها: {top.PaintAr}، {top.ConditionSummaryAr}، ومقياس النظافة مالتها {top.CleanlinessScore} من 100.",
                $"The {top.Year} {top.MakeEn} {top.ModelEn} is {top.PaintEn} with a Cleanliness Score of {top.CleanlinessScore}/100 ({top.ConditionSummaryEn}).");
        }

        // 3. Mileage question ("شكد ماشية؟", "عدادها شكد؟")
        if (ContainsAny(norm, ["شكد ماشيه", "شقد ماشيه", "كم ماشيه", "ماشيه شكد", "ماشيه شقد", "عدادها", "العداد", "كيلومتر", "mileage"]))
        {
            int thousands = (int)Math.Round(top.MileageKm / 1000.0);
            string kmSpoken = thousands > 0 ? $"{thousands} ألف كيلومتر" : $"{top.MileageKm:N0} كيلومتر";
            return (
                $"هاي الـ {top.MakeAr} {model} موديل {top.Year} ماشية {kmSpoken} تقريباً، ونظافتها {top.CleanlinessScore} من 100.",
                $"This {top.Year} {top.MakeEn} {top.ModelEn} has {top.MileageKm:N0} km on the odometer.");
        }

        // 4. Location / Showroom question ("وين مكانها؟", "يا معرض؟", "يا محافظة؟")
        if (ContainsAny(norm, ["وين مكانها", "وين موجوده", "يا معرض", "يا محافظه", "العنوان", "اسم المعرض", "رقم المعرض", "where", "showroom"]))
        {
            string verifiedAr = top.Showroom.IsVerified ? "وموثّق على سيارتي" : "ومسجّل على سيارتي";
            return (
                $"موجودة عد {top.Showroom.NameAr} بمحافظة {top.Showroom.GovernorateAr} منطقة {top.Showroom.DistrictAr}، {verifiedAr}، وتكدر تتصل بيهم مباشرة من صفحة السيارة.",
                $"It's at {top.Showroom.NameEn} in {top.Showroom.DistrictEn}, {top.Showroom.GovernorateEn}. Tap the car card to call directly.");
        }

        // 5. Specs / Engine / Import question ("شنو مواصفاتها؟", "وارد شنو؟", "محركها؟")
        if (ContainsAny(norm, ["مواصفاتها", "وارد شنو", "شنو وارد", "محركها", "سلندر", "specs", "engine"]))
        {
            return (
                $"مواصفات {top.MakeAr} {model} موديل {top.Year}: {top.SpecAr}، محرك {top.EngineAr}، لونها {top.ColorAr}، {top.PlateAr}، و{top.PaintAr}.",
                $"{top.Year} {top.MakeEn} {top.ModelEn}: {top.SpecEn}, {top.EngineEn}, {top.ColorEn}, {top.PlateEn}, {top.PaintEn}.");
        }

        // 6. Color question ("لونها شنو؟", "شنو الالوان الموجودة؟")
        if (ContainsAny(norm, ["لونها شنو", "شنو لونها", "شنو الالوان", "الالوان الموجوده", "يا لون", "what color"]))
        {
            var colors = currentCars.Select(c => c.ColorAr).Distinct().Take(4).ToList();
            string listAr = string.Join("، ", colors);
            return (
                currentCars.Count == 1
                    ? $"هاي الـ {top.MakeAr} {model} لونها {top.ColorAr} خويه."
                    : $"الألوان المتوفرة بهالنتائج هسه: {listAr}، وأول وحدة {top.MakeAr} {model} لونها {top.ColorAr}. يا لون تفضل أصفّيلك عليه؟",
                $"Available color(s): {string.Join(", ", currentCars.Select(c => c.ColorEn).Distinct().Take(4))}.");
        }

        return null;
    }

    public (string ReplyAr, string ReplyEn)? TryComposeSocialReply(string transcript)
    {
        if (string.IsNullOrWhiteSpace(transcript)) return null;
        var norm = ArabicTextNormalizer.Normalize(transcript);

        if (ContainsAny(norm, [
            "يعطيك الف عافيه", "يعطيك العافيه", "الله يعافيك", "مشكور", "شكرا", "تسلم",
            "عاشت ايدك", "رحم الله والديك", "الله يحفظك", "ممتاز يعطيك", "كافي شكرا", "مع السلامه", "في امان الله", "thanks", "thank you"
        ]))
        {
            return (
                "الله يعافيك خويه وتدلل بأي وقت! إذا احتجت أي سيارة ثانية أو سؤال بس اضغط المايك وأنا حاضر بالخدمة.",
                "You're very welcome! Tap the mic anytime whenever you need another car.");
        }

        return null;
    }

    public (string ReplyAr, string ReplyEn) ComposeSpokenReply(RankerOutcome outcome, ParsedIraqiQuery q, bool isFollowUp = false)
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
        string dealSpoken = top.CleanlinessScore < 55
            ? $"بس انتبه خويه، مقياس نظافتها ضعيف ({top.CleanlinessScore} من 100)"
            : top.DealBadgeKey == "loqta"
                ? "وهاي لقطة أقل من السوق"
                : "وسعرها كلش عادل";

        if (q.ListAllCars)
        {
            string listAr = $"تدلل خويه! هاي قائمة بكل السيارات النظيفة المتوفرة عدنا اليوم، {count} سيارة منوعة، أول وحدة {top.MakeAr} {spokenModel} موديل {top.Year} بسعر {top.PriceIraqiAr}. كولّي يا نوع أو ميزانية ببالك وأصفّيلك إياها فوراً.";
            string listEn = $"Here's our full list of {count} clean cars available today, starting with the {top.Year} {top.MakeEn} {top.ModelEn} at ${top.PriceUsd:N0}.";
            return (listAr, listEn);
        }

        if (q.PreferPerformance && !isFollowUp)
        {
            string perfAr = $"تدلل خويه! طلعتلك {count} سيارات نظيفة وشلعتها وسرعتها توب، أول وحدة {top.MakeAr} {spokenModel} موديل {top.Year} محرك {top.EngineAr} بسعر {top.PriceIraqiAr}، {dealSpoken}.";
            string perfEn = $"Found {count} high-performance clean cars, led by the {top.Year} {top.MakeEn} {top.ModelEn} ({top.EngineEn}) at ${top.PriceUsd:N0}.";
            return (perfAr, perfEn);
        }

        if (isFollowUp)
        {
            if (q.RefineCheaper)
            {
                string cheaperAr = count == 1
                    ? $"أرخص خيار مناسب هسه خويه هي {top.MakeAr} {spokenModel} موديل {top.Year}، {top.PaintAr}، بسعر {top.PriceIraqiAr}، {dealSpoken}."
                    : $"رتبتلك الأرخص خويه! بقن {count} سيارات، أرخص وحدة {top.MakeAr} {spokenModel} موديل {top.Year} بسعر {top.PriceIraqiAr}، {dealSpoken}.";
                string cheaperEn = $"Sorted cheapest first — {count} option{(count == 1 ? "" : "s")}, starting with the {top.Year} {top.MakeEn} {top.ModelEn} at ${top.PriceUsd:N0}.";
                return (cheaperAr, cheaperEn);
            }

            string followAr = count switch
            {
                1 => $"صفّيتلك البحث خويه، بقت سيارة وحدة مطابقة: {top.MakeAr} {spokenModel} موديل {top.Year}، {top.ColorAr}، {top.PaintAr}، بسعر {top.PriceIraqiAr}.",
                2 => $"صفّيتلك النتائج خويه، بقن سيارتين، أول وحدة {top.MakeAr} {spokenModel} موديل {top.Year} بسعر {top.PriceIraqiAr}.",
                _ => $"صفّيتلك النتائج حسب طلبك خويه، بقن {count} سيارات، أنظف وحدة {top.MakeAr} {spokenModel} موديل {top.Year} بسعر {top.PriceIraqiAr}."
            };
            string followEn = $"Updated your results to {count} car{(count == 1 ? "" : "s")}, led by the {top.Year} {top.MakeEn} {top.ModelEn} at ${top.PriceUsd:N0}.";
            return (followAr, followEn);
        }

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

    private static bool ContainsAny(string text, string[] terms) =>
        terms.Any(t => text.Contains(ArabicTextNormalizer.Normalize(t), StringComparison.Ordinal));
}
