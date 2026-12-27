using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.UseCases;

/// <summary>
/// Focused Use Case (SRP + ISP + DIP): Handles Iraqi Voice Search and stateful multi-turn follow-ups & Q&A.
/// </summary>
public sealed class VoiceSearchUseCase(
    IMultimodalVoiceProvider voiceProvider,
    IIraqiVoiceSynthesizer voiceSynthesizer,
    IIraqiDialectParser parser,
    ICarCatalogRepository catalogRepository,
    IVoiceSessionStore sessionStore,
    ISayartyRanker ranker,
    IIraqiReplyComposer replyComposer,
    IFlywheelLogger flywheelLogger) : IVoiceSearchUseCase
{
    public async Task<VoiceSearchResponse> SearchAsync(VoiceSearchRequest request, CancellationToken ct = default)
    {
        string transcript = await ResolveTranscriptAsync(request, ct);
        string sessionId = EnsureSessionId(request.SessionId);

        ParsedIraqiQuery query = parser.Parse(transcript);
        await sessionStore.SaveAsync(sessionId, query, ct);

        return await ExecuteRankedSearchAsync(sessionId, transcript, query, "voice_search", isFollowUp: false, ct);
    }

    public async Task<VoiceSearchResponse> RefineAsync(VoiceSearchRequest request, CancellationToken ct = default)
    {
        string transcript = await ResolveTranscriptAsync(request, ct);
        string sessionId = EnsureSessionId(request.SessionId);

        var previous = await sessionStore.GetAsync(sessionId, ct);
        if (previous is null)
        {
            ParsedIraqiQuery fresh = parser.Parse(transcript);
            await sessionStore.SaveAsync(sessionId, fresh, ct);
            return await ExecuteRankedSearchAsync(sessionId, transcript, fresh, "voice_refine", isFollowUp: false, ct);
        }

        var catalog = await catalogRepository.GetAllAsync(ct);
        var previousOutcome = ranker.Rank(catalog, previous);
        var delta = parser.Parse(transcript);
        bool hasDeltaFilter = HasAnyFilterDelta(delta);

        // 1. Conversational Iraqi Q&A about the current displayed car(s) (e.g. "شقد سعرها؟", "بيها صبغ؟", "شكد ماشية؟")
        if (!hasDeltaFilter)
        {
            var qaAnswer = replyComposer.TryAnswerFollowUpQuestion(transcript, previousOutcome.Cars);
            if (qaAnswer is not null)
            {
                return await BuildDirectFollowUpResponseAsync(
                    sessionId,
                    transcript,
                    previous,
                    previousOutcome,
                    qaAnswer.Value.ReplyAr,
                    qaAnswer.Value.ReplyEn,
                    eventType: "voice_qa",
                    ct);
            }

            // Unrecognized follow-up (e.g. ambient noise) — keep current cars & ask politely instead of repeating initial search!
            return await BuildDirectFollowUpResponseAsync(
                sessionId,
                transcript,
                previous,
                previousOutcome,
                replyAr: "ما فهمت التعديل بالضبط خويه، تكدر تكولّي أرخص شوية، أو لون أبيض، أو تسألني شكد سعرها وبيها صبغ لو لا.",
                replyEn: "Didn't catch that follow-up — try asking for cheaper options, a color, or ask about the car's price, paint, or mileage.",
                eventType: "voice_refine_clarify",
                ct);
        }

        // 2. Stateful filter refinement ("ماكو أرخص شوية؟", "بس أبيض", "أكو بيها مجال؟", or switching car/brand)
        ParsedIraqiQuery merged = parser.MergeFollowUp(previous, transcript);

        // Smart "ماكو أرخص شوية؟" handling when no prior MaxPriceUsd was set (or only 1 car matched like Land Cruiser)
        if (delta.RefineCheaper && merged.MaxPriceUsd is null && previousOutcome.Cars.Count > 0)
        {
            // Never accidentally narrow down onto a flooded/salvage car when buyer asks for cheaper!
            merged.RequireFloodFree ??= true;

            var cleanCurrent = previousOutcome.Cars.Where(c => c.CleanlinessScore >= 60).ToList();
            var pool = cleanCurrent.Count > 0 ? cleanCurrent : previousOutcome.Cars;
            var currentTop = pool[0];
            int cheapestInCurrent = pool.Min(c => c.PriceUsd);

            if (pool.Count == 1 && merged.ModelKeys.Count > 0)
            {
                // E.g. Only 1 clean Land Cruiser ($58,500) -> relax model to same brand (Toyota) strictly cheaper!
                merged.ModelKeys.Clear();
                merged.MaxPriceUsd = Math.Max(5000, currentTop.PriceUsd - 500);
            }
            else if (currentTop.PriceUsd > cheapestInCurrent)
            {
                // Narrow strictly below the current top car so the list visibly gets cheaper!
                merged.MaxPriceUsd = Math.Max(cheapestInCurrent, currentTop.PriceUsd - 500);
            }
            else
            {
                // Already sorted cheapest-first; step below current cheapest to see if any cheaper option exists
                merged.MaxPriceUsd = Math.Max(5000, (int)Math.Round(cheapestInCurrent * 0.90 / 100.0) * 100);
            }
        }

        await sessionStore.SaveAsync(sessionId, merged, ct);
        return await ExecuteRankedSearchAsync(sessionId, transcript, merged, "voice_refine", isFollowUp: true, ct);
    }

    private async Task<VoiceSearchResponse> BuildDirectFollowUpResponseAsync(
        string sessionId,
        string transcript,
        ParsedIraqiQuery activeQuery,
        RankerOutcome keptOutcome,
        string replyAr,
        string replyEn,
        string eventType,
        CancellationToken ct)
    {
        var (chipsAr, chipsEn) = replyComposer.BuildUnderstoodChips(activeQuery);
        SynthesizedAudio? audio = await TrySynthesizeAsync(replyAr, ct);

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: eventType,
            SessionId: sessionId,
            TranscriptAr: transcript,
            ResultCount: keptOutcome.Cars.Count,
            RelaxedApplied: !keptOutcome.ExactMatch,
            ListingId: keptOutcome.Cars.FirstOrDefault()?.Id,
            Notes: $"FollowUp={eventType}; Chips={string.Join(",", chipsEn)}"), ct);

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
            Cars: keptOutcome.Cars);
    }

    private async Task<VoiceSearchResponse> ExecuteRankedSearchAsync(
        string sessionId,
        string transcript,
        ParsedIraqiQuery query,
        string eventType,
        bool isFollowUp,
        CancellationToken ct)
    {
        var catalog = await catalogRepository.GetAllAsync(ct);
        var outcome = ranker.Rank(catalog, query);
        var (chipsAr, chipsEn) = replyComposer.BuildUnderstoodChips(query);
        var (replyAr, replyEn) = replyComposer.ComposeSpokenReply(outcome, query, isFollowUp);

        SynthesizedAudio? audio = await TrySynthesizeAsync(replyAr, ct);

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: eventType,
            SessionId: sessionId,
            TranscriptAr: transcript,
            ResultCount: outcome.Cars.Count,
            RelaxedApplied: !outcome.ExactMatch,
            ListingId: outcome.Cars.FirstOrDefault()?.Id,
            Notes: $"Exact={outcome.ExactMatch}; FollowUp={isFollowUp}; Chips={string.Join(",", chipsEn)}"), ct);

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
            Cars: outcome.Cars);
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
        delta.PreferLoqta ||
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
