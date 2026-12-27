using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Infrastructure.VoiceAi;

/// <summary>
/// Closed Server-Side Iraqi Conversational Brain (DIP adapter for IIraqiConversationBrain).
/// Uses Gemini Flash Latest in fast JSON mode (thinkingBudget=0) grounded strictly in the real Sayarty catalog & session history.
/// Understands ANY Iraqi dialect phrasing, yes/no replies to Sayarty's own questions, slang ("شلعة وسرعة توب"), list-all,
/// comparisons ("قارن بين الأولى والثانية"), Q&A, and polite farewells ("ممتاز يعطيك الف عافية").
/// API key stays strictly on the server — NEVER inside the mobile app!
/// </summary>
public sealed class GeminiIraqiBrain(
    IHttpClientFactory httpClientFactory,
    string? apiKey,
    string model = "gemini-flash-latest") : IIraqiConversationBrain
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public bool IsConfigured => !string.IsNullOrWhiteSpace(apiKey);

    public async Task<BrainDecision?> UnderstandTurnAsync(
        string userTranscriptAr,
        bool isFollowUp,
        ParsedIraqiQuery? activeQuery,
        IReadOnlyList<ConversationHistoryTurn> recentHistory,
        IReadOnlyList<RankedCarDto> currentCars,
        IReadOnlyList<CarListing> catalog,
        CancellationToken ct = default)
    {
        if (!IsConfigured || string.IsNullOrWhiteSpace(userTranscriptAr))
            return null;

        try
        {
            string prompt = BuildGroundedPrompt(userTranscriptAr, isFollowUp, activeQuery, recentHistory, currentCars, catalog);
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey!)}";

            var payload = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                },
                generationConfig = new
                {
                    temperature = 0.2,
                    maxOutputTokens = 700,
                    responseMimeType = "application/json",
                    thinkingConfig = new { thinkingBudget = 0 }
                }
            };

            HttpResponseMessage? response = null;
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    var httpClient = httpClientFactory.CreateClient("GeminiApi");
                    response = await httpClient.PostAsJsonAsync(url, payload, ct);
                    break;
                }
                catch (HttpRequestException) when (attempt == 1)
                {
                    await Task.Delay(250, ct);
                }
                catch (IOException) when (attempt == 1)
                {
                    await Task.Delay(250, ct);
                }
            }

            if (response is null) return null;
            using (response)
            {
                if (!response.IsSuccessStatusCode) return null;

                using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                var candidates = doc.RootElement.GetProperty("candidates");
                if (candidates.GetArrayLength() == 0) return null;

                var parts = candidates[0].GetProperty("content").GetProperty("parts");
                var sb = new StringBuilder();
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("thought", out var th) && th.ValueKind == JsonValueKind.True) continue;
                    if (part.TryGetProperty("text", out var tProp)) sb.Append(tProp.GetString());
                }

                string rawJson = sb.ToString().Trim();
                if (rawJson.StartsWith("```", StringComparison.Ordinal))
                {
                    int firstBrace = rawJson.IndexOf('{');
                    int lastBrace = rawJson.LastIndexOf('}');
                    if (firstBrace >= 0 && lastBrace > firstBrace)
                        rawJson = rawJson[firstBrace..(lastBrace + 1)];
                }

                if (string.IsNullOrWhiteSpace(rawJson)) return null;
                return JsonSerializer.Deserialize<BrainDecision>(rawJson, JsonOpts);
            }
        }
        catch
        {
            // Graceful degradation to deterministic IraqiDialectParser + SayartyRanker
            return null;
        }
    }

    private static string BuildGroundedPrompt(
        string userTranscriptAr,
        bool isFollowUp,
        ParsedIraqiQuery? activeQuery,
        IReadOnlyList<ConversationHistoryTurn> recentHistory,
        IReadOnlyList<RankedCarDto> currentCars,
        IReadOnlyList<CarListing> catalog)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are the closed server-side Iraqi conversational AI brain for 'سيارتي' (Sayarty), an Iraqi car marketplace.");
        sb.AppendLine("Understand ANY authentic Iraqi Arabic utterance (Baghdadi, Basrawi, Moslawi, polite phrases, slang) using conversation history + REAL catalog data below.");
        sb.AppendLine("NEVER invent cars, prices, or showrooms that are not in the catalog.");
        sb.AppendLine("Iraqi currency: 1 شدة / دفتر = $10,000, شدتين = $20,000, نص شدة = $5,000, 1 ورقة = $100.");
        sb.AppendLine();

        sb.AppendLine("VALID KEYS:");
        sb.AppendLine("- makeKeys: toyota, hyundai, kia, dodge, chrysler, chevrolet, nissan, jeep, lexus");
        sb.AppendLine("- modelKeys: land_cruiser, prado, rav4, camry, corolla, hilux, tucson, santafe, elantra, sonata, sportage, sorento, cerato, k5, charger, challenger, 300, tahoe, malibu, patrol, altima, sentra, grand_cherokee, lx570");
        sb.AppendLine("- colorKey: white, black, silver, grey, blue, red, gold");
        sb.AppendLine("- plateCityKey: baghdad, erbil, basra, mosul, najaf, karbala, sulaymaniyah, anbar");
        sb.AppendLine("- bodyType: Suv, Sedan, Pickup");
        sb.AppendLine("- importSpec: Gcc, Us, Canada, Korea, OfficialDealer");
        sb.AppendLine();

        sb.AppendLine("REAL CATALOG (ID|Make Model Year|Color|PriceUSD|IraqiPrice|Spec|Paint|CleanScore|Badge|Plate|Neg|Engine|FloodFree):");
        foreach (var c in catalog)
        {
            sb.AppendLine($"{c.Id}|{c.MakeKey} {c.ModelKey} {c.Year}|{c.ColorKey}|${c.PriceUsd}|{IraqiPriceFormatter.ToIraqiArabic(c.PriceUsd)}|{c.ImportSpec}|{c.PaintStatus}|Clean{c.CleanlinessScore}|{c.DealBadge}|{c.PlateCityKey}|{(c.IsNegotiable ? "Neg" : "Fixed")}|{c.EngineEn}|FloodFree={c.FloodFree}|{c.Showroom.NameAr}");
        }
        sb.AppendLine();

        if (currentCars.Count > 0)
        {
            sb.AppendLine("CURRENTLY DISPLAYED CARS ON USER SCREEN (in rank order #1, #2, ...):");
            for (int i = 0; i < Math.Min(6, currentCars.Count); i++)
            {
                var c = currentCars[i];
                sb.AppendLine($"#{i + 1}: {c.Id} | {c.MakeAr} {c.ModelAr} {c.Year} | {c.ColorAr} | ${c.PriceUsd} ({c.PriceIraqiAr}) | {c.PaintAr} | Clean {c.CleanlinessScore}/100 | {c.MileageKm}km | {c.SpecAr} | {c.PlateAr} | {(c.IsNegotiable ? "بيها مجال" : "قفل")} | {c.Showroom.NameAr}");
            }
            sb.AppendLine();
        }

        if (activeQuery is not null)
        {
            sb.AppendLine($"ACTIVE FILTERS: makes=[{string.Join(",", activeQuery.MakeKeys)}], models=[{string.Join(",", activeQuery.ModelKeys)}], color={activeQuery.ColorKey ?? "any"}, maxPrice={activeQuery.MaxPriceUsd?.ToString() ?? "any"}, plate={activeQuery.PlateCityKey ?? "any"}");
        }

        if (recentHistory.Count > 0)
        {
            sb.AppendLine("RECENT CONVERSATION:");
            foreach (var h in recentHistory.TakeLast(6))
            {
                sb.AppendLine($"{(h.Role == "user" ? "USER" : "SAYARTY")}: {h.TextAr}");
            }
            sb.AppendLine();
        }

        sb.AppendLine($"TURN MODE: {(isFollowUp ? "FOLLOW_UP_IN_ACTIVE_SESSION" : "NEW_OR_CONTINUING_SEARCH")}");
        sb.AppendLine($"USER JUST SAID: \"{userTranscriptAr}\"");
        sb.AppendLine();

        sb.AppendLine("DECISION RULES:");
        sb.AppendLine("1. intent = 'thanks_goodbye' if user is thanking or wrapping up (e.g. 'ممتاز يعطيك الف عافيه', 'شكراً', 'تسلم', 'عاشت ايدك', 'كافي'). Set shouldContinueListening=false and give a warm short Baghdadi farewell ('الله يعافيك خويه وتدلل بأي وقت...').");
        sb.AppendLine("2. intent = 'list_all' if user asks to see the list/all cars (e.g. 'طلع لي لسته بالسيارات إذا أمكن', 'شنو عدكم اليوم', 'راويني السيارات'). Set resetPreviousFilters=true, requireFloodFree=true, shouldContinueListening=true.");
        sb.AppendLine("3. YES/NO CONTEXT: If SAYARTY's last message asked a question (e.g. 'تريد أرتبهن إلك من الأرخص؟') and USER answered affirmatively ('اي والله', 'اي نعم', 'اكيد', 'ياريت'), set intent='refine' and apply the action Sayarty offered (e.g. refineCheaper=true)!");
        sb.AppendLine("4. IRAQI SLANG: 'نضافه وشلعه وسرعه توب' / 'سيارة سريعة وقوية' / 'عزم' => preferPerformance=true, requireFloodFree=true. 'اقتصادية للدوام' => preferFuelEfficient=true. 'لقطات' => preferLoqta=true.");
        sb.AppendLine("5. intent = 'qa' if user asks a question about displayed car(s) (price, paint, mileage, showroom, specs, recommendation, or comparing #1 vs #2) WITHOUT requesting a new search filter. Write a concise, accurate, warm Baghdadi Arabic answer in naturalBaghdadiReplyAr using ONLY the real specs above (1-2 sentences max, friendly Baghdadi like 'تدلل خويه', never formal MSA!).");
        sb.AppendLine("6. intent = 'search' (set resetPreviousFilters=true if user switches to a brand-new car/criteria) or 'refine' (keep active filters and narrow down). Set requireFloodFree=true whenever user wants clean cars or cheaper options so flooded IQ-CAR-021 isn't pushed unless asked.");
        sb.AppendLine("7. naturalBaghdadiReplyAr MUST be short (1-2 warm Baghdadi sentences, purely Arabic, zero English) and accurate to the real catalog.");
        sb.AppendLine();

        sb.AppendLine("Return ONLY valid JSON with this exact shape (omit or null unused filter fields):");
        sb.AppendLine("""
        {
          "intent": "search | refine | list_all | qa | thanks_goodbye | clarify",
          "resetPreviousFilters": false,
          "shouldContinueListening": true,
          "makeKeys": null,
          "modelKeys": null,
          "minYear": null,
          "maxYear": null,
          "colorKey": null,
          "bodyType": null,
          "minPriceUsd": null,
          "maxPriceUsd": null,
          "importSpec": null,
          "plateCityKey": null,
          "requireZeroPaint": null,
          "requireFloodFree": null,
          "isNegotiable": null,
          "acceptsTradeIn": null,
          "preferFamilyFriendly": null,
          "preferFuelEfficient": null,
          "preferPerformance": null,
          "preferLoqta": null,
          "refineCheaper": null,
          "refineNewer": null,
          "highlightCarIds": null,
          "naturalBaghdadiReplyAr": "string",
          "naturalReplyEn": "string"
        }
        """);

        return sb.ToString();
    }
}
