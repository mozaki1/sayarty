using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;
using Sayarty.Domain.Services;

namespace Sayarty.Infrastructure.Persistence;

public static class IraqiSeedCatalog
{
    public static List<CarListing> CreateScoredSeed(ICleanlinessScorer cleanlinessScorer, IFairPriceEngine fairPriceEngine)
    {
        var shBayaa = new ShowroomInfo("sh-01", "معرض النخيل — بغداد، البياع", "Al-Nakheel Showroom — Baghdad, Al-Bayaa", "بغداد", "Baghdad", "البياع", "Al-Bayaa", "+9647701110001", true, 0.94);
        var shNahda = new ShowroomInfo("sh-02", "معرض السلام — بغداد، النهضة", "Al-Salam Showroom — Baghdad, Al-Nahda", "بغداد", "Baghdad", "النهضة", "Al-Nahda", "+9647701110002", true, 0.91);
        var shMansour = new ShowroomInfo("sh-03", "معرض المنصور للسيارات — بغداد", "Al-Mansour Motors — Baghdad", "بغداد", "Baghdad", "المنصور", "Al-Mansour", "+9647701110003", true, 0.96);
        var shErbil = new ShowroomInfo("sh-04", "معرض أربيل الدولي", "Erbil International Motors", "أربيل", "Erbil", "شارع 100", "100m Road", "+9647501110004", true, 0.93);
        var shBasra = new ShowroomInfo("sh-05", "معرض شط العرب — البصرة", "Shatt Al-Arab Motors — Basra", "البصرة", "Basra", "العشار", "Al-Ashar", "+9647801110005", true, 0.90);
        var shMosul = new ShowroomInfo("sh-06", "معرض الحدباء — الموصل", "Al-Hadbaa Motors — Mosul", "نينوى", "Nineveh", "الأيسر", "Left Bank", "+9647701110006", true, 0.88);
        var shNajaf = new ShowroomInfo("sh-07", "معرض الغري — النجف", "Al-Ghari Motors — Najaf", "النجف", "Najaf", "الكوفة", "Kufa Road", "+9647801110007", false, 0.76);

        var now = DateTimeOffset.UtcNow;

        var cars = new List<CarListing>
        {
            new()
            {
                Id = "IQ-CAR-001", MakeKey = "hyundai", MakeAr = "هيونداي", MakeEn = "Hyundai",
                ModelKey = "tucson", ModelAr = "توسان", ModelEn = "Tucson", Trim = "GLS بانوراما",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض لؤلؤي", ColorEn = "Pearl White",
                BodyType = BodyType.Suv, PriceUsd = 23500, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 42000, EngineAr = "4 سلندر · 2.0 لتر · اقتصادي", EngineEn = "4-Cyl · 2.0L · Economical",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · دعامية لدعامية · شاصي وإيرباك سليم",
                ConditionSummaryEn = "Zero paint · Bumper-to-bumper clean", Showroom = shBayaa, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-002", MakeKey = "kia", MakeAr = "كيا", MakeEn = "Kia",
                ModelKey = "sportage", ModelAr = "سبورتج", ModelEn = "Sportage", Trim = "EX",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض", ColorEn = "White",
                BodyType = BodyType.Suv, PriceUsd = 22000, IsNegotiable = false, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 51000, EngineAr = "4 سلندر · 2.0 لتر", EngineEn = "4-Cyl · 2.0L",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · دعامية لدعامية · مكفولة",
                ConditionSummaryEn = "Zero paint · Clean verified", Showroom = shNahda, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-003", MakeKey = "toyota", MakeAr = "تويوتا", MakeEn = "Toyota",
                ModelKey = "land_cruiser", ModelAr = "لاندكروزر (مونيكا)", ModelEn = "Land Cruiser", Trim = "GXR V6",
                Year = 2020, ColorKey = "white", ColorAr = "أبيض لؤلؤي", ColorEn = "Pearl White",
                BodyType = BodyType.Suv, PriceUsd = 58500, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 68000, EngineAr = "V6 · 4.0 لتر · دفع رباعي", EngineEn = "V6 · 4.0L · 4WD",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · فول مواصفات · فتحة سقف وبصمة",
                ConditionSummaryEn = "Zero paint · Full option GXR", Showroom = shMansour, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-004", MakeKey = "toyota", MakeAr = "تويوتا", MakeEn = "Toyota",
                ModelKey = "rav4", ModelAr = "راف فور هايبرد", ModelEn = "RAV4 Hybrid", Trim = "XLE Hybrid",
                Year = 2021, ColorKey = "silver", ColorAr = "سلفر", ColorEn = "Silver",
                BodyType = BodyType.Suv, PriceUsd = 25000, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Us, PlateCityKey = "erbil", PlateAr = "رقم أربيل", PlateEn = "Erbil Plate",
                MileageKm = 48000, EngineAr = "هايبرد · 4 سلندر · اقتصادي جداً", EngineEn = "Hybrid · 4-Cyl · Ultra Economy",
                IsHybrid = true, IsFuelEfficient = true, IsFamilyFriendly = true,
                PaintStatus = PaintStatus.MinorCosmetic, RepaintedPanels = 1,
                ConditionSummaryAr = "صبغ جاملغ خلفي فقط · شاصي وإيرباك سليم 100%",
                ConditionSummaryEn = "1 rear fender paint · Clean chassis & airbags", Showroom = shErbil, ListedAtUtc = now.AddDays(-3)
            },
            new()
            {
                Id = "IQ-CAR-005", MakeKey = "hyundai", MakeAr = "هيونداي", MakeEn = "Hyundai",
                ModelKey = "elantra", ModelAr = "إلنترا", ModelEn = "Elantra", Trim = "SEL",
                Year = 2020, ColorKey = "black", ColorAr = "أسود", ColorEn = "Black",
                BodyType = BodyType.Sedan, PriceUsd = 14200, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Us, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 61000, EngineAr = "4 سلندر · 2.0 لتر · اقتصادي جداً", EngineEn = "4-Cyl · 2.0L · Very Economical",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.MinorCosmetic, RepaintedPanels = 1,
                ConditionSummaryAr = "ضرر جاملغ بسيط · شاصي سليم · مو غركانة",
                ConditionSummaryEn = "Minor fender repair · Clean chassis · No flood", Showroom = shBayaa, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-006", MakeKey = "toyota", MakeAr = "تويوتا", MakeEn = "Toyota",
                ModelKey = "corolla", ModelAr = "كورولا هايبرد", ModelEn = "Corolla Hybrid", Trim = "LE Hybrid",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض", ColorEn = "White",
                BodyType = BodyType.Sedan, PriceUsd = 15800, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "basra", PlateAr = "رقم البصرة", PlateEn = "Basra Plate",
                MileageKm = 46000, EngineAr = "هايبرد · 1.8 لتر · أقل صرف بنزين", EngineEn = "Hybrid · 1.8L · Best Fuel Economy",
                IsHybrid = true, IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · دعامية لدعامية · اقتصادية ممتازة",
                ConditionSummaryEn = "Zero paint · Ultra fuel economy", Showroom = shBasra, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-007", MakeKey = "hyundai", MakeAr = "هيونداي", MakeEn = "Hyundai",
                ModelKey = "santafe", ModelAr = "سانتافي", ModelEn = "Santa Fe", Trim = "7 راكب بانوراما",
                Year = 2022, ColorKey = "grey", ColorAr = "رمادي", ColorEn = "Grey",
                BodyType = BodyType.Suv, PriceUsd = 31500, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 35000, EngineAr = "4 سلندر · 2.5 لتر · عائلية 7 راكب", EngineEn = "4-Cyl · 2.5L · 7-Seater Family",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · 3 مقاعد عائلية · مكفولة من كل شي",
                ConditionSummaryEn = "Zero paint · 7-seater GCC", Showroom = shMansour, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-008", MakeKey = "kia", MakeAr = "كيا", MakeEn = "Kia",
                ModelKey = "sorento", ModelAr = "سورينتو", ModelEn = "Sorento", Trim = "EX 7 راكب",
                Year = 2021, ColorKey = "black", ColorAr = "أسود", ColorEn = "Black",
                BodyType = BodyType.Suv, PriceUsd = 29500, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "erbil", PlateAr = "رقم أربيل", PlateEn = "Erbil Plate",
                MileageKm = 44000, EngineAr = "V6 · 3.5 لتر · عائلية", EngineEn = "V6 · 3.5L · Family SUV",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · وارد خليجي · شاشة وكاميرا 360",
                ConditionSummaryEn = "Zero paint · GCC 360 camera", Showroom = shErbil, ListedAtUtc = now.AddDays(-4)
            },
            new()
            {
                Id = "IQ-CAR-009", MakeKey = "toyota", MakeAr = "تويوتا", MakeEn = "Toyota",
                ModelKey = "camry", ModelAr = "كامري هايبرد", ModelEn = "Camry Hybrid", Trim = "GLE Hybrid",
                Year = 2022, ColorKey = "white", ColorAr = "أبيض لؤلؤي", ColorEn = "Pearl White",
                BodyType = BodyType.Sedan, PriceUsd = 27800, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 38000, EngineAr = "هايبرد · 2.5 لتر · اقتصادي جداً", EngineEn = "Hybrid · 2.5L · Economical",
                IsHybrid = true, IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · وارد خليجي · فتحة وبصمة",
                ConditionSummaryEn = "Zero paint · GCC Hybrid", Showroom = shMansour, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-010", MakeKey = "kia", MakeAr = "كيا", MakeEn = "Kia",
                ModelKey = "cerato", ModelAr = "سيراتو (فورتي)", ModelEn = "Cerato", Trim = "GT-Line",
                Year = 2020, ColorKey = "blue", ColorAr = "أزرق", ColorEn = "Blue",
                BodyType = BodyType.Sedan, PriceUsd = 14500, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Us, PlateCityKey = "basra", PlateAr = "رقم البصرة", PlateEn = "Basra Plate",
                MileageKm = 58000, EngineAr = "4 سلندر · 2.0 لتر · اقتصادي", EngineEn = "4-Cyl · 2.0L · Economical",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ColdDentRepair, RepaintedPanels = 1,
                ConditionSummaryAr = "تعديل بارد بسيط بباب السائق · إيرباك وشاصي سليم",
                ConditionSummaryEn = "Cold dent repair · Clean airbags & chassis", Showroom = shBasra, ListedAtUtc = now.AddDays(-3)
            },
            new()
            {
                Id = "IQ-CAR-011", MakeKey = "dodge", MakeAr = "دودج", MakeEn = "Dodge",
                ModelKey = "charger", ModelAr = "تشارجر", ModelEn = "Charger", Trim = "SXT V6",
                Year = 2021, ColorKey = "black", ColorAr = "أسود", ColorEn = "Black",
                BodyType = BodyType.Sedan, PriceUsd = 21500, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Us, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 49000, EngineAr = "V6 · 3.6 لتر", EngineEn = "V6 · 3.6L",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.MinorCosmetic, RepaintedPanels = 1,
                ConditionSummaryAr = "صبغ دعامية وجاملغ · إيرباك سليم · شاصي سليم",
                ConditionSummaryEn = "Bumper & fender paint · Clean airbags", Showroom = shNahda, ListedAtUtc = now.AddDays(-5)
            },
            new()
            {
                Id = "IQ-CAR-012", MakeKey = "chrysler", MakeAr = "كرايسلر", MakeEn = "Chrysler",
                ModelKey = "300", ModelAr = "300 (أوباما)", ModelEn = "300", Trim = "300S",
                Year = 2020, ColorKey = "black", ColorAr = "أسود", ColorEn = "Black",
                BodyType = BodyType.Sedan, PriceUsd = 18500, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Us, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 62000, EngineAr = "V6 · 3.6 لتر · بانوراما", EngineEn = "V6 · 3.6L · Panorama",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.MinorCosmetic, RepaintedPanels = 1,
                ConditionSummaryAr = "أوباما نظيفة · صبغ قطعة واحدة · شاصي سليم",
                ConditionSummaryEn = "Clean 300S · 1 panel paint · Clean chassis", Showroom = shBayaa, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-013", MakeKey = "toyota", MakeAr = "تويوتا", MakeEn = "Toyota",
                ModelKey = "prado", ModelAr = "برادو", ModelEn = "Prado", Trim = "TXL V6",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض لؤلؤي", ColorEn = "Pearl White",
                BodyType = BodyType.Suv, PriceUsd = 44000, IsNegotiable = false, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 41000, EngineAr = "V6 · 4.0 لتر · دفع رباعي", EngineEn = "V6 · 4.0L · 4WD",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · وارد خليجي · 7 راكب · سعر قفل",
                ConditionSummaryEn = "Zero paint · GCC 7-seater · Fixed price", Showroom = shMansour, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-014", MakeKey = "chevrolet", MakeAr = "شيفروليه", MakeEn = "Chevrolet",
                ModelKey = "tahoe", ModelAr = "تاهو", ModelEn = "Tahoe", Trim = "LT 4x4",
                Year = 2021, ColorKey = "black", ColorAr = "أسود", ColorEn = "Black",
                BodyType = BodyType.Suv, PriceUsd = 49500, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "erbil", PlateAr = "رقم أربيل", PlateEn = "Erbil Plate",
                MileageKm = 52000, EngineAr = "V8 · 5.3 لتر · عائلي كبير", EngineEn = "V8 · 5.3L · Full-size Family",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · وارد خليجي · ملكي عائلي",
                ConditionSummaryEn = "Zero paint · GCC Full-size SUV", Showroom = shErbil, ListedAtUtc = now.AddDays(-3)
            },
            new()
            {
                Id = "IQ-CAR-015", MakeKey = "nissan", MakeAr = "نيسان", MakeEn = "Nissan",
                ModelKey = "patrol", ModelAr = "باترول", ModelEn = "Patrol", Trim = "SE Platinum",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض", ColorEn = "White",
                BodyType = BodyType.Suv, PriceUsd = 54000, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "basra", PlateAr = "رقم البصرة", PlateEn = "Basra Plate",
                MileageKm = 47000, EngineAr = "V6 · 4.0 لتر · دفع رباعي", EngineEn = "V6 · 4.0L · 4WD",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · بلاتينيوم فول · شاشات خلفية",
                ConditionSummaryEn = "Zero paint · Platinum full option", Showroom = shBasra, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-016", MakeKey = "nissan", MakeAr = "نيسان", MakeEn = "Nissan",
                ModelKey = "sentra", ModelAr = "سنترا", ModelEn = "Sentra", Trim = "SV",
                Year = 2021, ColorKey = "silver", ColorAr = "سلفر", ColorEn = "Silver",
                BodyType = BodyType.Sedan, PriceUsd = 13200, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Us, PlateCityKey = "mosul", PlateAr = "رقم نينوى (الموصل)", PlateEn = "Nineveh / Mosul Plate",
                MileageKm = 45000, EngineAr = "4 سلندر · 2.0 لتر · اقتصادية جداً", EngineEn = "4-Cyl · 2.0L · Super Economical",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.MinorCosmetic, RepaintedPanels = 1,
                ConditionSummaryAr = "صبغ جاملغ أمامي فقط · إيرباك وشاصي سليم",
                ConditionSummaryEn = "1 front fender paint · Clean airbags", Showroom = shMosul, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-017", MakeKey = "hyundai", MakeAr = "هيونداي", MakeEn = "Hyundai",
                ModelKey = "sonata", ModelAr = "سوناتا", ModelEn = "Sonata", Trim = "SEL Plus",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض", ColorEn = "White",
                BodyType = BodyType.Sedan, PriceUsd = 19200, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Us, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 43000, EngineAr = "4 سلندر · 2.5 لتر · بانوراما", EngineEn = "4-Cyl · 2.5L · Panorama",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ColdDentRepair, RepaintedPanels = 1,
                ConditionSummaryAr = "تعديل بارد بسيط · بدون صبغ · شاصي سليم",
                ConditionSummaryEn = "Cold dent repair · Clean chassis", Showroom = shNahda, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-018", MakeKey = "jeep", MakeAr = "جيب", MakeEn = "Jeep",
                ModelKey = "grand_cherokee", ModelAr = "لاريدو / شيروكي", ModelEn = "Grand Cherokee", Trim = "Laredo 4x4",
                Year = 2021, ColorKey = "grey", ColorAr = "رمادي", ColorEn = "Grey",
                BodyType = BodyType.Suv, PriceUsd = 26800, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Us, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 52000, EngineAr = "V6 · 3.6 لتر · دفع رباعي", EngineEn = "V6 · 3.6L · 4WD",
                IsFamilyFriendly = true, PaintStatus = PaintStatus.MinorCosmetic, RepaintedPanels = 1,
                ConditionSummaryAr = "لاريدو نظيفة · صبغ قطعة · شاصي وإيرباك سليم",
                ConditionSummaryEn = "Clean Laredo · 1 panel · Clean chassis", Showroom = shBayaa, ListedAtUtc = now.AddDays(-4)
            },
            new()
            {
                Id = "IQ-CAR-019", MakeKey = "toyota", MakeAr = "تويوتا", MakeEn = "Toyota",
                ModelKey = "hilux", ModelAr = "هايلوكس", ModelEn = "Hilux", Trim = "دبل قمارة 4x4",
                Year = 2022, ColorKey = "white", ColorAr = "أبيض", ColorEn = "White",
                BodyType = BodyType.Pickup, PriceUsd = 35500, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "basra", PlateAr = "رقم البصرة", PlateEn = "Basra Plate",
                MileageKm = 39000, EngineAr = "4 سلندر · 2.7 لتر · دبل قير", EngineEn = "4-Cyl · 2.7L · 4x4",
                IsFamilyFriendly = false, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ · خليجي · جاهزة للعمل والطرق",
                ConditionSummaryEn = "Zero paint · GCC 4x4", Showroom = shBasra, ListedAtUtc = now.AddDays(-2)
            },
            new()
            {
                Id = "IQ-CAR-020", MakeKey = "kia", MakeAr = "كيا", MakeEn = "Kia",
                ModelKey = "k5", ModelAr = "أوبتيما K5", ModelEn = "K5 / Optima", Trim = "GT-Line",
                Year = 2022, ColorKey = "grey", ColorAr = "رمادي", ColorEn = "Grey",
                BodyType = BodyType.Sedan, PriceUsd = 22800, IsNegotiable = true, AcceptsTradeIn = true,
                ImportSpec = ImportSpec.Korea, PlateCityKey = "erbil", PlateAr = "رقم أربيل", PlateEn = "Erbil Plate",
                MileageKm = 34000, EngineAr = "4 سلندر · 2.0 لتر · اقتصادي", EngineEn = "4-Cyl · 2.0L · Economical",
                IsFuelEfficient = true, IsFamilyFriendly = true, PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "وارد كوري بدون صبغ · فول بانوراما · شاصي سليم",
                ConditionSummaryEn = "Korean spec zero paint · Panorama", Showroom = shErbil, ListedAtUtc = now.AddDays(-1)
            },
            new()
            {
                Id = "IQ-CAR-021", MakeKey = "hyundai", MakeAr = "هيونداي", MakeEn = "Hyundai",
                ModelKey = "tucson", ModelAr = "توسان", ModelEn = "Tucson", Trim = "SE",
                Year = 2021, ColorKey = "white", ColorAr = "أبيض", ColorEn = "White",
                BodyType = BodyType.Suv, PriceUsd = 15900, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Us, PlateCityKey = "najaf", PlateAr = "رقم النجف", PlateEn = "Najaf Plate",
                MileageKm = 95000, EngineAr = "4 سلندر · 2.0 لتر", EngineEn = "4-Cyl · 2.0L",
                IsFuelEfficient = true, IsFamilyFriendly = true,
                PaintStatus = PaintStatus.HeavyRepaint, RepaintedPanels = 4,
                ChassisClean = false, AirbagsIntact = false, FloodFree = false,
                ConditionSummaryAr = "وارد أمريكي · ضرر أمامي قوي وغرك سابق (مُصلّحة)",
                ConditionSummaryEn = "US salvage · Heavy front + prior flood damage", Showroom = shNajaf, ListedAtUtc = now.AddDays(-12)
            }
        };

        foreach (var car in cars)
        {
            int clean = cleanlinessScorer.CalculateScore(car);
            var valuation = fairPriceEngine.Evaluate(car, clean);
            car.ApplyValuation(clean, valuation.EstimatedFairPriceUsd, valuation.Badge);
        }

        // Attach full 4-photo showroom gallery served directly from Sayarty.Api (/cars/*.jpg)
        return cars.Select(c =>
        {
            var gallery = ResolveShowroomGallery(c.ModelKey, c.ColorKey, c.BodyType);
            var copy = new CarListing
            {
                Id = c.Id, MakeKey = c.MakeKey, MakeAr = c.MakeAr, MakeEn = c.MakeEn,
                ModelKey = c.ModelKey, ModelAr = c.ModelAr, ModelEn = c.ModelEn, Trim = c.Trim,
                Year = c.Year, ColorKey = c.ColorKey, ColorAr = c.ColorAr, ColorEn = c.ColorEn,
                BodyType = c.BodyType, PriceUsd = c.PriceUsd, IsNegotiable = c.IsNegotiable,
                AcceptsTradeIn = c.AcceptsTradeIn, ImportSpec = c.ImportSpec,
                PlateCityKey = c.PlateCityKey, PlateAr = c.PlateAr, PlateEn = c.PlateEn,
                IsManifestOnly = c.IsManifestOnly, MileageKm = c.MileageKm,
                EngineAr = c.EngineAr, EngineEn = c.EngineEn, IsHybrid = c.IsHybrid,
                IsFuelEfficient = c.IsFuelEfficient, IsFamilyFriendly = c.IsFamilyFriendly,
                PaintStatus = c.PaintStatus, RepaintedPanels = c.RepaintedPanels,
                ChassisClean = c.ChassisClean, AirbagsIntact = c.AirbagsIntact, FloodFree = c.FloodFree,
                ConditionSummaryAr = c.ConditionSummaryAr, ConditionSummaryEn = c.ConditionSummaryEn,
                Showroom = c.Showroom, ListedAtUtc = c.ListedAtUtc,
                PhotoUrls = gallery
            };
            copy.ApplyValuation(c.CleanlinessScore, c.EstimatedFairPriceUsd, c.DealBadge);
            return copy;
        }).ToList();
    }

