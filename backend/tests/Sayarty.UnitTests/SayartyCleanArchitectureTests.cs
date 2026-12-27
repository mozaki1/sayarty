using Sayarty.Application.Abstractions;
using Sayarty.Application.Algorithms;
using Sayarty.Application.Contracts;
using Sayarty.Application.Ontology;
using Sayarty.Application.Options;
using Sayarty.Application.UseCases;
using Sayarty.Domain.Enums;
using Sayarty.Domain.Services;
using Sayarty.Domain.ValueObjects;
using Sayarty.Infrastructure.Ontology;
using Sayarty.Infrastructure.Persistence;

namespace Sayarty.UnitTests;

public class SayartyCleanArchitectureTests
{
    private readonly IIraqiOntologyProvider _ontology = new DefaultIraqiAutomotiveOntologyProvider();
    private readonly ICleanlinessScorer _cleanliness = new CleanlinessScorer();
    private readonly IFairPriceEngine _fairPrice = new FairPriceEngine();

    private IIraqiDialectParser CreateParser() => new IraqiDialectParser(_ontology);

    private ISayartyRanker CreateRanker(RankingWeightsOptions? weights = null, IEnumerable<IRelaxationStrategy>? strategies = null) =>
        new SayartyRanker(
            weights ?? new RankingWeightsOptions(),
            strategies ?? [new BudgetRelaxationStrategy(), new ColorAndYearRelaxationStrategy(), new PlateGovernorateRelaxationStrategy()]);

    private (IVoiceSearchUseCase Search, IVoiceListingUseCase Listing, ICarCatalogQueryUseCase Catalog, IFlywheelQueryUseCase Flywheel)
        CreateUseCases(IMultimodalVoiceProvider? voiceProvider = null)
    {
        var parser = CreateParser();
        var ranker = CreateRanker();
        var composer = new IraqiReplyComposer(_ontology);
        var extractor = new VoiceListingExtractor(parser, _ontology, _cleanliness, _fairPrice);
        var repo = new InMemoryCarCatalogRepository(_cleanliness, _fairPrice);
        var sessions = new InMemoryVoiceSessionStore();
        var flywheel = new InMemoryFlywheelLogger();
        var provider = voiceProvider ?? new StubVoiceProvider("أكو توسان 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟");
        var tts = new StubVoiceSynthesizer();
        var brain = new StubConversationBrain();

        return (
            new VoiceSearchUseCase(provider, tts, brain, parser, repo, sessions, ranker, composer, flywheel),
            new VoiceListingUseCase(provider, extractor, _ontology, _cleanliness, _fairPrice, ranker, repo, flywheel),
            new CarCatalogQueryUseCase(repo, ranker, flywheel),
            new FlywheelQueryUseCase(flywheel)
        );
    }

    [Fact]
    public void Parser_Understands_Iraqi_Tucson_Shaddat_ZeroPaint_Baghdad()
    {
        var q = CreateParser().Parse("أكو توسان 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟");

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
        var q = CreateParser().Parse("أكو مونيكا 2020 خليجي بدون صبغ جوة 6 شدات وبيها مجال؟");

        Assert.Contains("land_cruiser", q.ModelKeys);
        Assert.Equal(ImportSpec.Gcc, q.ImportSpec);
        Assert.Equal(60000, q.MaxPriceUsd);
        Assert.True(q.IsNegotiable);
        Assert.True(q.RequireZeroPaint);
    }

    [Fact]
    public void Parser_Understands_Combined_Shadda_And_Waraqa_And_Obama_TradeIn()
    {
        var q = CreateParser().Parse("أوباما 2020 سودة، السعر شدة و 85 ورقة، تقبل مراوس");

        Assert.Contains("300", q.ModelKeys);
        Assert.Equal("black", q.ColorKey);
        Assert.Equal(18500, q.ExactPriceUsd);
        Assert.True(q.AcceptsTradeIn);
    }

