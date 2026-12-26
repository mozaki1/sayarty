using System.Collections.Concurrent;
using Sayarty.Core.Algorithms;
using Sayarty.Core.Models;
using Sayarty.Core.Ontology;

namespace Sayarty.Core.Services;

/// <summary>
/// Central closed-server orchestrator for Sayarty (سيارتي).
/// Handles Iraqi Voice Search, multi-turn refinement memory, 15-sec Voice-to-List,
/// listing publication, and Private Iraqi Data Flywheel logging.
/// </summary>
public sealed class SayartyEngineService
{
    private readonly IraqiDialectParser _parser;
    private readonly CleanlinessScorer _cleanlinessScorer;
    private readonly FairPriceEngine _fairPriceEngine;
    private readonly SayartyRanker _ranker;
    private readonly VoiceListingExtractor _listingExtractor;
    private readonly IMultimodalVoiceProvider? _voiceProvider;

    private readonly object _catalogLock = new();
    private readonly List<CarListing> _catalog;
    private readonly ConcurrentDictionary<string, ParsedIraqiQuery> _sessions = new();
    private readonly ConcurrentQueue<FlywheelLogEntry> _flywheelLog = new();

    public SayartyEngineService(
        IraqiDialectParser parser,
        CleanlinessScorer cleanlinessScorer,
        FairPriceEngine fairPriceEngine,
        SayartyRanker ranker,
        VoiceListingExtractor listingExtractor,
        IMultimodalVoiceProvider? voiceProvider = null)
    {
        _parser = parser;
        _cleanlinessScorer = cleanlinessScorer;
        _fairPriceEngine = fairPriceEngine;
        _ranker = ranker;
        _listingExtractor = listingExtractor;
        _voiceProvider = voiceProvider;
        _catalog = IraqiSeedCatalog.CreateScoredSeed(_cleanlinessScorer, _fairPriceEngine);
    }

    public async Task<VoiceSearchResponse> SearchAsync(VoiceSearchRequest request, CancellationToken ct = default)
    {
        string transcript = await ResolveTranscriptAsync(request.TranscriptText, request.AudioBase64, request.AudioMimeType, ct);
        string sessionId = string.IsNullOrWhiteSpace(request.SessionId)
            ? $"SES-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
            : request.SessionId;

        ParsedIraqiQuery query = _parser.Parse(transcript);
        _sessions[sessionId] = query;

        return ExecuteRankedSearch(sessionId, transcript, query, eventType: "voice_search");
    }

    public async Task<VoiceSearchResponse> RefineAsync(VoiceSearchRequest request, CancellationToken ct = default)
    {
        string transcript = await ResolveTranscriptAsync(request.TranscriptText, request.AudioBase64, request.AudioMimeType, ct);
        string sessionId = string.IsNullOrWhiteSpace(request.SessionId)
            ? $"SES-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
            : request.SessionId;

        ParsedIraqiQuery query = _sessions.TryGetValue(sessionId, out var prev)
            ? _parser.MergeFollowUp(prev, transcript)
            : _parser.Parse(transcript);

        _sessions[sessionId] = query;

        return ExecuteRankedSearch(sessionId, transcript, query, eventType: "voice_refine");
    }

    public async Task<VoiceListingDraftResponse> CreateListingDraftAsync(VoiceListingDraftRequest request, CancellationToken ct = default)
    {
        string transcript = await ResolveTranscriptAsync(request.TranscriptText, request.AudioBase64, request.AudioMimeType, ct);
        var draft = _listingExtractor.ExtractDraft(transcript, request.ShowroomNameAr, request.DealerPhone);

        LogFlywheel("voice_listing_draft", null, transcript, 1, false, draft.DraftId,
            $"Extracted {draft.MakeEn} {draft.ModelEn} {draft.Year} (${draft.PriceUsd})");

        return draft;
    }

