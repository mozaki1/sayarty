namespace Sayarty.Domain.Enums;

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
