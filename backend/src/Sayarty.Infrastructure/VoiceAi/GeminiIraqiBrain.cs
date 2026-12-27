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
/// Supports SINGLE-CALL multimodal Audio-In -> Iraqi JSON-Out (transcribes + understands intent/slang/Q&A in 1 fast call, cutting latency in half!).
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
        string? userTranscriptAr,
        bool isFollowUp,
        ParsedIraqiQuery? activeQuery,
        IReadOnlyList<ConversationHistoryTurn> recentHistory,
        IReadOnlyList<RankedCarDto> currentCars,
        IReadOnlyList<CarListing> catalog,
        string? audioBase64 = null,
        string? audioMimeType = null,
        CancellationToken ct = default)
    {
        bool hasAudio = !string.IsNullOrWhiteSpace(audioBase64);
        if (!IsConfigured || (!hasAudio && string.IsNullOrWhiteSpace(userTranscriptAr)))
            return null;

        try
        {
            string prompt = BuildGroundedPrompt(userTranscriptAr, hasAudio, isFollowUp, activeQuery, recentHistory, currentCars, catalog);
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={Uri.EscapeDataString(apiKey!)}";

            var partsList = new List<object> { new { text = prompt } };
            if (hasAudio)
            {
                string cleanMime = string.IsNullOrWhiteSpace(audioMimeType) ? "audio/mp4" : audioMimeType.Split(';')[0].Trim();
                partsList.Add(new
                {
                    inline_data = new
                    {
                        mime_type = cleanMime,
                        data = audioBase64!
                    }
                });
            }

            var payload = new
            {
                contents = new[]
                {
                    new { parts = partsList.ToArray() }
                },
                generationConfig = new
                {
                    temperature = 0.15,
                    maxOutputTokens = 550,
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
            return null;
        }
    }

    private static string BuildGroundedPrompt(
        string? userTranscriptAr,
        bool hasAudio,
        bool isFollowUp,
        ParsedIraqiQuery? activeQuery,
        IReadOnlyList<ConversationHistoryTurn> recentHistory,
        IReadOnlyList<RankedCarDto> currentCars,
        IReadOnlyList<CarListing> catalog)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are the closed Iraqi conversational AI brain for 'سيارتي' (Sayarty), an Iraqi car marketplace.");
        if (hasAudio)
        {
            sb.AppendLine("FIRST: Listen carefully to the attached Iraqi Arabic audio and transcribe the exact spoken Iraqi Arabic verbatim into 'transcriptAr' (do NOT translate to MSA; recognize Iraqi car terms: أكو، ماكو، شدة، شدتين، دفتر، ورقة، مونيكا، أوباما، توسان، سبورتج، سانتافي، وارد خليجي، بدون صبغ، شلعة، رقم بغداد).");
        }
        sb.AppendLine("Use conversation history + REAL catalog data below. NEVER invent cars, prices, or showrooms.");
        sb.AppendLine("Iraqi currency: 1 شدة/دفتر=$10000, شدتين=$20000, نص شدة=$5000, 1 ورقة=$100.");
        sb.AppendLine("VALID makeKeys: toyota,hyundai,kia,dodge,chrysler,chevrolet,nissan,jeep,lexus");
        sb.AppendLine("VALID modelKeys: land_cruiser,prado,rav4,camry,corolla,hilux,tucson,santafe,elantra,sonata,sportage,sorento,cerato,k5,charger,challenger,300,tahoe,malibu,patrol,altima,sentra,grand_cherokee,lx570");
        sb.AppendLine("VALID colorKey: white,black,silver,grey,blue,red,gold | plateCityKey: baghdad,erbil,basra,mosul,najaf,karbala,sulaymaniyah,anbar | bodyType: Suv,Sedan,Pickup | importSpec: Gcc,Us,Canada,Korea,OfficialDealer");

        sb.AppendLine("CATALOG:");
        foreach (var c in catalog)
        {
            sb.AppendLine($"{c.Id}|{c.MakeKey} {c.ModelKey} {c.Year}|{c.ColorKey}|${c.PriceUsd}|{IraqiPriceFormatter.ToIraqiArabic(c.PriceUsd)}|{c.ImportSpec}|{c.PaintStatus}|Clean{c.CleanlinessScore}|{c.DealBadge}|{c.PlateCityKey}|{(c.IsNegotiable ? "Neg" : "Fix")}|{c.EngineEn}|FloodFree={c.FloodFree}|{c.Showroom.NameAr}");
        }

        if (currentCars.Count > 0)
        {
            sb.AppendLine("DISPLAYED CARS (#1, #2...):");
            for (int i = 0; i < Math.Min(5, currentCars.Count); i++)
            {
                var c = currentCars[i];
                sb.AppendLine($"#{i + 1}:{c.Id}|{c.MakeAr} {c.ModelAr} {c.Year}|{c.ColorAr}|${c.PriceUsd} ({c.PriceIraqiAr})|{c.PaintAr}|Clean{c.CleanlinessScore}|{c.MileageKm}km|{c.SpecAr}|{c.PlateAr}|{(c.IsNegotiable ? "بيها مجال" : "قفل")}|{c.Showroom.NameAr}");
            }
        }

        if (activeQuery is not null)
        {
            sb.AppendLine($"ACTIVE: makes=[{string.Join(",", activeQuery.MakeKeys)}],models=[{string.Join(",", activeQuery.ModelKeys)}],color={activeQuery.ColorKey ?? "any"},max=${activeQuery.MaxPriceUsd?.ToString() ?? "any"}");
        }

        if (recentHistory.Count > 0)
        {
            sb.AppendLine("HISTORY:");
            foreach (var h in recentHistory.TakeLast(4))
            {
                sb.AppendLine($"{(h.Role == "user" ? "U" : "A")}: {h.TextAr}");
            }
        }

        sb.AppendLine($"MODE: {(isFollowUp ? "FOLLOW_UP" : "NEW_SEARCH")}");
        if (!hasAudio)
        {
            sb.AppendLine($"USER SAID: \"{userTranscriptAr}\"");
        }

        sb.AppendLine("RULES: 1) thanks/goodbye ('ممتاز يعطيك الف عافيه','شكراً','تسلم') => intent='thanks_goodbye', shouldContinueListening=false. 2) 'طلع لي لسته'/'شنو عدكم' => intent='list_all', resetPreviousFilters=true, requireFloodFree=true. 3) If last A asked a question (e.g. 'تريد أرتبهن إلك من الأرخص؟') and U says 'اي/نعم/اي والله' => intent='refine' with refineCheaper=true. 4) 'شلعه وسرعه توب'/'عزم' => preferPerformance=true, requireFloodFree=true. 5) Question/comparison about displayed cars => intent='qa'. 6) Keep naturalBaghdadiReplyAr VERY SHORT & PUNCHY (1 warm colloquial Baghdadi sentence, max 18 Arabic words, zero English!).");

        sb.AppendLine("""
        Return ONLY JSON:
        {"transcriptAr":"exact Iraqi Arabic","intent":"search|refine|list_all|qa|thanks_goodbye|clarify","resetPreviousFilters":false,"shouldContinueListening":true,"makeKeys":null,"modelKeys":null,"minYear":null,"maxYear":null,"colorKey":null,"bodyType":null,"minPriceUsd":null,"maxPriceUsd":null,"importSpec":null,"plateCityKey":null,"requireZeroPaint":null,"requireFloodFree":null,"isNegotiable":null,"acceptsTradeIn":null,"preferFamilyFriendly":null,"preferFuelEfficient":null,"preferPerformance":null,"preferLoqta":null,"refineCheaper":null,"refineNewer":null,"highlightCarIds":null,"naturalBaghdadiReplyAr":"string","naturalReplyEn":"string"}
        """);

        return sb.ToString();
    }
}