    public RankedCarDto PublishListing(PublishListingRequest req)
    {
        var modelDef = IraqiAutomotiveOntology.FindModel(req.ModelKey) ?? IraqiAutomotiveOntology.ModelsCatalog[0];
        var colorDef = IraqiAutomotiveOntology.FindColor(req.ColorKey) ?? IraqiAutomotiveOntology.Colors[0];
        var plateDef = IraqiAutomotiveOntology.FindPlate(req.PlateCityKey) ?? IraqiAutomotiveOntology.Plates[0];

        var car = new CarListing
        {
            Id = $"IQ-CAR-{Random.Shared.Next(100, 999)}",
            MakeKey = modelDef.MakeKey,
            MakeAr = modelDef.MakeAr,
            MakeEn = modelDef.MakeEn,
            ModelKey = modelDef.ModelKey,
            ModelAr = modelDef.ModelAr,
            ModelEn = modelDef.ModelEn,
            Year = req.Year,
            ColorKey = colorDef.Key,
            ColorAr = colorDef.Ar,
            ColorEn = colorDef.En,
            BodyType = modelDef.DefaultBodyType,
            PriceUsd = req.PriceUsd,
            IsNegotiable = req.IsNegotiable,
            AcceptsTradeIn = req.AcceptsTradeIn,
            ImportSpec = req.ImportSpec,
            PlateCityKey = plateDef.Key,
            PlateAr = plateDef.Ar,
            PlateEn = plateDef.En,
            MileageKm = req.MileageKm,
            EngineAr = "4 سلندر",
            EngineEn = "4-Cyl",
            IsFuelEfficient = modelDef.DefaultBodyType == BodyType.Sedan || modelDef.ModelKey is "tucson" or "sportage" or "rav4" or "santafe",
            IsFamilyFriendly = true,
            PaintStatus = req.PaintStatus,
            RepaintedPanels = req.PaintStatus == PaintStatus.ZeroPaint ? 0 : 1,
            ChassisClean = req.ChassisClean,
            AirbagsIntact = req.AirbagsIntact,
            FloodFree = req.FloodFree,
            ConditionSummaryAr = req.PaintStatus == PaintStatus.ZeroPaint ? "بدون صبغ · مضافة بالصوت" : "مُضافة بالصوت · مفحوصة",
            ConditionSummaryEn = req.PaintStatus == PaintStatus.ZeroPaint ? "Zero Paint · Listed by Voice" : "Listed by Voice",
            Showroom = new ShowroomInfo(
                "sh-dealer",
                string.IsNullOrWhiteSpace(req.ShowroomNameAr) ? "معرضك الموثّق — بغداد" : req.ShowroomNameAr,
                "Verified Showroom — Baghdad",
                "بغداد", "Baghdad", "بغداد", "Baghdad",
                string.IsNullOrWhiteSpace(req.DealerPhone) ? "+9647700000000" : req.DealerPhone,
                IsVerified: true,
                TrustScore: 0.90),
            ListedAtUtc = DateTimeOffset.UtcNow
        };

        car.CleanlinessScore = _cleanlinessScorer.CalculateScore(car);
        var (fairPrice, badge) = _fairPriceEngine.Evaluate(car);
        car.EstimatedFairPriceUsd = fairPrice;
        car.DealBadge = badge;

        lock (_catalogLock)
        {
            _catalog.Insert(0, car);
        }

        LogFlywheel("listing_published", null, null, 1, false, car.Id,
            $"Draft={req.DraftId}; Price=${car.PriceUsd}; Clean={car.CleanlinessScore}; Badge={car.DealBadge}");

        return SayartyRanker.ToDto(car, SayartyRanker.ComputeSayartyScore(car, new ParsedIraqiQuery(), DateTimeOffset.UtcNow));
    }

    public List<RankedCarDto> GetAllListings()
    {
        List<CarListing> snapshot;
        lock (_catalogLock) { snapshot = [.. _catalog]; }

        var now = DateTimeOffset.UtcNow;
        var emptyQuery = new ParsedIraqiQuery();
        return snapshot
            .Select(c => SayartyRanker.ToDto(c, SayartyRanker.ComputeSayartyScore(c, emptyQuery, now)))
            .OrderByDescending(c => c.SayartyScore)
            .ToList();
    }

