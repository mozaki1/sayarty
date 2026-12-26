using Sayarty.Core.Algorithms;
using Sayarty.Core.Models;
using Sayarty.Core.Ontology;
using Sayarty.Core.Services;

namespace Sayarty.Core.Tests;

public class SayartyAlgorithmTests
{
    private readonly IraqiDialectParser _parser = new();
    private readonly CleanlinessScorer _cleanliness = new();
    private readonly FairPriceEngine _fairPrice = new();
    private readonly SayartyRanker _ranker = new();

    private SayartyEngineService CreateEngine() =>
        new(_parser, _cleanliness, _fairPrice, _ranker, new VoiceListingExtractor(_parser, _cleanliness, _fairPrice));

    [Fact]
    public void Parser_Understands_Iraqi_Tucson_Shaddat_ZeroPaint_Baghdad()
    {
        var q = _parser.Parse("أكو توسان 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟");

        Assert.Contains("tucson", q.ModelKeys);
        Assert.Equal(2021, q.MinYear);
        Assert.Equal("white", q.ColorKey);
        Assert.True(q.RequireZeroPaint);
        Assert.Equal("baghdad", q.PlateCityKey);
        Assert.Equal(25000, q.MaxPriceUsd);
    }

    [Fact]
    public void Parser_Understands_Monica_Nickname_And_6_Shaddat_Gcc()
    {
        var q = _parser.Parse("أكو مونيكا 2020 خليجي بدون صبغ جوة 6 شدات وبيها مجال؟");

        Assert.Contains("land_cruiser", q.ModelKeys);
        Assert.Equal(ImportSpec.Gcc, q.ImportSpec);
        Assert.Equal(60000, q.MaxPriceUsd);
        Assert.True(q.IsNegotiable);
        Assert.True(q.RequireZeroPaint);
    }

    [Fact]
    public void Parser_Understands_Combined_Shadda_And_Waraqa_And_Obama_TradeIn()
    {
        var q = _parser.Parse("أوباما 2020 سودة، السعر شدة و 85 ورقة، تقبل مراوس");

        Assert.Contains("300", q.ModelKeys);
        Assert.Equal("black", q.ColorKey);
        Assert.Equal(18500, q.ExactPriceUsd);
        Assert.True(q.AcceptsTradeIn);
    }

    [Fact]
    public void Parser_Understands_3_Shaddat_20_Waraqa_And_Mileage_For_VoiceToList()
    {
        var q = _parser.Parse("سانتافي 2022 رمادي، وارد خليجي، ماشية 35 ألف، بدون صبغ، رقم بغداد، السعر 3 شدات و 20 ورقة");

        Assert.Contains("santafe", q.ModelKeys);
        Assert.Equal(2022, q.MinYear);
        Assert.Equal("grey", q.ColorKey);
        Assert.Equal(35000, q.MileageKm);
        Assert.Equal(32000, q.ExactPriceUsd);
    }

    [Fact]
    public void PriceFormatter_Converts_Usd_To_Authentic_Iraqi_Arabic()
    {
        Assert.Equal("شدتين و 35 ورقة", IraqiPriceFormatter.ToIraqiArabic(23500));
        Assert.Equal("شدة ونص", IraqiPriceFormatter.ToIraqiArabic(15000));
        Assert.Equal("5 شدات و 85 ورقة", IraqiPriceFormatter.ToIraqiArabic(58500));
        Assert.Equal("شدتين", IraqiPriceFormatter.ToIraqiArabic(20000));
    }

    [Fact]
    public void Flooded_Salvage_Car_Never_Gets_Loqta_Badge_Despite_Low_Price()
    {
        var seed = IraqiSeedCatalog.CreateScoredSeed(_cleanliness, _fairPrice);
        var salvageTucson = seed.Single(c => c.Id == "IQ-CAR-021");

        Assert.True(salvageTucson.CleanlinessScore < 50);
        Assert.NotEqual(DealBadge.Loqta, salvageTucson.DealBadge);
    }

    [Fact]
    public async Task Engine_Returns_Exact_Baghdad_Clean_Tucson_And_Supports_FollowUp_Refinement()
    {
        var engine = CreateEngine();

        var first = await engine.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "أكو توسان أو سبورتج 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.True(first.ExactMatch);
        Assert.Equal(2, first.Cars.Count);
        Assert.Contains("أي أكو!", first.SpokenReplyAr);

        // Multi-turn follow-up: "أكو بيها مجال؟" -> narrows from 2 cars to the 1 negotiable Tucson!
        var followUp = await engine.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "أكو بيها مجال؟",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.True(followUp.ExactMatch);
        Assert.Single(followUp.Cars);
        Assert.Equal("IQ-CAR-001", followUp.Cars[0].Id);
    }

    [Fact]
    public async Task Smart_Maku_Bas_Akow_Relaxer_Never_Returns_Empty_Screen()
    {
        var engine = CreateEngine();

        // Unrealistically tight budget ($21,500) for a 2021 GCC white zero-paint Baghdad Tucson ($23,500)
        var res = await engine.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "أكو توسان 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين و 15 ورقة؟",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.False(res.ExactMatch);
        Assert.NotNull(res.RelaxedReasonAr);
        Assert.Contains("ماكو", res.RelaxedReasonAr);
        Assert.Contains("أكو", res.RelaxedReasonAr);
        Assert.NotEmpty(res.Cars);
        Assert.Equal("IQ-CAR-001", res.Cars[0].Id);
    }

    [Fact]
    public async Task VoiceToList_Extracts_15Sec_Dealer_Speech_And_Publishes_Live()
    {
        var engine = CreateEngine();

        var draft = await engine.CreateListingDraftAsync(new VoiceListingDraftRequest(
            TranscriptText: "سانتافي 2022 رمادي، وارد خليجي، ماشية 35 ألف، بدون صبغ، رقم بغداد، السعر 3 شدات و 20 ورقة وبيها مجال",
            AudioBase64: null, AudioMimeType: null, ShowroomNameAr: "معرض أبو زينب — بغداد", DealerPhone: "+9647701234567"));

        Assert.Equal("santafe", draft.ModelKey);
        Assert.Equal(2022, draft.Year);
        Assert.Equal(32000, draft.PriceUsd);
        Assert.True(draft.PreviewCleanlinessScore >= 95);
        Assert.Empty(draft.MissingFieldsAr);

        var published = engine.PublishListing(new PublishListingRequest(
            draft.DraftId, draft.MakeKey, draft.ModelKey, draft.Year, draft.ColorKey,
            draft.PriceUsd, draft.ImportSpec, draft.PlateCityKey, draft.MileageKm,
            draft.PaintStatus, draft.IsNegotiable, draft.AcceptsTradeIn,
            ChassisClean: true, AirbagsIntact: true, FloodFree: true,
            ShowroomNameAr: "معرض أبو زينب — بغداد", DealerPhone: "+9647701234567"));

        Assert.NotNull(engine.GetListingById(published.Id));
        Assert.True(engine.GetFlywheelLogs().Count >= 2);
    }
}
