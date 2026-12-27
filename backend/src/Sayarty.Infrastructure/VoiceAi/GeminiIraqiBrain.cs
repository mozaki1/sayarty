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
/// SINGLE-CALL multimodal Audio-In -> compact Iraqi JSON-Out (omitting null fields for ultra-low output token latency!).
/// Tolerant JsonElement parser ensures zero fallbacks from null booleans or omitted optional keys.
/// API key stays strictly on the server — NEVER inside the mobile app!
/// </summary>
public sealed class GeminiIraqiBrain(
    IHttpClientFactory httpClientFactory,
    string? apiKey,
    string model = "gemini-flash-latest") : IIraqiConversationBrain
{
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
                    maxOutputTokens = 1024,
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
                int firstBrace = rawJson.IndexOf('{');
                int lastBrace = rawJson.LastIndexOf('}');
                if (firstBrace >= 0 && lastBrace > firstBrace)
                    rawJson = rawJson[firstBrace..(lastBrace + 1)];

                if (string.IsNullOrWhiteSpace(rawJson)) return null;

                using var parsed = JsonDocument.Parse(rawJson);
                return ParseDecisionTolerant(parsed.RootElement);
            }
        }
        catch
        {
            return null;
        }
    }

    private static BrainDecision ParseDecisionTolerant(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            root = root[0];

        return new BrainDecision(
            Intent: GetString(root, "intent") ?? "search",
            ResetPreviousFilters: GetBool(root, "resetPreviousFilters") ?? false,
            ShouldContinueListening: GetBool(root, "shouldContinueListening") ?? true,
            MakeKeys: GetStringList(root, "makeKeys"),
            ModelKeys: GetStringList(root, "modelKeys"),
            MinYear: GetInt(root, "minYear"),
            MaxYear: GetInt(root, "maxYear"),
            ColorKey: GetString(root, "colorKey"),
            BodyType: GetString(root, "bodyType"),
            MinPriceUsd: GetInt(root, "minPriceUsd"),
            MaxPriceUsd: GetInt(root, "maxPriceUsd"),
            ImportSpec: GetString(root, "importSpec"),
            PlateCityKey: GetString(root, "plateCityKey"),
            RequireZeroPaint: GetBool(root, "requireZeroPaint"),
            RequireFloodFree: GetBool(root, "requireFloodFree"),
            IsNegotiable: GetBool(root, "isNegotiable"),
            AcceptsTradeIn: GetBool(root, "acceptsTradeIn"),
            PreferFamilyFriendly: GetBool(root, "preferFamilyFriendly"),
            PreferFuelEfficient: GetBool(root, "preferFuelEfficient"),
            PreferPerformance: GetBool(root, "preferPerformance"),
            PreferLoqta: GetBool(root, "preferLoqta"),
            RefineCheaper: GetBool(root, "refineCheaper"),
            RefineNewer: GetBool(root, "refineNewer"),
            HighlightCarIds: GetStringList(root, "highlightCarIds"),
            NaturalBaghdadiReplyAr: GetString(root, "naturalBaghdadiReplyAr"),
            NaturalReplyEn: GetString(root, "naturalReplyEn"),
            TranscriptAr: GetString(root, "transcriptAr"));
    }

    private static bool TryGetPropCI(JsonElement el, string name, out JsonElement val)
    {
        if (el.ValueKind == JsonValueKind.Object)
        {
            if (el.TryGetProperty(name, out val)) return true;
            foreach (var p in el.EnumerateObject())
            {
                if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    val = p.Value;
                    return true;
                }
            }
        }
        val = default;
        return false;
    }

    private static string? GetString(JsonElement el, string name)
    {
        if (!TryGetPropCI(el, name, out var v) || v.ValueKind != JsonValueKind.String) return null;
        var s = v.GetString()?.Trim();
        return string.IsNullOrWhiteSpace(s) || s.Equals("null", StringComparison.OrdinalIgnoreCase) ? null : s;
    }

    private static bool? GetBool(JsonElement el, string name)
    {
        if (!TryGetPropCI(el, name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.True) return true;
        if (v.ValueKind == JsonValueKind.False) return false;
        if (v.ValueKind == JsonValueKind.String && bool.TryParse(v.GetString(), out var b)) return b;
        return null;
    }

    private static int? GetInt(JsonElement el, string name)
    {
        if (!TryGetPropCI(el, name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i)) return i;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return (int)Math.Round(d);
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), out var s)) return s;
        return null;
    }

    private static List<string>? GetStringList(JsonElement el, string name)
    {
        if (!TryGetPropCI(el, name, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Array)
        {
            var list = new List<string>();
            foreach (var item in v.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var s = item.GetString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                }
            }
            return list.Count > 0 ? list : null;
        }
        if (v.ValueKind == JsonValueKind.String)
        {
            var s = v.GetString()?.Trim();
            return string.IsNullOrWhiteSpace(s) ? null : [s];
        }
        return null;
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
            sb.AppendLine("FIRST: Transcribe the attached Iraqi Arabic audio verbatim into 'transcriptAr' (preserve Iraqi dialect: أكو، ماكو، شدة، شدتين، دفتر، ورقة، مونيكا، أوباما، توسان، سبورتج، سانتافي، وارد خليجي، بدون صبغ، شلعة، رقم بغداد).");
        }
        sb.AppendLine("Use ONLY real catalog cars below. Currency: 1 شدة/دفتر=$10000, شدتين=$20000, نص شدة=$5000, 1 ورقة=$100.");
        sb.AppendLine("makeKeys: toyota,hyundai,kia,dodge,chrysler,chevrolet,nissan,jeep,lexus");
        sb.AppendLine("modelKeys: land_cruiser,prado,rav4,camry,corolla,hilux,tucson,santafe,elantra,sonata,sportage,sorento,cerato,k5,charger,challenger,300,tahoe,malibu,patrol,altima,sentra,grand_cherokee,lx570");
        sb.AppendLine("colorKey: white,black,silver,grey,blue,red,gold | plateCityKey: baghdad,erbil,basra,mosul,najaf,karbala,sulaymaniyah,anbar | bodyType: Suv,Sedan,Pickup | importSpec: Gcc,Us,Canada,Korea,OfficialDealer");

        sb.AppendLine("CATALOG:");
        foreach (var c in catalog)
        {
            sb.AppendLine($"{c.Id}|{c.MakeKey} {c.ModelKey} {c.Year}|{c.ColorKey}|${c.PriceUsd}|{IraqiPriceFormatter.ToIraqiArabic(c.PriceUsd)}|{c.ImportSpec}|{c.PaintStatus}|Clean{c.CleanlinessScore}|{c.DealBadge}|{c.PlateCityKey}|{(c.IsNegotiable ? "Neg" : "Fix")}|{c.EngineEn}|FloodFree={c.FloodFree}|{c.Showroom.NameAr}");
        }

        if (currentCars.Count > 0)
        {
            sb.AppendLine("DISPLAYED (#1,#2...):");
            for (int i = 0; i < Math.Min(5, currentCars.Count); i++)
            {
                var c = currentCars[i];
                sb.AppendLine($"#{i + 1}:{c.Id}|{c.MakeAr} {c.ModelAr} {c.Year}|{c.ColorAr}|${c.PriceUsd}({c.PriceIraqiAr})|{c.PaintAr}|Clean{c.CleanlinessScore}|{c.MileageKm}km|{c.SpecAr}|{c.PlateAr}|{(c.IsNegotiable ? "بيها مجال" : "قفل")}|{c.Showroom.NameAr}");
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

        sb.AppendLine("RULES: 1) thanks/goodbye ('ممتاز يعطيك الف عافيه','شكراً','تسلم')=>intent='thanks_goodbye',shouldContinueListening=false. 2) 'طلع لي لسته'/'شنو عدكم'=>intent='list_all',resetPreviousFilters=true,requireFloodFree=true. 3) If last A asked a question (e.g. 'تريد أرتبهن إلك من الأرخص؟') and U says 'اي/نعم/اي والله'=>intent='refine',refineCheaper=true. 4) 'شلعه وسرعه توب'=>'preferPerformance':true,'requireFloodFree':true. 5) Q&A/comparison about displayed cars=>intent='qa'. 6) Keep naturalBaghdadiReplyAr VERY SHORT (1 warm Baghdadi sentence, <=16 Arabic words, zero English!).");
        sb.AppendLine("IMPORTANT FOR SPEED: Return a COMPACT JSON object containing ONLY the fields that apply — OMIT all null/false/unused fields! Always include: transcriptAr (if audio), intent, shouldContinueListening, and naturalBaghdadiReplyAr (for qa/list_all/thanks_goodbye/clarify/performance). Allowed optional keys: resetPreviousFilters, makeKeys, modelKeys, minYear, maxYear, colorKey, bodyType, minPriceUsd, maxPriceUsd, importSpec, plateCityKey, requireZeroPaint, requireFloodFree, isNegotiable, acceptsTradeIn, preferFamilyFriendly, preferFuelEfficient, preferPerformance, preferLoqta, refineCheaper, refineNewer, highlightCarIds, naturalReplyEn.");

        return sb.ToString();
    }
}
