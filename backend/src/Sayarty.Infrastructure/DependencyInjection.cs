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

        // Server-side Audio AI adapter
        services.AddSingleton<IMultimodalVoiceProvider>(sp =>
        {
            var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient();
            var apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                ?? configuration["VoiceAi:GeminiApiKey"];
            var model = configuration["VoiceAi:Model"] ?? "gemini-2.5-flash";
            return new GeminiVoiceProvider(httpClient, apiKey, model);
        });

        return services;
    }
}
