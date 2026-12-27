using Sayarty.Api.Endpoints;
using Sayarty.Application;
using Sayarty.Application.Abstractions;
using Sayarty.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("SayartyMobile", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Clean Architecture Composition Root (SOLID DI)
builder.Services.AddSayartyApplication();
builder.Services.AddSayartyInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseResponseCompression();
app.UseCors("SayartyMobile");
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // Immutable 1-year cache for car showroom images -> 0ms instant loads on repeat views!
        if (ctx.Context.Request.Path.StartsWithSegments("/cars", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapGet("/health", (IMultimodalVoiceProvider voiceProvider, IIraqiVoiceSynthesizer tts) => Results.Ok(new
{
    service = "Sayarty Closed AI Engine (سيارتي)",
    architecture = "Clean Architecture + SOLID (.NET 11)",
    status = "healthy",
    voiceAudioAiConfigured = voiceProvider.IsConfigured,
    iraqiNeuralTtsConfigured = tts.IsConfigured,
    timestampUtc = DateTimeOffset.UtcNow
}));

var v1 = app.MapGroup("/api/v1");
v1.MapVoiceEndpoints();
v1.MapListingEndpoints();
v1.MapFlywheelEndpoints();

app.Run();
