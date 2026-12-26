using System.Text;

namespace Sayarty.Core.Ontology;

public sealed record ModelDefinition(
    string MakeKey,
    string MakeAr,
    string MakeEn,
    string ModelKey,
    string ModelAr,
    string ModelEn,
    Models.BodyType DefaultBodyType,
    string[] IraqiAliases
);

public sealed record ColorDefinition(string Key, string Ar, string En, string[] Aliases);
public sealed record PlateDefinition(string Key, string Ar, string En, string[] Aliases);

/// <summary>
/// Closed proprietary Iraqi automotive ontology.
/// Runs strictly server-side; maps Iraqi street slang, nicknames, currency units,
/// import specs, and plate regions into canonical structured concepts.
/// </summary>
public static class IraqiAutomotiveOntology
{
    public const int DefaultIqdPerUsd = 1500;

    public static readonly ModelDefinition[] ModelsCatalog =
    [
        new("toyota", "تويوتا", "Toyota", "land_cruiser", "لاندكروزر (مونيكا)", "Land Cruiser", Models.BodyType.Suv,
            ["مونيكا", "مونيكه", "لاندكروز", "لاندكروزر", "لاند كروزر", "جيكسار", "فيكسار", "gxr", "vxr", "land cruiser", "landcruiser", "monica"]),
        new("toyota", "تويوتا", "Toyota", "prado", "برادو", "Prado", Models.BodyType.Suv,
            ["برادو", "برادوا", "prado"]),
        new("toyota", "تويوتا", "Toyota", "rav4", "راف فور", "RAV4", Models.BodyType.Suv,
            ["راف فور", "رافور", "راف 4", "rav4", "rav 4"]),
        new("toyota", "تويوتا", "Toyota", "camry", "كامري", "Camry", Models.BodyType.Sedan,
            ["كامري", "كامرى", "camry"]),
        new("toyota", "تويوتا", "Toyota", "corolla", "كورولا", "Corolla", Models.BodyType.Sedan,
            ["كورولا", "كرولا", "كورلا", "corolla"]),
        new("toyota", "تويوتا", "Toyota", "hilux", "هايلوكس", "Hilux", Models.BodyType.Pickup,
            ["هايلوكس", "هايلكس", "بيك اب", "hilux"]),

        new("hyundai", "هيونداي", "Hyundai", "tucson", "توسان", "Tucson", Models.BodyType.Suv,
            ["توسان", "tucson"]),
        new("hyundai", "هيونداي", "Hyundai", "santafe", "سانتافي", "Santa Fe", Models.BodyType.Suv,
            ["سانتافي", "سانتا في", "سنتافي", "santa fe", "santafe"]),
        new("hyundai", "هيونداي", "Hyundai", "elantra", "إلنترا", "Elantra", Models.BodyType.Sedan,
            ["النترا", "إلنترا", "لنترا", "elantra"]),
        new("hyundai", "هيونداي", "Hyundai", "sonata", "سوناتا", "Sonata", Models.BodyType.Sedan,
            ["سوناتا", "سوناته", "sonata"]),

        new("kia", "كيا", "Kia", "sportage", "سبورتج", "Sportage", Models.BodyType.Suv,
            ["سبورتج", "سبورتاج", "sportage"]),
        new("kia", "كيا", "Kia", "sorento", "سورينتو", "Sorento", Models.BodyType.Suv,
            ["سورينتو", "سرنتو", "sorento"]),
        new("kia", "كيا", "Kia", "cerato", "سيراتو", "Cerato", Models.BodyType.Sedan,
            ["سيراتو", "فورتي", "فورتى", "cerato", "forte"]),
        new("kia", "كيا", "Kia", "k5", "أوبتيما K5", "K5 / Optima", Models.BodyType.Sedan,
            ["اوبتيما", "أوبتيما", "k5", "optima"]),

        new("dodge", "دودج", "Dodge", "charger", "تشارجر", "Charger", Models.BodyType.Sedan,
            ["تشارجر", "جارجر", "شارجر", "charger"]),
        new("dodge", "دودج", "Dodge", "challenger", "تشالنجر", "Challenger", Models.BodyType.Sedan,
            ["تشالنجر", "جالنجر", "challenger"]),
        new("chrysler", "كرايسلر", "Chrysler", "300", "كرايسلر (أوباما)", "Chrysler 300", Models.BodyType.Sedan,
            ["اوباما", "أوباما", "كرايسلر", "chrysler", "obama"]),

        new("chevrolet", "شيفروليه", "Chevrolet", "tahoe", "تاهو", "Tahoe", Models.BodyType.Suv,
            ["تاهو", "tahoe"]),
        new("chevrolet", "شيفروليه", "Chevrolet", "malibu", "ماليبو", "Malibu", Models.BodyType.Sedan,
            ["ماليبو", "malibu"]),

        new("nissan", "نيسان", "Nissan", "patrol", "باترول", "Patrol", Models.BodyType.Suv,
            ["باترول", "بترول", "patrol"]),
        new("nissan", "نيسان", "Nissan", "altima", "ألتيما", "Altima", Models.BodyType.Sedan,
            ["التيما", "ألتيما", "altima"]),
        new("nissan", "نيسان", "Nissan", "sentra", "سنترا", "Sentra", Models.BodyType.Sedan,
            ["سنترا", "سينترا", "sentra"]),

        new("jeep", "جيب", "Jeep", "grand_cherokee", "جيب لاريدو / شيروكي", "Grand Cherokee", Models.BodyType.Suv,
            ["لاريدو", "شيروكي", "جراند شيروكي", "جيب لاريدو", "cherokee", "laredo"]),
        new("lexus", "لكزس", "Lexus", "lx570", "لكزس LX570", "Lexus LX570", Models.BodyType.Suv,
            ["لكزس", "لكسز", "lx570", "lexus"])
    ];

