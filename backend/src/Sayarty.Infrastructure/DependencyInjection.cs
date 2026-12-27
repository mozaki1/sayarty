using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sayarty.Application.Abstractions;
using Sayarty.Infrastructure.Ontology;
using Sayarty.Infrastructure.Persistence;
using Sayarty.Infrastructure.VoiceAi;

namespace Sayarty.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSayartyInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpClient();
        services.AddHttpClient("GeminiApi", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        }).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            PooledConnectionIdleTimeout = TimeSpan.FromSeconds(45),
            PooledConnectionLifetime = TimeSpan.FromMinutes(2)
        });

        // Ontology & Persistent SQLite adapters (swappable to PostgreSQL/pgvector & Redis in production with 0 Application edits!)
        string dbPath = configuration["Persistence:SqlitePath"]
            ?? Path.Combine(AppContext.BaseDirectory, "data", "sayarty.db");

        services.AddSingleton<IIraqiOntologyProvider, DefaultIraqiAutomotiveOntologyProvider>();
        services.AddSingleton<ICarCatalogRepository>(sp => new SqliteCarCatalogRepository(
            dbPath,
            sp.GetRequiredService<Domain.Services.ICleanlinessScorer>(),
            sp.GetRequiredService<Domain.Services.IFairPriceEngine>()));
        services.AddSingleton<IVoiceSessionStore, InMemoryVoiceSessionStore>();
        services.AddSingleton<IFlywheelLogger>(_ => new SqliteFlywheelLogger(dbPath));

        // Server-side Audio AI adapters (STT + Iraqi Brain + Iraqi Neural TTS)
        // Always inject IHttpClientFactory (never a single long-lived HttpClient!) to avoid stale sockets after idle/sleep.
        services.AddSingleton<IMultimodalVoiceProvider>(sp =>
        {
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];
            var model = configuration["VoiceAi:Model"] ?? "gemini-flash-latest";
            return new GeminiVoiceProvider(factory, apiKey, model);
        });

        services.AddSingleton<IIraqiConversationBrain>(sp =>
        {
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];
            var model = configuration["VoiceAi:BrainModel"] ?? configuration["VoiceAi:Model"] ?? "gemini-flash-latest";
            return new GeminiIraqiBrain(factory, apiKey, model);
        });

        services.AddSingleton<IIraqiVoiceSynthesizer>(sp =>
        {
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            var geminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];

            // Prefer Gemini Baghdadi Iraqi TTS when GEMINI_API_KEY is present (natural colloquial street accent!)
            if (!string.IsNullOrWhiteSpace(geminiKey))
            {
                var ttsModel = configuration["VoiceAi:TtsModel"] ?? "gemini-3.8-flash-lite-tts";
                var ttsVoice = configuration["VoiceAi:GeminiVoiceName"] ?? "Charon";
                return new GeminiIraqiTtsProvider(factory, geminiKey, ttsModel, ttsVoice);
            }

            var httpClient = factory.CreateClient();
            var speechKey = Environment.GetEnvironmentVariable("AZURE_SPEECH_KEY")
                ?? configuration["VoiceAi:AzureSpeechKey"];
            var speechRegion = Environment.GetEnvironmentVariable("AZURE_SPEECH_REGION")
                ?? configuration["VoiceAi:AzureSpeechRegion"]
                ?? "uaenorth";
            var voiceName = configuration["VoiceAi:IraqiVoiceName"] ?? "ar-IQ-BasselNeural";
            return new AzureIraqiTtsProvider(httpClient, speechKey, speechRegion, voiceName);
        });

        return services;
    }
}
