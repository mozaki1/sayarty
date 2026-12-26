namespace Sayarty.Core.Models;

public enum ImportSpec
{
    Unknown = 0,
    Gcc = 1,            // وارد خليجي
    Us = 2,             // وارد أمريكي
    Canada = 3,         // وارد كندي
    Korea = 4,          // وارد كوري
    OfficialDealer = 5  // وكالة / شركة
}

public enum BodyType
{
    Unknown = 0,
    Sedan = 1,          // صالون
    Suv = 2,            // عالية / دفع رباعي
    Pickup = 3,         // بيك أب
    Hatchback = 4
}

public enum PaintStatus
{
    ZeroPaint = 0,      // بدون صبغ / دعامية لدعامية
    ColdDentRepair = 1, // تعديل / صبغ بارد
    MinorCosmetic = 2,  // صبغ قطعة أو قطعتين
    PanelReplaced = 3,  // تبديل قطعة بدون دواخل
    HeavyRepaint = 4    // صبغ عام / ضرر قوي
}

public enum DealBadge
{
    Loqta = 1,          // لقطة · أقل من السوق
    FairPrice = 2,      // سعر عادل
    AboveMarket = 3     // أعلى من السوق
}

public sealed record ShowroomInfo(
    string Id,
    string NameAr,
    string NameEn,
    string GovernorateAr,
    string GovernorateEn,
    string DistrictAr,
    string DistrictEn,
    string PhoneNumber,
    bool IsVerified,
    double TrustScore // 0.0 - 1.0
);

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

    // Computed strictly server-side by closed algorithms
    public int CleanlinessScore { get; set; }
    public int EstimatedFairPriceUsd { get; set; }
    public DealBadge DealBadge { get; set; }
}

public static class IraqiPriceFormatter
{
    public static string ToIraqiArabic(int priceUsd)
    {
        if (priceUsd <= 0) return "غير محدد";
        int shadda = priceUsd / 10000;
        int waraqa = (priceUsd % 10000) / 100;

        if (shadda == 0)
        {
            return waraqa switch
            {
                1 => "ورقة وحدة",
                2 => "ورقتين",
                _ => $"{waraqa} ورقة"
            };
        }

        string shaddaPart = shadda switch
        {
            1 => "شدة",
            2 => "شدتين",
            >= 3 and <= 10 => $"{shadda} شدات",
            _ => $"{shadda} شدة"
        };

        if (waraqa == 0) return shaddaPart;
        if (waraqa == 50) return $"{shaddaPart} ونص";

        return $"{shaddaPart} و {waraqa} ورقة";
    }

    public static string ToIraqiEnglish(int priceUsd)
    {
        if (priceUsd <= 0) return "N/A";
        int shadda = priceUsd / 10000;
        int waraqa = (priceUsd % 10000) / 100;
        if (shadda == 0) return $"{waraqa} Waraqa";
        if (waraqa == 0) return $"{shadda} Shadda";
        return $"{shadda} Shadda + {waraqa} Waraqa";
    }
}
