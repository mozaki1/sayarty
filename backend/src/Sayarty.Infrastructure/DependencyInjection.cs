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

        // Ontology & Persistence adapters (swappable to PostgreSQL/pgvector & Redis in production)
        services.AddSingleton<IIraqiOntologyProvider, DefaultIraqiAutomotiveOntologyProvider>();
        services.AddSingleton<ICarCatalogRepository, InMemoryCarCatalogRepository>();
        services.AddSingleton<IVoiceSessionStore, InMemoryVoiceSessionStore>();
        services.AddSingleton<IFlywheelLogger, InMemoryFlywheelLogger>();

        // Server-side Audio AI adapters (STT + Iraqi Neural TTS)
        services.AddSingleton<IMultimodalVoiceProvider>(sp =>
        {
            var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
            var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];
            var model = configuration["VoiceAi:Model"] ?? "gemini-flash-latest";
            return new GeminiVoiceProvider(httpClient, apiKey, model);
        });

        services.AddSingleton<IIraqiConversationBrain>(sp =>
        {
            var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
            var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];
            var model = configuration["VoiceAi:BrainModel"] ?? configuration["VoiceAi:Model"] ?? "gemini-flash-latest";
            return new GeminiIraqiBrain(httpClient, apiKey, model);
        });

        services.AddSingleton<IIraqiVoiceSynthesizer>(sp =>
        {
            var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
            var geminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];

            // Prefer Gemini Baghdadi Iraqi TTS when GEMINI_API_KEY is present (natural colloquial street accent!)
            if (!string.IsNullOrWhiteSpace(geminiKey))
            {
                var ttsModel = configuration["VoiceAi:TtsModel"] ?? "gemini-3.8-flash-tts";
                var ttsVoice = configuration["VoiceAi:GeminiVoiceName"] ?? "Charon";
                return new GeminiIraqiTtsProvider(httpClient, geminiKey, ttsModel, ttsVoice);
            }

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