    public static string[] ResolveShowroomGallery(string modelKey, string colorKey, BodyType bodyType)
    {
        string front = ResolveShowroomPhoto(modelKey, colorKey, bodyType);
        bool isDark = colorKey is "black" or "grey" or "blue";

        string rear = bodyType switch
        {
            BodyType.Pickup => "/cars/gallery-pickup-rear.jpg",
            BodyType.Suv => isDark ? "/cars/gallery-suv-rear-dark.jpg" : "/cars/gallery-suv-rear-white.jpg",
            _ => isDark ? "/cars/gallery-sedan-rear-dark.jpg" : "/cars/gallery-sedan-rear-light.jpg"
        };

        string cockpit = modelKey is "land_cruiser" or "prado" or "patrol" or "tahoe" or "santafe" or "sorento" or "grand_cherokee" or "lx570"
            ? "/cars/gallery-interior-luxury.jpg"
            : "/cars/gallery-interior-sport.jpg";

        return [front, rear, cockpit, "/cars/gallery-seats-rear.jpg"];
    }

    public static string ResolveShowroomPhoto(string modelKey, string colorKey, BodyType bodyType) => modelKey switch
    {
        "land_cruiser" or "lx570" => "/cars/land-cruiser-white.jpg",
        "prado" => "/cars/prado-white.jpg",
        "patrol" => "/cars/patrol-white.jpg",
        "rav4" => "/cars/rav4-silver.jpg",
        "camry" => "/cars/camry-white.jpg",
        "corolla" => "/cars/corolla-white.jpg",
        "hilux" => "/cars/hilux-white.jpg",
        "tucson" => "/cars/tucson-white.jpg",
        "santafe" => "/cars/santafe-grey.jpg",
        "elantra" => "/cars/elantra-black.jpg",
        "sonata" => "/cars/sonata-white.jpg",
        "sportage" => "/cars/sportage-white.jpg",
        "sorento" => "/cars/sorento-black.jpg",
        "cerato" => "/cars/cerato-blue.jpg",
        "k5" => "/cars/k5-grey.jpg",
        "charger" or "challenger" => "/cars/charger-black.jpg",
        "300" => "/cars/chrysler300-black.jpg",
        "tahoe" => "/cars/tahoe-black.jpg",
        "sentra" or "altima" or "malibu" => "/cars/sentra-silver.jpg",
        "grand_cherokee" => "/cars/cherokee-grey.jpg",
        _ => bodyType switch
        {
            BodyType.Pickup => "/cars/hilux-white.jpg",
            BodyType.Suv => colorKey == "black" ? "/cars/tahoe-black.jpg" : "/cars/tucson-white.jpg",
            _ => "/cars/sentra-silver.jpg"
        }
    };
}
