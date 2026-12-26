namespace Sayarty.Domain.Entities;

public sealed record FlywheelLogEntry(
    string Id,
    DateTimeOffset TimestampUtc,
    string EventType,
    string? SessionId,
    string? TranscriptAr,
    int ResultCount,
    bool RelaxedApplied,
    string? ListingId,
    string? Notes
);
