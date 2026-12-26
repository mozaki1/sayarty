using Sayarty.Application.Abstractions;
using Sayarty.Application.Contracts;
using Sayarty.Domain.Entities;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Application.UseCases;

/// <summary>
/// Focused Use Case (SRP + ISP + DIP): Car catalog browsing, detail lookup & buyer contact tracking.
/// </summary>
public sealed class CarCatalogQueryUseCase(
    ICarCatalogRepository catalogRepository,
    ISayartyRanker ranker,
    IFlywheelLogger flywheelLogger) : ICarCatalogQueryUseCase
{
    public async Task<List<RankedCarDto>> GetAllAsync(CancellationToken ct = default)
    {
        var cars = await catalogRepository.GetAllAsync(ct);
        var now = DateTimeOffset.UtcNow;
        var emptyQuery = new ParsedIraqiQuery();

        return cars
            .Select(c => ranker.MapToDto(c, ranker.ComputeScore(c, emptyQuery, now)))
            .OrderByDescending(c => c.SayartyScore)
            .ToList();
    }

    public async Task<RankedCarDto?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        var car = await catalogRepository.GetByIdAsync(id, ct);
        if (car is null) return null;
        return ranker.MapToDto(car, ranker.ComputeScore(car, new ParsedIraqiQuery(), DateTimeOffset.UtcNow));
    }

    public Task RecordContactEventAsync(string listingId, ContactEventRequest request, CancellationToken ct = default)
    {
        return flywheelLogger.RecordAsync(new FlywheelLogEntry(
            Id: $"FLW-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}",
            TimestampUtc: DateTimeOffset.UtcNow,
            EventType: "contact_" + request.Channel.ToLowerInvariant(),
            SessionId: request.SessionId,
            TranscriptAr: null,
            ResultCount: 1,
            RelaxedApplied: false,
            ListingId: listingId,
            Notes: $"Buyer engaged via {request.Channel}"), ct);
    }
}

/// <summary>
/// Focused Use Case (SRP + ISP): Read-only access to Private Data Flywheel logs.
/// </summary>
public sealed class FlywheelQueryUseCase(IFlywheelLogger flywheelLogger) : IFlywheelQueryUseCase
{
    public Task<IReadOnlyList<FlywheelLogEntry>> GetRecentLogsAsync(int take = 50, CancellationToken ct = default) =>
        flywheelLogger.GetRecentAsync(take, ct);
}
