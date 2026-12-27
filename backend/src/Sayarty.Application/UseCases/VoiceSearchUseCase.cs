using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Application.Ontology;
using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.UseCases;

/// <summary>
/// Focused Use Case (SRP + ISP + DIP): Hybrid Closed Iraqi Engine combining:
/// 1) SINGLE-CALL Multimodal GeminiIraqiBrain (Audio-In -> Iraqi Transcript + Grounded JSON in 1 fast call, saving ~3.2s/turn!)
/// 2) Deterministic IraqiDialectParser + SayartyRanker for exact Shadda/Waraqa math, CleanlinessScore, FairPrice, and zero-hallucination catalog grounding.
/// 3) Optional deferred TTS (DeferTts=true + POST /api/v1/voice/speak) so UI renders transcript & cars immediately while voice streams right behind!
/// </summary>
public sealed class VoiceSearchUseCase(
    IMultimodalVoiceProvider voiceProvider,
    IIraqiVoiceSynthesizer voiceSynthesizer,
    IIraqiConversationBrain conversationBrain,
    IIraqiDialectParser parser,
    ICarCatalogRepository catalogRepository,
    IVoiceSessionStore sessionStore,
    ISayartyRanker ranker,
    IIraqiReplyComposer replyComposer,
    IFlywheelLogger flywheelLogger) : IVoiceSearchUseCase
{
    public async Task<VoiceSearchResponse> SearchAsync(VoiceSearchRequest request, CancellationToken ct = default)
        => await ProcessTurnAsync(request, isFollowUp: false, ct);

    public async Task<VoiceSearchResponse> RefineAsync(VoiceSearchRequest request, CancellationToken ct = default)
        => await ProcessTurnAsync(request, isFollowUp: true, ct);

    private async Task<VoiceSearchResponse> ProcessTurnAsync(
        VoiceSearchRequest request,
        bool isFollowUp,
        CancellationToken ct)
    {
        string sessionId = EnsureSessionId(request.SessionId);
        var catalog = await catalogRepository.GetAllAsync(ct);
        var previous = await sessionStore.GetAsync(sessionId, ct);
        var history = await sessionStore.GetHistoryAsync(sessionId, ct);
        var previousOutcome = previous is not null ? ranker.Rank(catalog, previous) : null;
        var currentCars = previousOutcome?.Cars ?? [];

        bool hasAudio = !string.IsNullOrWhiteSpace(request.AudioBase64);
        string transcript = (request.TranscriptText ?? string.Empty).Trim();
        BrainDecision? brain = null;

        // FAST PATH (saves ~3.2s/turn): ONE single multimodal Gemini call transcribes AND understands the Iraqi turn!
        if (hasAudio && conversationBrain.IsConfigured)
        {
            brain = await conversationBrain.UnderstandTurnAsync(
                userTranscriptAr: null,
                isFollowUp: isFollowUp,
                activeQuery: previous,
                recentHistory: history,
                currentCars: currentCars,
                catalog: catalog,
                audioBase64: request.AudioBase64,
                audioMimeType: request.AudioMimeType,
                ct: ct);

            if (!string.IsNullOrWhiteSpace(brain?.TranscriptAr))
            {
                transcript = brain.TranscriptAr.Trim();
            }
            else
            {
                transcript = await ResolveTranscriptAsync(request, ct);
                brain = null;
            }
        }
        else if (hasAudio)
        {
            transcript = await ResolveTranscriptAsync(request, ct);
        }

        // Text-only turn (or STT fallback): consult Iraqi Brain when configured
        if (brain is null && conversationBrain.IsConfigured && !string.IsNullOrWhiteSpace(transcript))
        {
            brain = await conversationBrain.UnderstandTurnAsync(
                userTranscriptAr: transcript,
                isFollowUp: isFollowUp,
                activeQuery: previous,
                recentHistory: history,
                currentCars: currentCars,
                catalog: catalog,
                ct: ct);
        }

        // 2. Social / Thanks / Farewell ("ممتاز يعطيك الف عافيه", "شكراً", "تسلم") -> warm reply + stop auto-listen!
        if (brain?.Intent.Equals("thanks_goodbye", StringComparison.OrdinalIgnoreCase) == true)
        {
            var kept = EnsureKeptOutcome(previousOutcome, catalog, previous);
            string ar = !string.IsNullOrWhiteSpace(brain.NaturalBaghdadiReplyAr)
                ? brain.NaturalBaghdadiReplyAr!
                : "الله يعافيك خويه وتدلل بأي وقت! إذا احتجت أي سيارة ثانية بس اضغط المايك وأنا حاضر.";
            string en = !string.IsNullOrWhiteSpace(brain.NaturalReplyEn)
                ? brain.NaturalReplyEn!
                : "You're very welcome! Tap the mic anytime you need another car.";

            return await BuildDirectResponseAsync(
                sessionId, transcript, previous ?? new ParsedIraqiQuery { ListAllCars = true }, kept,
                ar, en, eventType: "voice_social", shouldAutoListen: false, deferTts: request.DeferTts, ct);
        }

        var deterministicSocial = replyComposer.TryComposeSocialReply(transcript);
        if (brain is null && deterministicSocial is not null)
        {
            var kept = EnsureKeptOutcome(previousOutcome, catalog, previous);
            return await BuildDirectResponseAsync(
                sessionId, transcript, previous ?? new ParsedIraqiQuery { ListAllCars = true }, kept,
                deterministicSocial.Value.ReplyAr, deterministicSocial.Value.ReplyEn,
                eventType: "voice_social", shouldAutoListen: false, deferTts: request.DeferTts, ct);
        }

        // 3. Direct Q&A / Comparison ("بيها صبغ؟", "قارن بين الأولى والثانية", "شقد سعرها؟")
        if (brain?.Intent.Equals("qa", StringComparison.OrdinalIgnoreCase) == true && currentCars.Count > 0)
        {
            var keptOutcome = ApplyOptionalHighlight(previousOutcome!, brain.HighlightCarIds, catalog, previous!);
            string ar = !string.IsNullOrWhiteSpace(brain.NaturalBaghdadiReplyAr)
                ? brain.NaturalBaghdadiReplyAr!
                : replyComposer.TryAnswerFollowUpQuestion(transcript, keptOutcome.Cars)?.ReplyAr
                  ?? "تدلل خويه، كل تفاصيل السيارة موجودة قدامك وتكدر تضغط عليها للتواصل المباشر.";
            string en = !string.IsNullOrWhiteSpace(brain.NaturalReplyEn)
                ? brain.NaturalReplyEn!
                : "Here are the details for the car you asked about.";

            return await BuildDirectResponseAsync(
                sessionId, transcript, previous!, keptOutcome,
                ar, en, eventType: "voice_qa", shouldAutoListen: brain.ShouldContinueListening, deferTts: request.DeferTts, ct);
        }

        var deterministicDelta = parser.Parse(transcript);

        // Deterministic Q&A fallback when Brain is offline (e.g. unit tests)
        if (brain is null && isFollowUp && previous is not null && !HasAnyFilterDelta(deterministicDelta))
        {
            if (IsAffirmativeIraqiReply(transcript) && LastAssistantAskedForCheaper(history))
            {
                deterministicDelta.RefineCheaper = true;
            }
            else
            {
                var qaAnswer = replyComposer.TryAnswerFollowUpQuestion(transcript, currentCars);
                if (qaAnswer is not null)
                {
                    return await BuildDirectResponseAsync(
                        sessionId, transcript, previous, previousOutcome!,
                        qaAnswer.Value.ReplyAr, qaAnswer.Value.ReplyEn,
                        eventType: "voice_qa", shouldAutoListen: true, deferTts: request.DeferTts, ct);
                }

                return await BuildDirectResponseAsync(
                    sessionId, transcript, previous, previousOutcome!,
                    replyAr: "ما فهمت التعديل بالضبط خويه، تكدر تكولّي أرخص شوية، أو لون أبيض، أو تسألني شكد سعرها وبيها صبغ لو لا.",
                    replyEn: "Didn't catch that follow-up — try asking for cheaper options, a color, or ask about price, paint, or mileage.",
                    eventType: "voice_refine_clarify", shouldAutoListen: true, deferTts: request.DeferTts, ct);
            }
        }

        // 4. Clarify intent from Brain
        if (brain?.Intent.Equals("clarify", StringComparison.OrdinalIgnoreCase) == true && previousOutcome is not null)
        {
            string ar = !string.IsNullOrWhiteSpace(brain.NaturalBaghdadiReplyAr)
                ? brain.NaturalBaghdadiReplyAr!
                : "تدلل خويه، كولّي شنو نوع السيارة أو الميزانية ببالك وأطلعلك أنظف الخيارات فوراً.";
            string en = !string.IsNullOrWhiteSpace(brain.NaturalReplyEn)
                ? brain.NaturalReplyEn!
                : "Tell me what car type or budget you have in mind and I'll find the cleanest matches.";

            return await BuildDirectResponseAsync(
                sessionId, transcript, previous!, previousOutcome,
                ar, en, eventType: "voice_clarify", shouldAutoListen: brain.ShouldContinueListening, deferTts: request.DeferTts, ct);
        }

        // 5. Build the authoritative query (merging closed deterministic parser + Brain intelligence!)
        bool treatAsFollowUp = isFollowUp && previous is not null && !(brain?.ResetPreviousFilters ?? false)
                               && !(brain?.Intent.Equals("list_all", StringComparison.OrdinalIgnoreCase) ?? false)
                               && !deterministicDelta.ListAllCars;

        ParsedIraqiQuery effectiveQuery;
        if (brain?.Intent.Equals("list_all", StringComparison.OrdinalIgnoreCase) == true || deterministicDelta.ListAllCars)
        {
            effectiveQuery = new ParsedIraqiQuery
            {
                RawTranscript = transcript,
                ListAllCars = true,
                RequireFloodFree = true,
                RefineCheaper = brain?.RefineCheaper == true || deterministicDelta.RefineCheaper,
                RefineNewer = brain?.RefineNewer == true || deterministicDelta.RefineNewer
            };
        }
        else if (treatAsFollowUp)
        {
            effectiveQuery = parser.MergeFollowUp(previous!, transcript);
            if (deterministicDelta.RefineCheaper)
                effectiveQuery.RefineCheaper = true;
            if (brain is not null)
                ApplyBrainDecision(effectiveQuery, brain, isMerging: true);
        }
        else
        {
            effectiveQuery = deterministicDelta;
            if (brain is not null)
                ApplyBrainDecision(effectiveQuery, brain, isMerging: false);
        }

        // Smart "ماكو أرخص شوية؟" price-step & flooded-salvage safety guard
        bool askedCheaper = effectiveQuery.RefineCheaper && (deterministicDelta.RefineCheaper || brain?.RefineCheaper == true);
        if (treatAsFollowUp && askedCheaper && effectiveQuery.MaxPriceUsd is null && currentCars.Count > 0)
        {
            effectiveQuery.RequireFloodFree ??= true;

            var cleanCurrent = currentCars.Where(c => c.CleanlinessScore >= 60).ToList();
            var pool = cleanCurrent.Count > 0 ? cleanCurrent : currentCars;
            var currentTop = pool[0];
            int cheapestInCurrent = pool.Min(c => c.PriceUsd);

            if (pool.Count == 1 && effectiveQuery.ModelKeys.Count > 0)
            {
                effectiveQuery.ModelKeys.Clear();
                effectiveQuery.MaxPriceUsd = Math.Max(5000, currentTop.PriceUsd - 500);
            }
            else if (currentTop.PriceUsd > cheapestInCurrent)
            {
                effectiveQuery.MaxPriceUsd = Math.Max(cheapestInCurrent, currentTop.PriceUsd - 500);
            }
            else
            {
                effectiveQuery.MaxPriceUsd = Math.Max(5000, (int)Math.Round(cheapestInCurrent * 0.90 / 100.0) * 100);
            }
        }

        await sessionStore.SaveAsync(sessionId, effectiveQuery, ct);

        var outcome = ranker.Rank(catalog, effectiveQuery);
        var (chipsAr, chipsEn) = replyComposer.BuildUnderstoodChips(effectiveQuery);
        var (composedAr, composedEn) = replyComposer.ComposeSpokenReply(outcome, effectiveQuery, treatAsFollowUp);

        bool useBrainReply = brain is not null
            && !string.IsNullOrWhiteSpace(brain.NaturalBaghdadiReplyAr)
            && (brain.Intent is "list_all" or "clarify" || (outcome.ExactMatch && effectiveQuery.PreferPerformance));

        string replyAr = useBrainReply ? brain!.NaturalBaghdadiReplyAr! : composedAr;
        string replyEn = useBrainReply && !string.IsNullOrWhiteSpace(brain!.NaturalReplyEn) ? brain.NaturalReplyEn! : composedEn;
        bool shouldAutoListen = brain?.ShouldContinueListening ?? true;

        SynthesizedAudio? audio = request.DeferTts ? null : await TrySynthesizeAsync(replyAr, ct);
        await sessionStore.AppendHistoryAsync(sessionId, transcript, replyAr, ct);

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: isFollowUp ? "voice_refine" : "voice_search",
            SessionId: sessionId,
            TranscriptAr: transcript,
            ResultCount: outcome.Cars.Count,
            RelaxedApplied: !outcome.ExactMatch,
            ListingId: outcome.Cars.FirstOrDefault()?.Id,
            Notes: $"Exact={outcome.ExactMatch}; Brain={brain?.Intent ?? "offline"}; SingleCall={hasAudio && brain is not null}; Chips={string.Join(",", chipsEn)}"), ct);

        return new VoiceSearchResponse(
            SessionId: sessionId,
            TranscriptAr: transcript,
            SpokenReplyAr: replyAr,
            SpokenReplyEn: replyEn,
            SpokenAudioBase64: audio?.Base64Data,
            SpokenAudioMimeType: audio?.MimeType,
            SpokenAudioEngine: audio?.EngineLabel,
            UnderstoodChipsAr: chipsAr,
            UnderstoodChipsEn: chipsEn,
            ExactMatch: outcome.ExactMatch,
            RelaxedReasonAr: outcome.RelaxedReasonAr,
            RelaxedReasonEn: outcome.RelaxedReasonEn,
            Cars: outcome.Cars,
            ShouldAutoListen: shouldAutoListen);
    }

    private async Task<VoiceSearchResponse> BuildDirectResponseAsync(
        string sessionId,
        string transcript,
        ParsedIraqiQuery activeQuery,
        RankerOutcome keptOutcome,
        string replyAr,
        string replyEn,
        string eventType,
        bool shouldAutoListen,
        bool deferTts,
        CancellationToken ct)
    {
        var (chipsAr, chipsEn) = replyComposer.BuildUnderstoodChips(activeQuery);
        SynthesizedAudio? audio = deferTts ? null : await TrySynthesizeAsync(replyAr, ct);
        await sessionStore.AppendHistoryAsync(sessionId, transcript, replyAr, ct);

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: eventType,
            SessionId: sessionId,
            TranscriptAr: transcript,
            ResultCount: keptOutcome.Cars.Count,
            RelaxedApplied: !keptOutcome.ExactMatch,
            ListingId: keptOutcome.Cars.FirstOrDefault()?.Id,
            Notes: $"Direct={eventType}; AutoListen={shouldAutoListen}; Chips={string.Join(",", chipsEn)}"), ct);

        return new VoiceSearchResponse(
            SessionId: sessionId,
            TranscriptAr: transcript,
            SpokenReplyAr: replyAr,
            SpokenReplyEn: replyEn,
            SpokenAudioBase64: audio?.Base64Data,
            SpokenAudioMimeType: audio?.MimeType,
            SpokenAudioEngine: audio?.EngineLabel,
            UnderstoodChipsAr: chipsAr,
            UnderstoodChipsEn: chipsEn,
            ExactMatch: keptOutcome.ExactMatch,
            RelaxedReasonAr: keptOutcome.RelaxedReasonAr,
            RelaxedReasonEn: keptOutcome.RelaxedReasonEn,
            Cars: keptOutcome.Cars,
            ShouldAutoListen: shouldAutoListen);
    }

    private static void ApplyBrainDecision(ParsedIraqiQuery target, BrainDecision b, bool isMerging)
    {
        if (b.ModelKeys is { Count: > 0 })
        {
            target.ModelKeys.Clear();
            target.ModelKeys.AddRange(b.ModelKeys.Where(k => !string.IsNullOrWhiteSpace(k)));
            target.ListAllCars = false;
        }
        if (b.MakeKeys is { Count: > 0 })
        {
            if (b.ModelKeys is null or { Count: 0 } && isMerging)
                target.ModelKeys.Clear();
            target.MakeKeys.Clear();
            target.MakeKeys.AddRange(b.MakeKeys.Where(k => !string.IsNullOrWhiteSpace(k)));
            target.ListAllCars = false;
        }
        if (b.MinYear.HasValue && !target.MinYear.HasValue) target.MinYear = b.MinYear;
        if (b.MaxYear.HasValue && !target.MaxYear.HasValue) target.MaxYear = b.MaxYear;
        if (!string.IsNullOrWhiteSpace(b.ColorKey)) target.ColorKey = b.ColorKey;
        if (!string.IsNullOrWhiteSpace(b.PlateCityKey)) target.PlateCityKey = b.PlateCityKey;
        if (!string.IsNullOrWhiteSpace(b.BodyType) && Enum.TryParse<BodyType>(b.BodyType, true, out var bt))
            target.BodyType = bt;
        if (!string.IsNullOrWhiteSpace(b.ImportSpec) && Enum.TryParse<ImportSpec>(b.ImportSpec, true, out var spec))
            target.ImportSpec = spec;

        if (b.MinPriceUsd is > 0 && !target.MinPriceUsd.HasValue) target.MinPriceUsd = b.MinPriceUsd;
        if (b.MaxPriceUsd is > 0 && !target.MaxPriceUsd.HasValue) target.MaxPriceUsd = b.MaxPriceUsd;

        if (b.RequireZeroPaint.HasValue) target.RequireZeroPaint = b.RequireZeroPaint;
        if (b.RequireFloodFree.HasValue) target.RequireFloodFree = b.RequireFloodFree;
        if (b.IsNegotiable.HasValue) target.IsNegotiable = b.IsNegotiable;
        if (b.AcceptsTradeIn.HasValue) target.AcceptsTradeIn = b.AcceptsTradeIn;
        if (b.PreferFamilyFriendly == true) target.PreferFamilyFriendly = true;
        if (b.PreferFuelEfficient == true) target.PreferFuelEfficient = true;
        if (b.PreferPerformance == true) { target.PreferPerformance = true; target.RequireFloodFree ??= true; }
        if (b.PreferLoqta == true) target.PreferLoqta = true;
        if (b.RefineCheaper == true) target.RefineCheaper = true;
        if (b.RefineNewer == true) target.RefineNewer = true;
    }

    private RankerOutcome EnsureKeptOutcome(RankerOutcome? previousOutcome, IReadOnlyList<CarListing> catalog, ParsedIraqiQuery? previous)
    {
        if (previousOutcome is not null) return previousOutcome;
        return ranker.Rank(catalog, previous ?? new ParsedIraqiQuery { ListAllCars = true, RequireFloodFree = true });
    }

    private RankerOutcome ApplyOptionalHighlight(
        RankerOutcome keptOutcome,
        List<string>? highlightIds,
        IReadOnlyList<CarListing> catalog,
        ParsedIraqiQuery activeQuery)
    {
        if (highlightIds is null or { Count: 0 }) return keptOutcome;
        var highlighted = new List<RankedCarDto>();
        foreach (var id in highlightIds)
        {
            var existing = keptOutcome.Cars.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                highlighted.Add(existing);
                continue;
            }
            var fromCatalog = catalog.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if (fromCatalog is not null)
                highlighted.Add(ranker.MapToDto(fromCatalog, ranker.ComputeScore(fromCatalog, activeQuery, DateTimeOffset.UtcNow)));
        }

        if (highlighted.Count == 0) return keptOutcome;
        var remaining = keptOutcome.Cars.Where(c => !highlighted.Any(h => h.Id == c.Id));
        return keptOutcome with { Cars = [.. highlighted, .. remaining] };
    }

    private static bool IsAffirmativeIraqiReply(string transcript)
    {
        var norm = ArabicTextNormalizer.Normalize(transcript);
        if (string.IsNullOrWhiteSpace(norm)) return false;
        string[] yesTerms = ["اي والله", "اي نعم", "اي عفيه", "اي ياريت", "نعم", "اكيد", "تمام", "ماشي", "اوكي", "yes"];
        return norm is "اي" or "إي" or "أي" or "ايه" || yesTerms.Any(t => norm.Contains(ArabicTextNormalizer.Normalize(t), StringComparison.Ordinal));
    }

    private static bool LastAssistantAskedForCheaper(IReadOnlyList<ConversationHistoryTurn> history)
    {
        var lastAssistant = history.LastOrDefault(h => h.Role == "assistant")?.TextAr;
        if (string.IsNullOrWhiteSpace(lastAssistant)) return false;
        var norm = ArabicTextNormalizer.Normalize(lastAssistant);
        return norm.Contains("من الارخص") || norm.Contains("ارخص شويه");
    }

    private async Task<SynthesizedAudio?> TrySynthesizeAsync(string replyAr, CancellationToken ct)
    {
        if (!voiceSynthesizer.IsConfigured) return null;
        try { return await voiceSynthesizer.SynthesizeIraqiAudioAsync(replyAr, ct); }
        catch { return null; }
    }

    private static bool HasAnyFilterDelta(ParsedIraqiQuery delta) =>
        delta.ModelKeys.Count > 0 ||
        delta.MakeKeys.Count > 0 ||
        delta.MinYear.HasValue ||
        delta.MaxYear.HasValue ||
        delta.ColorKey is not null ||
        delta.BodyType.HasValue ||
        delta.MinPriceUsd.HasValue ||
        delta.MaxPriceUsd.HasValue ||
        delta.ImportSpec.HasValue ||
        delta.PlateCityKey is not null ||
        delta.RequireZeroPaint.HasValue ||
        delta.RequireCleanChassis.HasValue ||
        delta.RequireIntactAirbags.HasValue ||
        delta.RequireFloodFree.HasValue ||
        delta.IsNegotiable.HasValue ||
        delta.AcceptsTradeIn.HasValue ||
        delta.PreferFuelEfficient ||
        delta.PreferFamilyFriendly ||
        delta.PreferPerformance ||
        delta.PreferLoqta ||
        delta.ListAllCars ||
        delta.RefineCheaper ||
        delta.RefineNewer;

    private async Task<string> ResolveTranscriptAsync(VoiceSearchRequest req, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(req.AudioBase64))
            return await voiceProvider.TranscribeIraqiAudioAsync(req.AudioBase64, req.AudioMimeType ?? "audio/mp4", ct);

        return (req.TranscriptText ?? string.Empty).Trim();
    }

    private static string EnsureSessionId(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? $"SES-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
            : id;
}
