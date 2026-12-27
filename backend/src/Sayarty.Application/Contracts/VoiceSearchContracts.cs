using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;

namespace Sayarty.Application.Contracts;

public sealed record VoiceSearchRequest(
    string? TranscriptText,
    string? AudioBase64,
    string? AudioMimeType,
    string? SessionId,
    string Lang = "ar",
    bool DeferTts = false
);

public sealed record VoiceSpeakRequest(string TextAr);

public sealed record VoiceSpeakResponse(
    string? AudioBase64,
    string? MimeType,
    string? Engine
);

public sealed record RankedCarDto(
    string Id,
    string MakeAr,
    string MakeEn,
    string ModelAr,
    string ModelEn,
    string? Trim,
    int Year,
    string ColorAr,
    string ColorEn,
    int PriceUsd,
    string PriceIraqiAr,
    string PriceIraqiEn,
    bool IsNegotiable,
    bool AcceptsTradeIn,
    string SpecAr,
    string SpecEn,
    string PlateAr,
    string PlateEn,
    int MileageKm,
    string EngineAr,
    string EngineEn,
    string PaintAr,
    string PaintEn,
    string ConditionSummaryAr,
    string ConditionSummaryEn,
    int CleanlinessScore,
    int EstimatedFairPriceUsd,
    string DealBadgeKey,
    string DealBadgeAr,
    string DealBadgeEn,
    double SayartyScore,
    ShowroomInfo Showroom,
    string[]? PhotoUrls = null
);

public sealed record VoiceSearchResponse(
    string SessionId,
    string TranscriptAr,
    string SpokenReplyAr,
    string SpokenReplyEn,
    string? SpokenAudioBase64,
    string? SpokenAudioMimeType,
    string? SpokenAudioEngine,
    List<string> UnderstoodChipsAr,
    List<string> UnderstoodChipsEn,
    bool ExactMatch,
    string? RelaxedReasonAr,
    string? RelaxedReasonEn,
    List<RankedCarDto> Cars,
    bool ShouldAutoListen = true
);

public sealed record VoiceListingDraftRequest(
    string? TranscriptText,
    string? AudioBase64,
    string? AudioMimeType,
    string? ShowroomNameAr,
    string? DealerPhone,
    string[]? PhotoDataUrls = null
);

public sealed record VoiceListingDraftResponse(
    string DraftId,
    string TranscriptAr,
    string MakeKey,
    string MakeAr,
    string MakeEn,
    string ModelKey,
    string ModelAr,
    string ModelEn,
    int Year,
    string ColorKey,
    string ColorAr,
    string ColorEn,
    int PriceUsd,
    string PriceIraqiAr,
    string PriceIraqiEn,
    ImportSpec ImportSpec,
    string PlateCityKey,
    string PlateAr,
    int MileageKm,
    PaintStatus PaintStatus,
    bool IsNegotiable,
    bool AcceptsTradeIn,
    int PreviewCleanlinessScore,
    int EstimatedFairPriceUsd,
    string PreviewDealBadgeAr,
    List<string> MissingFieldsAr
);

public sealed record PublishListingRequest(
    string? DraftId,
    string MakeKey,
    string ModelKey,
    int Year,
    string ColorKey,
    int PriceUsd,
    ImportSpec ImportSpec,
    string PlateCityKey,
    int MileageKm,
    PaintStatus PaintStatus,
    bool IsNegotiable,
    bool AcceptsTradeIn,
    bool ChassisClean,
    bool AirbagsIntact,
    bool FloodFree,
    string? ShowroomNameAr,
    string? DealerPhone,
    string[]? PhotoDataUrls = null
);

public sealed record ContactEventRequest(string Channel, string? SessionId);
