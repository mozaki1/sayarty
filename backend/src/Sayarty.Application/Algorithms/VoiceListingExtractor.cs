using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;
using Sayarty.Domain.Services;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Algorithms;

/// <summary>
/// 15-Second Voice-to-List Engine for showrooms & sellers (depends purely on abstractions — DIP).
/// </summary>
public sealed class VoiceListingExtractor(
    IIraqiDialectParser parser,
    IIraqiOntologyProvider ontology,
    ICleanlinessScorer cleanlinessScorer,
    IFairPriceEngine fairPriceEngine) : IVoiceListingExtractor
{
    public VoiceListingDraftResponse ExtractDraft(
        string transcriptAr,
        string? showroomNameAr = null,
        string? dealerPhone = null)
    {
        var parsed = parser.Parse(transcriptAr);
        var modelDef = ontology.FindModel(parsed.ModelKeys.FirstOrDefault() ?? "tucson") ?? ontology.Models[0];
        var colorDef = ontology.FindColor(parsed.ColorKey) ?? ontology.Colors[0];
        var plateDef = ontology.FindPlate(parsed.PlateCityKey) ?? ontology.Plates[0];

        int year = parsed.MinYear ?? 2022;
        int priceUsd = parsed.ExactPriceUsd ?? parsed.MaxPriceUsd ?? 0;
        int mileageKm = parsed.MileageKm ?? 40000;
        ImportSpec importSpec = parsed.ImportSpec ?? ImportSpec.Gcc;

        var norm = ArabicTextNormalizer.Normalize(transcriptAr);
        PaintStatus paint = PaintStatus.ZeroPaint;
        int repaintedPanels = 0;

        if (parsed.RequireZeroPaint != true)
        {
            if (norm.Contains("تبديل") || norm.Contains("جاملغ"))
            {
                paint = PaintStatus.PanelReplaced;
                repaintedPanels = 1;
            }
            else if (norm.Contains("صبغ بارد") || norm.Contains("تعديل بارد"))
            {
                paint = PaintStatus.ColdDentRepair;
                repaintedPanels = 1;
            }
            else if (norm.Contains("صبغ"))
            {
                paint = PaintStatus.MinorCosmetic;
                repaintedPanels = 1;
            }
        }

        var previewCar = new CarListing
        {
            Id = "draft-preview",
            MakeKey = modelDef.MakeKey,
            MakeAr = modelDef.MakeAr,
            MakeEn = modelDef.MakeEn,
            ModelKey = modelDef.ModelKey,
            ModelAr = modelDef.ModelAr,
            ModelEn = modelDef.ModelEn,
            Year = year,
            ColorKey = colorDef.Key,
            ColorAr = colorDef.Ar,
            ColorEn = colorDef.En,
            BodyType = modelDef.DefaultBodyType,
            PriceUsd = priceUsd > 0 ? priceUsd : 25000,
            IsNegotiable = parsed.IsNegotiable ?? true,
            AcceptsTradeIn = parsed.AcceptsTradeIn ?? false,
            ImportSpec = importSpec,
            PlateCityKey = plateDef.Key,
            PlateAr = plateDef.Ar,
            PlateEn = plateDef.En,
            MileageKm = mileageKm,
            EngineAr = "4 سلندر",
            EngineEn = "4-Cyl",
            PaintStatus = paint,
            RepaintedPanels = repaintedPanels,
            ChassisClean = true,
            AirbagsIntact = true,
            FloodFree = true,
            ConditionSummaryAr = paint == PaintStatus.ZeroPaint ? "بدون صبغ · نظيفة" : "ضرر بسيط",
            ConditionSummaryEn = paint == PaintStatus.ZeroPaint ? "Zero Paint · Clean" : "Minor Repair",
            Showroom = new ShowroomInfo(
                "sh-preview",
                showroomNameAr ?? "معرضك الموثّق",
                "Your Verified Showroom",
                "بغداد", "Baghdad", "المنصور", "Al-Mansour",
                dealerPhone ?? "+9647700000000",
                IsVerified: true,
                TrustScore: 0.90)
        };

        int cleanScore = cleanlinessScorer.CalculateScore(previewCar);
        var valuation = fairPriceEngine.Evaluate(previewCar, cleanScore);
        var (_, badgeAr, _) = FairPriceEngine.FormatBadge(valuation.Badge);

        var missing = new List<string>();
        if (parsed.ModelKeys.Count == 0) missing.Add("نوع وموديل السيارة");
        if (!parsed.MinYear.HasValue) missing.Add("سنة الصنع (الموديل)");
        if (priceUsd <= 0) missing.Add("السعر بالشدات أو الدولار");
        if (string.IsNullOrEmpty(parsed.PlateCityKey)) missing.Add("محافظة اللوحة (رقم بغداد/أربيل...)");
        if (!parsed.MileageKm.HasValue) missing.Add("المسافة المقطوعة (كم)");

        return new VoiceListingDraftResponse(
            DraftId: $"DRF-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TranscriptAr: transcriptAr,
            MakeKey: modelDef.MakeKey,
            MakeAr: modelDef.MakeAr,
            MakeEn: modelDef.MakeEn,
            ModelKey: modelDef.ModelKey,
            ModelAr: modelDef.ModelAr,
            ModelEn: modelDef.ModelEn,
            Year: year,
            ColorKey: colorDef.Key,
            ColorAr: colorDef.Ar,
            ColorEn: colorDef.En,
            PriceUsd: priceUsd,
            PriceIraqiAr: IraqiPriceFormatter.ToIraqiArabic(priceUsd),
            PriceIraqiEn: IraqiPriceFormatter.ToIraqiEnglish(priceUsd),
            ImportSpec: importSpec,
            PlateCityKey: plateDef.Key,
            PlateAr: plateDef.Ar,
            MileageKm: mileageKm,
            PaintStatus: paint,
            IsNegotiable: parsed.IsNegotiable ?? true,
            AcceptsTradeIn: parsed.AcceptsTradeIn ?? false,
            PreviewCleanlinessScore: cleanScore,
            EstimatedFairPriceUsd: valuation.EstimatedFairPriceUsd,
            PreviewDealBadgeAr: badgeAr,
            MissingFieldsAr: missing);
    }
}
