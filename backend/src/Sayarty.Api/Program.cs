using Sayarty.Core.Algorithms;
using Sayarty.Core.Models;
using Sayarty.Core.Ontology;
using Sayarty.Core.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHttpClient();

// Allow React Native (Expo Go / APK) & Web previews to call the API cleanly
builder.Services.AddCors(options =>
{
    options.AddPolicy("SayartyMobile", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Register closed server-side proprietary algorithm services
builder.Services.AddSingleton<IraqiDialectParser>();
builder.Services.AddSingleton<CleanlinessScorer>();
builder.Services.AddSingleton<FairPriceEngine>();
builder.Services.AddSingleton<SayartyRanker>();
builder.Services.AddSingleton<VoiceListingExtractor>();

builder.Services.AddSingleton<IMultimodalVoiceProvider>(sp =>
{
    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
    // Strictly read from Server Environment / Azure Key Vault — NEVER exposed to clients!
    var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
        ?? builder.Configuration["VoiceAi:GeminiApiKey"];
    var model = builder.Configuration["VoiceAi:Model"] ?? "gemini-2.5-flash";
    return new GeminiVoiceProvider(httpClient, apiKey, model);
});

builder.Services.AddSingleton<SayartyEngineService>();

var app = builder.Build();

app.UseCors("SayartyMobile");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", () => Results.Ok(new
{
    service = "Sayarty Closed AI Engine (سيارتي)",
    status = "healthy",
    voiceAudioAiConfigured = !string.IsNullOrWhiteSpace(
        Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? builder.Configuration["VoiceAi:GeminiApiKey"]),
    timestampUtc = DateTimeOffset.UtcNow
}));

var v1 = app.MapGroup("/api/v1");

// 1. Iraqi Voice Search (accepts live audioBase64 OR transcriptText)
v1.MapPost("/voice/search", async (VoiceSearchRequest req, SayartyEngineService engine, CancellationToken ct) =>
{
    try
    {
        var result = await engine.SearchAsync(req, ct);
        return Results.Ok(result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(title: "Voice AI Configuration Required", detail: ex.Message, statusCode: 503);
    }
});

// 2. Multi-turn Iraqi Follow-Up ("ماكو أرخص شوية؟", "أكو بيها مجال؟", "بس لون أبيض")
v1.MapPost("/voice/refine", async (VoiceSearchRequest req, SayartyEngineService engine, CancellationToken ct) =>
{
    try
    {
        var result = await engine.RefineAsync(req, ct);
        return Results.Ok(result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(title: "Voice AI Configuration Required", detail: ex.Message, statusCode: 503);
    }
});

// 3. 15-Second Voice-to-List Draft for Showrooms
v1.MapPost("/voice/listing-draft", async (VoiceListingDraftRequest req, SayartyEngineService engine, CancellationToken ct) =>
{
    try
    {
        var draft = await engine.CreateListingDraftAsync(req, ct);
        return Results.Ok(draft);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Problem(title: "Voice AI Configuration Required", detail: ex.Message, statusCode: 503);
    }
});

// 4. Listings Browse, Detail, Publish & Tracked Contact Events
v1.MapGet("/listings", (SayartyEngineService engine) => Results.Ok(engine.GetAllListings()));

v1.MapGet("/listings/{id}", (string id, SayartyEngineService engine) =>
{
    var car = engine.GetListingById(id);
    return car is null ? Results.NotFound() : Results.Ok(car);
});

v1.MapPost("/listings", (PublishListingRequest req, SayartyEngineService engine) =>
{
    var published = engine.PublishListing(req);
    return Results.Created($"/api/v1/listings/{published.Id}", published);
});

v1.MapPost("/listings/{id}/contact-event", (string id, ContactEventRequest req, SayartyEngineService engine) =>
{
    engine.RecordContactEvent(id, req);
    return Results.Ok(new { tracked = true, listingId = id, channel = req.Channel });
});

// 5. Private Data Flywheel inspection endpoint (for testing Abu Zainab's real Iraqi phrases!)
v1.MapGet("/flywheel/logs", (SayartyEngineService engine) => Results.Ok(engine.GetFlywheelLogs(50)));

app.Run();
