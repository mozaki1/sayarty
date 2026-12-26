using Sayarty.Domain.Enums;

namespace Sayarty.Domain.Entities;

public sealed class CarListing
{
    public required string Id { get; init; }
    public required string MakeKey { get; init; }
    public required string MakeAr { get; init; }
    public required string MakeEn { get; init; }
    public required string ModelKey { get; init; }
    public required string ModelAr { get; init; }
    public required string ModelEn { get; init; }
    public string? Trim { get; init; }
    public int Year { get; init; }
    public required string ColorKey { get; init; }
    public required string ColorAr { get; init; }
    public required string ColorEn { get; init; }
    public BodyType BodyType { get; init; }
    public int PriceUsd { get; set; }
    public bool IsNegotiable { get; init; }
    public bool AcceptsTradeIn { get; init; }
    public ImportSpec ImportSpec { get; init; }
    public required string PlateCityKey { get; init; }
    public required string PlateAr { get; init; }
    public required string PlateEn { get; init; }
    public bool IsManifestOnly { get; init; }
    public int MileageKm { get; init; }
    public required string EngineAr { get; init; }
    public required string EngineEn { get; init; }
    public bool IsHybrid { get; init; }
    public bool IsFuelEfficient { get; init; }
    public bool IsFamilyFriendly { get; init; }
    public PaintStatus PaintStatus { get; init; }
    public int RepaintedPanels { get; init; }
    public bool ChassisClean { get; init; } = true;
    public bool AirbagsIntact { get; init; } = true;
    public bool FloodFree { get; init; } = true;
    public required string ConditionSummaryAr { get; init; }
    public required string ConditionSummaryEn { get; init; }
    public required ShowroomInfo Showroom { get; init; }
    public DateTimeOffset ListedAtUtc { get; init; } = DateTimeOffset.UtcNow;
    public string[] PhotoUrls { get; init; } = [];

    // Computed strictly server-side by closed domain algorithms
    public int CleanlinessScore { get; private set; }
    public int EstimatedFairPriceUsd { get; private set; }
    public DealBadge DealBadge { get; private set; }

    public void ApplyValuation(int cleanlinessScore, int estimatedFairPriceUsd, DealBadge dealBadge)
    {
        CleanlinessScore = cleanlinessScore;
        EstimatedFairPriceUsd = estimatedFairPriceUsd;
        DealBadge = dealBadge;
    }
}
