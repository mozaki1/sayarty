using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;
using Sayarty.Domain.Services;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.UseCases;

/// <summary>
/// Focused Use Case (SRP + ISP + DIP): Handles 15-Second Voice-to-List drafts & publishing only.
/// </summary>
public sealed class VoiceListingUseCase(
    IMultimodalVoiceProvider voiceProvider,
    IVoiceListingExtractor extractor,
    IIraqiOntologyProvider ontology,
    ICleanlinessScorer cleanlinessScorer,
    IFairPriceEngine fairPriceEngine,
    ISayartyRanker ranker,
    ICarCatalogRepository catalogRepository,
    IFlywheelLogger flywheelLogger) : IVoiceListingUseCase
{
    public async Task<VoiceListingDraftResponse> CreateDraftAsync(VoiceListingDraftRequest request, CancellationToken ct = default)
    {
        string transcript = !string.IsNullOrWhiteSpace(request.AudioBase64)
            ? await voiceProvider.TranscribeIraqiAudioAsync(request.AudioBase64, request.AudioMimeType ?? "audio/mp4", ct)
            : (request.TranscriptText ?? string.Empty).Trim();

        var draft = extractor.ExtractDraft(transcript, request.ShowroomNameAr, request.DealerPhone);

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: "voice_listing_draft",
            SessionId: null,
            TranscriptAr: transcript,
            ResultCount: 1,
            RelaxedApplied: false,
            ListingId: draft.DraftId,
            Notes: $"Extracted {draft.MakeEn} {draft.ModelEn} {draft.Year} (${draft.PriceUsd})"), ct);

        return draft;
    }

    public async Task<RankedCarDto> PublishAsync(PublishListingRequest req, CancellationToken ct = default)
    {
        var modelDef = ontology.FindModel(req.ModelKey) ?? ontology.Models[0];
        var colorDef = ontology.FindColor(req.ColorKey) ?? ontology.Colors[0];
        var plateDef = ontology.FindPlate(req.PlateCityKey) ?? ontology.Plates[0];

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

        int cleanScore = cleanlinessScorer.CalculateScore(car);
        var valuation = fairPriceEngine.Evaluate(car, cleanScore);
        car.ApplyValuation(cleanScore, valuation.EstimatedFairPriceUsd, valuation.Badge);

        await catalogRepository.AddAsync(car, ct);

        await flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: "listing_published",
            SessionId: null,
            TranscriptAr: null,
            ResultCount: 1,
            RelaxedApplied: false,
            ListingId: car.Id,
            Notes: $"Draft={req.DraftId}; Price=${car.PriceUsd}; Clean={car.CleanlinessScore}; Badge={car.DealBadge}"), ct);

        return ranker.MapToDto(car, ranker.ComputeScore(car, new ParsedIraqiQuery(), DateTimeOffset.UtcNow));
    }
}
