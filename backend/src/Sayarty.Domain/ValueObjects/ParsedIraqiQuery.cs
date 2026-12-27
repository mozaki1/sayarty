using Sayarty.Domain.Enums;

namespace Sayarty.Domain.ValueObjects;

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
    public bool PreferPerformance { get; set; }
    public bool PreferLoqta { get; set; }
    public bool ListAllCars { get; set; }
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
        PreferPerformance = PreferPerformance,
        PreferLoqta = PreferLoqta,
        ListAllCars = ListAllCars,
        RefineCheaper = RefineCheaper,
        RefineNewer = RefineNewer,
        MileageKm = MileageKm
    };
}
