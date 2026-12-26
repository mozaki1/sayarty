using System.Collections.Concurrent;
using Sayarty.Application.Abstractions;
using Sayarty.Domain.Entities;
using Sayarty.Domain.Services;
using Sayarty.Domain.ValueObjects;

namespace Sayarty.Infrastructure.Persistence;

/// <summary>
/// Thread-safe In-Memory repository for MVP testing.
/// Swap to PostgresCarCatalogRepository in DependencyInjection.cs with zero Application/API edits!
/// </summary>
public sealed class InMemoryCarCatalogRepository(
    ICleanlinessScorer cleanlinessScorer,
    IFairPriceEngine fairPriceEngine) : ICarCatalogRepository
{
    private readonly object _lock = new();
    private readonly List<CarListing> _listings = IraqiSeedCatalog.CreateScoredSeed(cleanlinessScorer, fairPriceEngine);

    public Task<IReadOnlyList<CarListing>> GetAllAsync(CancellationToken ct = default)
    {
        lock (_lock)
        {
            return Task.FromResult<IReadOnlyList<CarListing>>([.. _listings]);
        }
    }

    public Task<CarListing?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        lock (_lock)
        {
            var found = _listings.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(found);
        }
    }

    public Task AddAsync(CarListing listing, CancellationToken ct = default)
    {
        lock (_lock)
        {
            _listings.Insert(0, listing);
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Thread-safe In-Memory voice session store. Swap cleanly to RedisVoiceSessionStore in production.
/// </summary>
public sealed class InMemoryVoiceSessionStore : IVoiceSessionStore
{
    private readonly ConcurrentDictionary<string, ParsedIraqiQuery> _sessions = new();

    public Task<ParsedIraqiQuery?> GetAsync(string sessionId, CancellationToken ct = default)
    {
        _sessions.TryGetValue(sessionId, out var query);
        return Task.FromResult(query);
    }

    public Task SaveAsync(string sessionId, ParsedIraqiQuery query, CancellationToken ct = default)
    {
        _sessions[sessionId] = query;
        return Task.CompletedTask;
    }
}

/// <summary>
/// Append-only Private Iraqi Data Flywheel log adapter. Swap cleanly to PostgreSQL/EventHub in production.
/// </summary>
public sealed class InMemoryFlywheelLogger : IFlywheelLogger
{
    private readonly ConcurrentQueue<FlywheelLogEntry> _entries = new();

    public Task RecordAsync(FlywheelLogEntry entry, CancellationToken ct = default)
    {
        _entries.Enqueue(entry);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<FlywheelLogEntry>> GetRecentAsync(int take = 50, CancellationToken ct = default)
    {
        IReadOnlyList<FlywheelLogEntry> recent = _entries.Reverse().Take(take).ToList();
        return Task.FromResult(recent);
    }
}
