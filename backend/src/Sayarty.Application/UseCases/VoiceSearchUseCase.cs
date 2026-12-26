using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.UseCases;

/// <summary>
/// Focused Use Case (SRP + ISP + DIP): Handles Iraqi Voice Search and multi-turn refinements only.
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

        return await ExecuteRankedSearchAsync(sessionId, transcript, query, "voice_search", ct);
    }

    public async Task<VoiceSearchResponse> RefineAsync(VoiceSearchRequest request, CancellationToken ct = default)
    {
        string transcript = await ResolveTranscriptAsync(request, ct);
        string sessionId = EnsureSessionId(request.SessionId);

        var previous = await sessionStore.GetAsync(sessionId, ct);
        ParsedIraqiQuery query = previous is not null
            ? parser.MergeFollowUp(previous, transcript)
            : parser.Parse(transcript);

        await sessionStore.SaveAsync(sessionId, query, ct);

        return await ExecuteRankedSearchAsync(sessionId, transcript, query, "voice_refine", ct);
    }

    private async Task<VoiceSearchResponse> ExecuteRankedSearchAsync(
        string sessionId,
        string transcript,
        ParsedIraqiQuery query,
        string eventType,
        CancellationToken ct)
    {
        var catalog = await catalogRepository.GetAllAsync(ct);
        var outcome = ranker.Rank(catalog, query);
        var (chipsAr, chipsEn) = replyComposer.BuildUnderstoodChips(query);
        var (replyAr, replyEn) = replyComposer.ComposeSpokenReply(outcome, query);

        // Server-side Iraqi Dialect TTS (Gemini Baghdadi TTS or Azure fallback)
        SynthesizedAudio? audio = null;
        if (voiceSynthesizer.IsConfigured)
        {
            try { audio = await voiceSynthesizer.SynthesizeIraqiAudioAsync(replyAr, ct); }
            catch { audio = null; }
        }

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: eventType,
            SessionId: sessionId,
            TranscriptAr: transcript,
            ResultCount: outcome.Cars.Count,
            RelaxedApplied: !outcome.ExactMatch,
            ListingId: outcome.Cars.FirstOrDefault()?.Id,
            Notes: $"Exact={outcome.ExactMatch}; Chips={string.Join(",", chipsEn)}"), ct);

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
