using Sayarty.Application.Abstractions;
using Sayarty.Domain.Enums;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Infrastructure.Ontology;

/// <summary>
/// Infrastructure Adapter for IIraqiOntologyProvider (OCP + DIP).
/// In V2 this can be swapped to a PostgreSQL-backed or Government-Domain ontology without changing parsers.
/// </summary>
public sealed class DefaultIraqiAutomotiveOntologyProvider : IIraqiOntologyProvider
{
    public int DefaultIqdPerUsd => 1500;

    public IReadOnlyList<ModelDefinition> Models { get; } =
    [
        new("toyota", "تويوتا", "Toyota", "land_cruiser", "لاندكروزر (مونيكا)", "Land Cruiser", BodyType.Suv,
            ["مونيكا", "مونيكه", "لاندكروز", "لاند كروز", "لاندكروزر", "لاند كروزر", "كروزر", "جيكسار", "فيكسار", "gxr", "vxr", "land cruiser", "landcruiser", "landcrouser", "cruiser", "monica"]),
        new("toyota", "تويوتا", "Toyota", "prado", "برادو", "Prado", BodyType.Suv,
            ["برادو", "برادوا", "prado"]),
        new("toyota", "تويوتا", "Toyota", "rav4", "راف فور", "RAV4", BodyType.Suv,
            ["راف فور", "رافور", "راف 4", "rav4", "rav 4"]),
        new("toyota", "تويوتا", "Toyota", "camry", "كامري", "Camry", BodyType.Sedan,
            ["كامري", "كامرى", "camry"]),
        new("toyota", "تويوتا", "Toyota", "corolla", "كورولا", "Corolla", BodyType.Sedan,
            ["كورولا", "كرولا", "كورلا", "corolla"]),
        new("toyota", "تويوتا", "Toyota", "hilux", "هايلوكس", "Hilux", BodyType.Pickup,
            ["هايلوكس", "هايلكس", "بيك اب", "hilux"]),

        new("hyundai", "هيونداي", "Hyundai", "tucson", "توسان", "Tucson", BodyType.Suv, ["توسان", "tucson"]),
        new("hyundai", "هيونداي", "Hyundai", "santafe", "سانتافي", "Santa Fe", BodyType.Suv, ["سانتافي", "سانتا في", "سنتافي", "santa fe", "santafe"]),
        new("hyundai", "هيونداي", "Hyundai", "elantra", "إلنترا", "Elantra", BodyType.Sedan, ["النترا", "إلنترا", "لنترا", "elantra"]),
        new("hyundai", "هيونداي", "Hyundai", "sonata", "سوناتا", "Sonata", BodyType.Sedan, ["سوناتا", "سوناته", "sonata"]),

        new("kia", "كيا", "Kia", "sportage", "سبورتج", "Sportage", BodyType.Suv, ["سبورتج", "سبورتاج", "sportage"]),
        new("kia", "كيا", "Kia", "sorento", "سورينتو", "Sorento", BodyType.Suv, ["سورينتو", "سرنتو", "sorento"]),
        new("kia", "كيا", "Kia", "cerato", "سيراتو", "Cerato", BodyType.Sedan, ["سيراتو", "فورتي", "فورتى", "cerato", "forte"]),
        new("kia", "كيا", "Kia", "k5", "أوبتيما K5", "K5 / Optima", BodyType.Sedan, ["اوبتيما", "أوبتيما", "k5", "optima"]),

        new("dodge", "دودج", "Dodge", "charger", "تشارجر", "Charger", BodyType.Sedan, ["تشارجر", "جارجر", "شارجر", "charger"]),
        new("dodge", "دودج", "Dodge", "challenger", "تشالنجر", "Challenger", BodyType.Sedan, ["تشالنجر", "جالنجر", "challenger"]),
        new("chrysler", "كرايسلر", "Chrysler", "300", "كرايسلر (أوباما)", "Chrysler 300", BodyType.Sedan, ["اوباما", "أوباما", "كرايسلر", "chrysler", "obama"]),

        new("chevrolet", "شيفروليه", "Chevrolet", "tahoe", "تاهو", "Tahoe", BodyType.Suv, ["تاهو", "tahoe"]),
        new("chevrolet", "شيفروليه", "Chevrolet", "malibu", "ماليبو", "Malibu", BodyType.Sedan, ["ماليبو", "malibu"]),

        new("nissan", "نيسان", "Nissan", "patrol", "باترول", "Patrol", BodyType.Suv, ["باترول", "بترول", "patrol"]),
        new("nissan", "نيسان", "Nissan", "altima", "ألتيما", "Altima", BodyType.Sedan, ["التيما", "ألتيما", "altima"]),
        new("nissan", "نيسان", "Nissan", "sentra", "سنترا", "Sentra", BodyType.Sedan, ["سنترا", "سينترا", "sentra"]),

        new("jeep", "جيب", "Jeep", "grand_cherokee", "جيب لاريدو / شيروكي", "Grand Cherokee", BodyType.Suv, ["لاريدو", "شيروكي", "جراند شيروكي", "جيب لاريدو", "cherokee", "laredo"]),
        new("lexus", "لكزس", "Lexus", "lx570", "لكزس LX570", "Lexus LX570", BodyType.Suv, ["لكزس", "لكسز", "lx570", "lexus"])
    ];

    public IReadOnlyList<ColorDefinition> Colors { get; } =
    [
        new("white", "أبيض", "White", ["ابيض", "أبيض", "بيضه", "بيضاء", "بيضة", "لؤلؤي", "لولوي", "white", "pearl"]),
        new("black", "أسود", "Black", ["اسود", "أسود", "سوده", "سوداء", "سودة", "black"]),
        new("silver", "سلفر", "Silver", ["سلفر", "فضي", "فضيه", "silver"]),
        new("grey", "رمادي", "Grey", ["رمادي", "رصاصي", "رماديه", "grey", "gray"]),
        new("blue", "أزرق", "Blue", ["ازرق", "أزرق", "سمائي", "كحلي", "نيلي", "blue"]),
        new("red", "أحمر", "Red", ["احمر", "أحمر", "ماروني", "عنابي", "دم الغزال", "red"]),
        new("gold", "ذهبي", "Gold", ["ذهبي", "شامبين", "بيجي", "gold", "beige"])
    ];

    public IReadOnlyList<PlateDefinition> Plates { get; } =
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

    public IReadOnlyDictionary<string, string[]> MakeAliases { get; } = new Dictionary<string, string[]>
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

    public ModelDefinition? FindModel(string modelKey) =>
        Models.FirstOrDefault(m => m.ModelKey.Equals(modelKey, StringComparison.OrdinalIgnoreCase));

    public ColorDefinition? FindColor(string? colorKey) =>
        colorKey is null ? null : Colors.FirstOrDefault(c => c.Key.Equals(colorKey, StringComparison.OrdinalIgnoreCase));

    public PlateDefinition? FindPlate(string? plateKey) =>
        plateKey is null ? null : Plates.FirstOrDefault(p => p.Key.Equals(plateKey, StringComparison.OrdinalIgnoreCase));
}
