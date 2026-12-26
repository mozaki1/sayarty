namespace Sayarty.Core.Models;

public sealed class ParsedIraqiQuery
{
    public string RawTranscript { get; init; } = string.Empty;
    public List<string> MakeKeys { get; init; } = [];
    public List<string> ModelKeys { get; init; } = [];
    public int? MinYear { get; set; }
    public int? MaxYear { get; set; }
    public string? ColorKey { get; set; }
    public BodyType? BodyType { get; set; }
    public int? MinPriceUsd { get; set; }
    public int? MaxPriceUsd { get; set; }
    public int? ExactPriceUsd { get; set; }
    public ImportSpec? ImportSpec { get; set; }
    public string? PlateCityKey { get; set; }
    public bool? RequireZeroPaint { get; set; }
    public bool? RequireCleanChassis { get; set; }
    public bool? RequireIntactAirbags { get; set; }
    public bool? RequireFloodFree { get; set; }
    public bool? IsNegotiable { get; set; }
    public bool? AcceptsTradeIn { get; set; }
    public bool PreferFuelEfficient { get; set; }
    public bool PreferFamilyFriendly { get; set; }
    public bool PreferLoqta { get; set; }
    public bool RefineCheaper { get; set; }
    public bool RefineNewer { get; set; }
    public int? MileageKm { get; set; }

    public ParsedIraqiQuery Clone() => new()
    {
        RawTranscript = RawTranscript,
        MakeKeys = [.. MakeKeys],
        ModelKeys = [.. ModelKeys],
        MinYear = MinYear,
        MaxYear = MaxYear,
        ColorKey = ColorKey,
        BodyType = BodyType,
        MinPriceUsd = MinPriceUsd,
        MaxPriceUsd = MaxPriceUsd,
        ExactPriceUsd = ExactPriceUsd,
        ImportSpec = ImportSpec,
        PlateCityKey = PlateCityKey,
        RequireZeroPaint = RequireZeroPaint,
        RequireCleanChassis = RequireCleanChassis,
        RequireIntactAirbags = RequireIntactAirbags,
        RequireFloodFree = RequireFloodFree,
        IsNegotiable = IsNegotiable,
        AcceptsTradeIn = AcceptsTradeIn,
        PreferFuelEfficient = PreferFuelEfficient,
        PreferFamilyFriendly = PreferFamilyFriendly,
        PreferLoqta = PreferLoqta,
        RefineCheaper = RefineCheaper,
        RefineNewer = RefineNewer,
        MileageKm = MileageKm
    };
}

public sealed record VoiceSearchRequest(
    string? TranscriptText,
    string? AudioBase64,
    string? AudioMimeType,
    string? SessionId,
    string Lang = "ar"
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
    ShowroomInfo Showroom
);

public sealed record VoiceSearchResponse(
    string SessionId,
    string TranscriptAr,
    string SpokenReplyAr,
    string SpokenReplyEn,
    List<string> UnderstoodChipsAr,
    List<string> UnderstoodChipsEn,
    bool ExactMatch,
    string? RelaxedReasonAr,
    string? RelaxedReasonEn,
    List<RankedCarDto> Cars
);

public sealed record VoiceListingDraftRequest(
    string? TranscriptText,
    string? AudioBase64,
    string? AudioMimeType,
    string? ShowroomNameAr,
    string? DealerPhone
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
    string? DealerPhone
);

public sealed record ContactEventRequest(string Channel, string? SessionId);

public sealed record FlywheelLogEntry(
    string Id,
    DateTimeOffset TimestampUtc,
    string EventType,
    string? SessionId,
    string? TranscriptAr,
    int ResultCount,
    bool RelaxedApplied,
    string? ListingId,
    string? Notes
);
