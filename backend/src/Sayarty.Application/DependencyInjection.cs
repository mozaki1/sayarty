using Microsoft.Extensions.DependencyInjection;
using Sayarty.Application.Abstractions;
using Sayarty.Application.Algorithms;
using Sayarty.Application.Ontology;
using Sayarty.Application.Options;
using Sayarty.Application.UseCases;
using Sayarty.Domain.Services;

namespace Sayarty.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSayartyApplication(
        this IServiceCollection services,
        Action<RankingWeightsOptions>? configureWeights = null)
    {
        var weights = new RankingWeightsOptions();
        configureWeights?.Invoke(weights);
        services.AddSingleton(weights);

        // Domain services
        services.AddSingleton<ICleanlinessScorer, CleanlinessScorer>();
        services.AddSingleton<IFairPriceEngine, FairPriceEngine>();

        // Application algorithms & OCP relaxation strategies
        services.AddSingleton<IIraqiDialectParser, IraqiDialectParser>();
        services.AddSingleton<IRelaxationStrategy, BudgetRelaxationStrategy>();
        services.AddSingleton<IRelaxationStrategy, ColorAndYearRelaxationStrategy>();
        services.AddSingleton<IRelaxationStrategy, PlateGovernorateRelaxationStrategy>();
        services.AddSingleton<ISayartyRanker, SayartyRanker>();
        services.AddSingleton<IIraqiReplyComposer, IraqiReplyComposer>();
        services.AddSingleton<IVoiceListingExtractor, VoiceListingExtractor>();

        // Segregated Application Use Cases (ISP)
        services.AddScoped<IVoiceSearchUseCase, VoiceSearchUseCase>();
        services.AddScoped<IVoiceListingUseCase, VoiceListingUseCase>();
        services.AddScoped<ICarCatalogQueryUseCase, CarCatalogQueryUseCase>();
        services.AddScoped<IFlywheelQueryUseCase, FlywheelQueryUseCase>();

        return services;
    }
}