    [Fact]
    public void Parser_Understands_3_Shaddat_20_Waraqa_And_Mileage_For_VoiceToList()
    {
        var q = CreateParser().Parse("سانتافي 2022 رمادي، وارد خليجي، ماشية 35 ألف، بدون صبغ، رقم بغداد، السعر 3 شدات و 20 ورقة");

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
    public async Task VoiceSearchUseCase_Returns_Exact_Matches_And_Supports_FollowUp_Refinement()
    {
        var (search, _, _, _) = CreateUseCases();

        var first = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "أكو توسان أو سبورتج 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.True(first.ExactMatch);
        Assert.Equal(2, first.Cars.Count);
        Assert.Contains("أي أكو", first.SpokenReplyAr);

        var followUp = await search.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "أكو بيها مجال؟",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.True(followUp.ExactMatch);
        Assert.Single(followUp.Cars);
        Assert.Equal("IQ-CAR-001", followUp.Cars[0].Id);
    }

    [Fact]
    public async Task Smart_Maku_Bas_Akow_Relaxer_Uses_Ocp_Strategies_And_Never_Returns_Empty()
    {
        var (search, _, _, _) = CreateUseCases();

        var res = await search.SearchAsync(new VoiceSearchRequest(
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
    public async Task Dip_Allows_Swapping_Audio_Provider_Cleanly_For_Unit_Testing()
    {
        var stubAudio = new StubVoiceProvider("أكو مونيكا 2020 خليجي بدون صبغ جوة 6 شدات؟");
        var (search, _, _, _) = CreateUseCases(stubAudio);

        var res = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: null,
            AudioBase64: "RkFLRV9BVURJT19CWVRFUw==",
            AudioMimeType: "audio/mp4",
            SessionId: null));

        Assert.True(res.ExactMatch);
        Assert.Single(res.Cars);
        Assert.Equal("IQ-CAR-003", res.Cars[0].Id);
    }

    [Fact]
    public async Task VoiceListingUseCase_Extracts_15Sec_Dealer_Speech_And_Publishes_Live()
    {
        var (_, listing, catalog, flywheel) = CreateUseCases();

        var draft = await listing.CreateDraftAsync(new VoiceListingDraftRequest(
            TranscriptText: "سانتافي 2022 رمادي، وارد خليجي، ماشية 35 ألف، بدون صبغ، رقم بغداد، السعر 3 شدات و 20 ورقة وبيها مجال",
            AudioBase64: null, AudioMimeType: null, ShowroomNameAr: "معرض أبو زينب — بغداد", DealerPhone: "+9647701234567"));

        Assert.Equal("santafe", draft.ModelKey);
        Assert.Equal(2022, draft.Year);
        Assert.Equal(32000, draft.PriceUsd);
        Assert.True(draft.PreviewCleanlinessScore >= 95);
        Assert.Empty(draft.MissingFieldsAr);

        var published = await listing.PublishAsync(new PublishListingRequest(
            draft.DraftId, draft.MakeKey, draft.ModelKey, draft.Year, draft.ColorKey,
            draft.PriceUsd, draft.ImportSpec, draft.PlateCityKey, draft.MileageKm,
            draft.PaintStatus, draft.IsNegotiable, draft.AcceptsTradeIn,
            ChassisClean: true, AirbagsIntact: true, FloodFree: true,
            ShowroomNameAr: "معرض أبو زينب — بغداد", DealerPhone: "+9647701234567"));

        Assert.NotNull(await catalog.GetByIdAsync(published.Id));
        var logs = await flywheel.GetRecentLogsAsync();
        Assert.True(logs.Count >= 2);
    }

    [Fact]
    public async Task FollowUp_Price_Question_Answers_Directly_Without_Resetting_Search_And_Shows_Brand_Chip()
    {
        var (search, _, _, _) = CreateUseCases();

        var first = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "والله دا ادور على تويوتا",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.True(first.ExactMatch);
        Assert.Contains("تويوتا", first.UnderstoodChipsAr);
        Assert.True(first.Cars.Count >= 5);

        var priceQa = await search.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "شقد سعرها هذي الله يخليك؟",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.Equal(first.Cars.Count, priceQa.Cars.Count);
        Assert.Contains("سعر", priceQa.SpokenReplyAr);
        Assert.DoesNotContain("أي أكو وتدلل!", priceQa.SpokenReplyAr);
    }

    [Fact]
    public async Task FollowUp_Cheaper_After_Single_LandCruiser_Relaxes_To_Cheaper_Toyotas()
    {
        var (search, _, _, _) = CreateUseCases();

        var first = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "تويوتا لاندكروزر",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.Single(first.Cars);
        int initialPrice = first.Cars[0].PriceUsd;

        var cheaper = await search.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "ماكو أرخص شوية؟",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.NotEmpty(cheaper.Cars);
        Assert.All(cheaper.Cars, c => Assert.True(c.PriceUsd < initialPrice));
        Assert.Contains("الأرخص", cheaper.SpokenReplyAr);
    }

    [Fact]
    public async Task FollowUp_Unrecognized_Noise_Keeps_Cars_Instead_Of_Repeating_Initial_Search()
    {
        var (search, _, _, _) = CreateUseCases();

        var first = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "سيارة عائلية",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        var noise = await search.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "حدد اللون",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.Equal(first.Cars.Count, noise.Cars.Count);
        Assert.Contains("ما فهمت التعديل", noise.SpokenReplyAr);
    }

    [Fact]
    public async Task ListAll_Request_Shows_All_Clean_Cars_Without_Error()
    {
        var (search, _, _, _) = CreateUseCases();

        var res = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "طلع لي لسته بالسيارات إذا أمكن",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.True(res.ExactMatch);
        Assert.Equal(20, res.Cars.Count); // 20 clean cars, excluding flooded IQ-CAR-021
        Assert.DoesNotContain(res.Cars, c => c.Id == "IQ-CAR-021");
    }

    [Fact]
    public async Task Affirmative_Yes_Executes_Sayartys_Previous_Cheaper_Offer()
    {
        var (search, _, _, _) = CreateUseCases();

        var first = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "أكو توسان أو سبورتج 2021 بيضة، بدون صبغ، رقم بغداد، جوة شدتين ونص؟",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.Contains("تريد أرتبهن إلك من الأرخص", first.SpokenReplyAr);

        var yes = await search.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "اي والله إي نعم",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.True(yes.ExactMatch);
        Assert.Contains("الأرخص", yes.SpokenReplyAr);
        Assert.Equal("IQ-CAR-002", yes.Cars[0].Id); // Sportage $22,000 is cheaper than Tucson $23,500
    }

    [Fact]
    public async Task Iraqi_Performance_Slang_Finds_Clean_V8_And_V6_Power_Cars()
    {
        var (search, _, _, _) = CreateUseCases();

        var res = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "نضافه وشلعه وسرعه توب",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        Assert.True(res.ExactMatch);
        Assert.NotEmpty(res.Cars);
        Assert.Contains(res.Cars, c => c.Id is "IQ-CAR-014" or "IQ-CAR-011" or "IQ-CAR-003" or "IQ-CAR-012");
    }

    [Fact]
    public async Task Polite_Iraqi_Thanks_Replies_Warmly_And_Stops_AutoListen()
    {
        var (search, _, _, _) = CreateUseCases();

        var first = await search.SearchAsync(new VoiceSearchRequest(
            TranscriptText: "تويوتا لاندكروزر",
            AudioBase64: null, AudioMimeType: null, SessionId: null));

        var thanks = await search.RefineAsync(new VoiceSearchRequest(
            TranscriptText: "ممتاز يعطيك الف عافيه",
            AudioBase64: null, AudioMimeType: null, SessionId: first.SessionId));

        Assert.False(thanks.ShouldAutoListen);
        Assert.Contains("الله يعافيك", thanks.SpokenReplyAr);
        Assert.Single(thanks.Cars);
    }

    [Fact]
    public async Task SqliteRepository_Seeds_21_Cars_With_Photos_And_Persists_Published_Showroom_Car()
    {
        string tempDb = Path.Combine(Path.GetTempPath(), $"sayarty-test-{Guid.NewGuid():N}.db");
        try
        {
            var repo1 = new SqliteCarCatalogRepository(tempDb, _cleanliness, _fairPrice);
            var initial = await repo1.GetAllAsync();
            Assert.Equal(21, initial.Count);
            Assert.All(initial, c => Assert.NotEmpty(c.PhotoUrls));

            var dealerCar = new Sayarty.Domain.Entities.CarListing
            {
                Id = "IQ-CAR-TEST-999",
                MakeKey = "hyundai", MakeAr = "هيونداي", MakeEn = "Hyundai",
                ModelKey = "santafe", ModelAr = "سانتافي", ModelEn = "Santa Fe",
                Year = 2022, ColorKey = "grey", ColorAr = "رمادي", ColorEn = "Grey",
                BodyType = BodyType.Suv, PriceUsd = 32000, IsNegotiable = true, AcceptsTradeIn = false,
                ImportSpec = ImportSpec.Gcc, PlateCityKey = "baghdad", PlateAr = "رقم بغداد", PlateEn = "Baghdad Plate",
                MileageKm = 35000, EngineAr = "4 سلندر", EngineEn = "4-Cyl",
                PaintStatus = PaintStatus.ZeroPaint,
                ConditionSummaryAr = "بدون صبغ", ConditionSummaryEn = "Zero Paint",
                Showroom = new Sayarty.Domain.Entities.ShowroomInfo("sh-az", "معرض أبو زينب — بغداد", "Abu Zainab", "بغداد", "Baghdad", "المنصور", "Al-Mansour", "+9647701234567", true, 0.95),
                PhotoUrls = ["/cars/santafe-grey.jpg"]
            };
            dealerCar.ApplyValuation(96, 33000, DealBadge.FairPrice);
            await repo1.AddAsync(dealerCar);

            // Simulate full server restart by opening a fresh repository on the same SQLite file
            var repo2 = new SqliteCarCatalogRepository(tempDb, _cleanliness, _fairPrice);
            var reloaded = await repo2.GetByIdAsync("IQ-CAR-TEST-999");
            Assert.NotNull(reloaded);
            Assert.Equal(32000, reloaded.PriceUsd);
            Assert.Equal("/cars/santafe-grey.jpg", reloaded.PhotoUrls[0]);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (File.Exists(tempDb)) File.Delete(tempDb);
        }
    }

    private sealed class StubVoiceProvider(string fakeTranscript) : IMultimodalVoiceProvider
    {
        public bool IsConfigured => true;
        public Task<string> TranscribeIraqiAudioAsync(string audioBase64, string mimeType, CancellationToken ct = default)
            => Task.FromResult(fakeTranscript);
    }

    private sealed class StubVoiceSynthesizer : IIraqiVoiceSynthesizer
    {
        public bool IsConfigured => false;
        public Task<SynthesizedAudio?> SynthesizeIraqiAudioAsync(string iraqiText, CancellationToken ct = default)
            => Task.FromResult<SynthesizedAudio?>(null);
    }

    private sealed class StubConversationBrain : IIraqiConversationBrain
    {
        public bool IsConfigured => false;
        public Task<BrainDecision?> UnderstandTurnAsync(
            string? userTranscriptAr,
            bool isFollowUp,
            ParsedIraqiQuery? activeQuery,
            IReadOnlyList<ConversationHistoryTurn> recentHistory,
            IReadOnlyList<RankedCarDto> currentCars,
            IReadOnlyList<Domain.Entities.CarListing> catalog,
            string? audioBase64 = null,
            string? audioMimeType = null,
            CancellationToken ct = default)
            => Task.FromResult<BrainDecision?>(null);
    }
}