    public RankedCarDto? GetListingById(string id)
    {
        CarListing? found;
        lock (_catalogLock) { found = _catalog.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase)); }
        if (found is null) return null;
        return SayartyRanker.ToDto(found, SayartyRanker.ComputeSayartyScore(found, new ParsedIraqiQuery(), DateTimeOffset.UtcNow));
    }

    public void RecordContactEvent(string listingId, ContactEventRequest req)
    {
        LogFlywheel("contact_" + req.Channel.ToLowerInvariant(), req.SessionId, null, 1, false, listingId,
            $"Buyer engaged via {req.Channel}");
    }

    public List<FlywheelLogEntry> GetFlywheelLogs(int take = 50) =>
        _flywheelLog.Reverse().Take(take).ToList();

    private async Task<string> ResolveTranscriptAsync(string? transcriptText, string? audioBase64, string? audioMimeType, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(audioBase64))
        {
            if (_voiceProvider is null)
                throw new InvalidOperationException("Audio provider not configured.");
            return await _voiceProvider.TranscribeIraqiAudioAsync(audioBase64, audioMimeType ?? "audio/mp4", ct);
        }

        return (transcriptText ?? string.Empty).Trim();
    }

    private VoiceSearchResponse ExecuteRankedSearch(string sessionId, string transcript, ParsedIraqiQuery query, string eventType)
    {
        List<CarListing> snapshot;
        lock (_catalogLock) { snapshot = [.. _catalog]; }

        var outcome = _ranker.Rank(snapshot, query);
        var (chipsAr, chipsEn) = BuildUnderstoodChips(query);
        var (replyAr, replyEn) = BuildIraqiSpokenReply(outcome, query);

        LogFlywheel(eventType, sessionId, transcript, outcome.Cars.Count, !outcome.ExactMatch,
            outcome.Cars.FirstOrDefault()?.Id,
            $"Exact={outcome.ExactMatch}; Chips={string.Join(",", chipsEn)}");

        return new VoiceSearchResponse(
            SessionId: sessionId,
            TranscriptAr: transcript,
            SpokenReplyAr: replyAr,
            SpokenReplyEn: replyEn,
            UnderstoodChipsAr: chipsAr,
            UnderstoodChipsEn: chipsEn,
            ExactMatch: outcome.ExactMatch,
            RelaxedReasonAr: outcome.RelaxedReasonAr,
            RelaxedReasonEn: outcome.RelaxedReasonEn,
            Cars: outcome.Cars
        );
    }

    private static (List<string> Ar, List<string> En) BuildUnderstoodChips(ParsedIraqiQuery q)
    {
        var ar = new List<string>();
        var en = new List<string>();

        foreach (var mk in q.ModelKeys)
        {
            var def = IraqiAutomotiveOntology.FindModel(mk);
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
            var c = IraqiAutomotiveOntology.FindColor(q.ColorKey);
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
            var p = IraqiAutomotiveOntology.FindPlate(q.PlateCityKey);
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

    private static (string Ar, string En) BuildIraqiSpokenReply(RankerOutcome outcome, ParsedIraqiQuery q)
    {
        int count = outcome.Cars.Count;
        var top = outcome.Cars.FirstOrDefault();

        if (!outcome.ExactMatch)
        {
            return (
                outcome.RelaxedReasonAr ?? "بهالشروط بالضبط ماكو هسه، بس أكو بدائل قريبة ونظيفة.",
                outcome.RelaxedReasonEn ?? "No exact match right now, but here are close clean options."
            );
        }

        if (top is null)
            return ("ماكو سيارات مطابقة حالياً، جرّب تغيّر السعر أو الموديل.", "No matching cars found right now.");

        string countWordAr = count switch
        {
            1 => "سيارة وحدة نظيفة",
            2 => "سيارتين نظيفة",
            <= 10 => $"{count} سيارات نظيفة",
            _ => $"{count} سيارة نظيفة"
        };

        string replyAr = $"أي أكو! لكيتلك {countWordAr}، أولها {top.MakeAr} {top.ModelAr} {top.Year} بسعر {top.PriceIraqiAr} ({top.DealBadgeAr}).";
        string replyEn = $"Yes, Akow! Found {count} clean match{(count == 1 ? "" : "es")}, led by a {top.Year} {top.MakeEn} {top.ModelEn} at ${top.PriceUsd:N0} ({top.DealBadgeEn}).";
        return (replyAr, replyEn);
    }

    private void LogFlywheel(string eventType, string? sessionId, string? transcriptAr, int resultCount, bool relaxed, string? listingId, string? notes)
    {
        _flywheelLog.Enqueue(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: eventType,
            SessionId: sessionId,
            TranscriptAr: transcriptAr,
            ResultCount: resultCount,
            RelaxedApplied: relaxed,
            ListingId: listingId,
            Notes: notes
        ));
    }
}