    public static readonly ColorDefinition[] Colors =
    [
        new("white", "أبيض", "White", ["ابيض", "أبيض", "بيضه", "بيضاء", "بيضة", "لؤلؤي", "لولوي", "white", "pearl"]),
        new("black", "أسود", "Black", ["اسود", "أسود", "سوده", "سوداء", "سودة", "black"]),
        new("silver", "سلفر", "Silver", ["سلفر", "فضي", "فضيه", "silver"]),
        new("grey", "رمادي", "Grey", ["رمادي", "رصاصي", "رماديه", "grey", "gray"]),
        new("blue", "أزرق", "Blue", ["ازرق", "أزرق", "سمائي", "كحلي", "نيلي", "blue"]),
        new("red", "أحمر", "Red", ["احمر", "أحمر", "ماروني", "عنابي", "دم الغزال", "red"]),
        new("gold", "ذهبي", "Gold", ["ذهبي", "شامبين", "بيجي", "gold", "beige"])
    ];

    public static readonly PlateDefinition[] Plates =
    [
        new("baghdad", "رقم بغداد", "Baghdad Plate", ["بغداد", "رقم بغداد", "بغدادي", "baghdad"]),
        new("erbil", "رقم أربيل", "Erbil Plate", ["اربيل", "أربيل", "شمالي", "رقم شمالي", "هولير", "erbil"]),
        new("basra", "رقم البصرة", "Basra Plate", ["بصره", "بصرة", "البصرة", "البصره", "جنوبي", "basra"]),
        new("mosul", "رقم نينوى (الموصل)", "Nineveh / Mosul Plate", ["موصل", "الموصل", "نينوى", "mosul"]),
        new("najaf", "رقم النجف", "Najaf Plate", ["نجف", "النجف", "najaf"]),
        new("karbala", "رقم كربلاء", "Karbala Plate", ["كربلاء", "كربلا", "karbala"]),
        new("sulaymaniyah", "رقم السليمانية", "Sulaymaniyah Plate", ["سليمانيه", "سليمانية", "السليمانية", "sulaymaniyah"]),
        new("anbar", "رقم الأنبار", "Anbar Plate", ["انبار", "أنبار", "الأنبار", "الانبار", "anbar"])
    ];

    public static readonly Dictionary<string, string[]> MakeAliases = new()
    {
        ["toyota"] = ["تويوتا", "تيوتا", "toyota"],
        ["hyundai"] = ["هيونداي", "هونداي", "hyundai"],
        ["kia"] = ["كيا", "kia"],
        ["dodge"] = ["دودج", "دوج", "dodge"],
        ["chrysler"] = ["كرايسلر", "chrysler"],
        ["chevrolet"] = ["شيفروليه", "شفر", "شفروليت", "chevrolet", "chevy"],
        ["nissan"] = ["نيسان", "nissan"],
        ["jeep"] = ["جيب", "jeep"],
        ["lexus"] = ["لكزس", "لكسز", "lexus"]
    };

    public static string NormalizeArabic(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;

        var sb = new StringBuilder(input.Length);
        foreach (char ch in input.ToLowerInvariant())
        {
            // Strip Arabic diacritics & tatweel
            if ((ch >= '\u064B' && ch <= '\u065F') || ch == '\u0640')
                continue;

            char mapped = ch switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ة' => 'ه',
                'ى' => 'ي',
                '٠' => '0',
                '١' => '1',
                '٢' => '2',
                '٣' => '3',
                '٤' => '4',
                '٥' => '5',
                '٦' => '6',
                '٧' => '7',
                '٨' => '8',
                '٩' => '9',
                '،' or '؟' or '«' or '»' or '"' or '\'' or '!' => ' ',
                _ => ch
            };
            sb.Append(mapped);
        }

        return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
    }

    public static ModelDefinition? FindModel(string modelKey) =>
        ModelsCatalog.FirstOrDefault(m => m.ModelKey.Equals(modelKey, StringComparison.OrdinalIgnoreCase));

    public static ColorDefinition? FindColor(string? colorKey) =>
        colorKey is null ? null : Colors.FirstOrDefault(c => c.Key.Equals(colorKey, StringComparison.OrdinalIgnoreCase));

    public static PlateDefinition? FindPlate(string? plateKey) =>
        plateKey is null ? null : Plates.FirstOrDefault(p => p.Key.Equals(plateKey, StringComparison.OrdinalIgnoreCase));
}
