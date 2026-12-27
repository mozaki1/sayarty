using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.Abstractions;

// --- Ontology & Parsing (DIP + OCP) ---

public interface IIraqiOntologyProvider
{
    int DefaultIqdPerUsd { get; }
    IReadOnlyList<ModelDefinition> Models { get; }
    IReadOnlyList<ColorDefinition> Colors { get; }
    IReadOnlyList<PlateDefinition> Plates { get; }
    IReadOnlyDictionary<string, string[]> MakeAliases { get; }

    ModelDefinition? FindModel(string modelKey);
    ColorDefinition? FindColor(string? colorKey);
    PlateDefinition? FindPlate(string? plateKey);
}

public interface IIraqiDialectParser
{
    ParsedIraqiQuery Parse(string transcript);
    ParsedIraqiQuery MergeFollowUp(ParsedIraqiQuery previous, string followUpTranscript);
}

// --- Ranking, Relaxation & Reply Composition (SRP + OCP) ---

public sealed record RelaxationCandidate(
    ParsedIraqiQuery RelaxedQuery,
    string ReasonAr,
    string ReasonEn
);

/// <summary>
/// Open/Closed strategy for smart "ماكو ... بس أكو" constraint relaxation.
/// Add new relaxation rules by registering another IRelaxationStrategy in DI — zero edits to SayartyRanker!
/// </summary>
public interface IRelaxationStrategy
{
    int Priority { get; }
    RelaxationCandidate? TryRelax(ParsedIraqiQuery original);
}

public sealed record RankerOutcome(
    bool ExactMatch,
    string? RelaxedReasonAr,
    string? RelaxedReasonEn,
    List<RankedCarDto> Cars
);

public interface ISayartyRanker
{
    RankerOutcome Rank(IEnumerable<CarListing> catalog, ParsedIraqiQuery query, DateTimeOffset? nowUtc = null);
    double ComputeScore(CarListing car, ParsedIraqiQuery query, DateTimeOffset nowUtc);
    RankedCarDto MapToDto(CarListing car, double sayartyScore);
}

public sealed record ConversationHistoryTurn(string Role, string TextAr);

public sealed record BrainDecision(
    string Intent,
    bool ResetPreviousFilters,
    bool ShouldContinueListening,
    List<string>? MakeKeys,
    List<string>? ModelKeys,
    int? MinYear,
    int? MaxYear,
    string? ColorKey,
    string? BodyType,
    int? MinPriceUsd,
    int? MaxPriceUsd,
    string? ImportSpec,
    string? PlateCityKey,
    bool? RequireZeroPaint,
    bool? RequireFloodFree,
    bool? IsNegotiable,
    bool? AcceptsTradeIn,
    bool? PreferFamilyFriendly,
    bool? PreferFuelEfficient,
    bool? PreferPerformance,
    bool? PreferLoqta,
    bool? RefineCheaper,
    bool? RefineNewer,
    List<string>? HighlightCarIds,
    string? NaturalBaghdadiReplyAr,
    string? NaturalReplyEn,
    string? TranscriptAr = null
);

/// <summary>
/// Closed server-side Iraqi conversational understanding port (DIP).
/// Supports single-call multimodal Audio-In -> Iraqi JSON-Out (saves an entire LLM round-trip!).
/// </summary>
public interface IIraqiConversationBrain
{
    bool IsConfigured { get; }
    Task<BrainDecision?> UnderstandTurnAsync(
        string? userTranscriptAr,
        bool isFollowUp,
        ParsedIraqiQuery? activeQuery,
        IReadOnlyList<ConversationHistoryTurn> recentHistory,
        IReadOnlyList<RankedCarDto> currentCars,
        IReadOnlyList<CarListing> catalog,
        string? audioBase64 = null,
        string? audioMimeType = null,
        CancellationToken ct = default);
}

public interface IIraqiReplyComposer
{
    (List<string> ChipsAr, List<string> ChipsEn) BuildUnderstoodChips(ParsedIraqiQuery query);
    (string ReplyAr, string ReplyEn) ComposeSpokenReply(RankerOutcome outcome, ParsedIraqiQuery query, bool isFollowUp = false);
    (string ReplyAr, string ReplyEn)? TryAnswerFollowUpQuestion(string followUpTranscript, IReadOnlyList<RankedCarDto> currentCars);
    (string ReplyAr, string ReplyEn)? TryComposeSocialReply(string transcript);
}

public interface IVoiceListingExtractor
{
    VoiceListingDraftResponse ExtractDraft(string transcriptAr, string? showroomNameAr = null, string? dealerPhone = null);
}

// --- Infrastructure Ports (DIP: swappable to PostgreSQL, Redis, Gemini, Whisper, etc.) ---

public interface IMultimodalVoiceProvider
{
    bool IsConfigured { get; }
    Task<string> TranscribeIraqiAudioAsync(string audioBase64, string mimeType, CancellationToken ct = default);
}

public sealed record SynthesizedAudio(string Base64Data, string MimeType, string EngineLabel);

/// <summary>
/// Server-side Iraqi Neural TTS port (DIP).
/// Supports Gemini Native Iraqi Dialect TTS (preferred) or Azure Iraqi Neural TTS fallback.
/// </summary>
public interface IIraqiVoiceSynthesizer
{
    bool IsConfigured { get; }
    Task<SynthesizedAudio?> SynthesizeIraqiAudioAsync(string iraqiText, CancellationToken ct = default);
}

public interface ICarCatalogRepository
{
    Task<IReadOnlyList<CarListing>> GetAllAsync(CancellationToken ct = default);
    Task<CarListing?> GetByIdAsync(string id, CancellationToken ct = default);
    Task AddAsync(CarListing listing, CancellationToken ct = default);
}

public interface IVoiceSessionStore
{
    Task<ParsedIraqiQuery?> GetAsync(string sessionId, CancellationToken ct = default);
    Task SaveAsync(string sessionId, ParsedIraqiQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<ConversationHistoryTurn>> GetHistoryAsync(string sessionId, CancellationToken ct = default);
    Task AppendHistoryAsync(string sessionId, string userTextAr, string assistantTextAr, CancellationToken ct = default);
}

public interface IFlywheelLogger
{
    Task RecordAsync(FlywheelLogEntry entry, CancellationToken ct = default);
    Task<IReadOnlyList<FlywheelLogEntry>> GetRecentAsync(int take = 50, CancellationToken ct = default);
}

// --- Segregated Use-Case Ports for API Endpoints (ISP!) ---

public interface IVoiceSearchUseCase
{
    Task<VoiceSearchResponse> SearchAsync(VoiceSearchRequest request, CancellationToken ct = default);
    Task<VoiceSearchResponse> RefineAsync(VoiceSearchRequest request, CancellationToken ct = default);
}

public interface IVoiceListingUseCase
{
    Task<VoiceListingDraftResponse> CreateDraftAsync(VoiceListingDraftRequest request, CancellationToken ct = default);
    Task<RankedCarDto> PublishAsync(PublishListingRequest request, CancellationToken ct = default);
}

public interface ICarCatalogQueryUseCase
{
    Task<List<RankedCarDto>> GetAllAsync(CancellationToken ct = default);
    Task<RankedCarDto?> GetByIdAsync(string id, CancellationToken ct = default);
    Task RecordContactEventAsync(string listingId, ContactEventRequest request, CancellationToken ct = default);
}

public interface IFlywheelQueryUseCase
{
    Task<IReadOnlyList<FlywheelLogEntry>> GetRecentLogsAsync(int take = 50, CancellationToken ct = default);
}
