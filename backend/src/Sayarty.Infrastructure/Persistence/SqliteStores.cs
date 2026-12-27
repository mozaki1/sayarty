using System.Text.Json;
using Microsoft.Data.Sqlite;
using Sayarty.Application.Abstractions;
using Sayarty.Domain.Entities;
using Sayarty.Domain.Enums;
using Sayarty.Domain.Services;

namespace Sayarty.Infrastructure.Persistence;

/// <summary>
/// Persistent SQLite storage adapters (Clean Architecture DIP: swap to PostgreSQL/Npgsql in DependencyInjection.cs with zero Domain/Application edits!).
/// Preserves published Baghdad showroom cars & Iraqi Data Flywheel logs permanently across server restarts.
/// </summary>
public sealed class SqliteCarCatalogRepository : ICarCatalogRepository
{
    private readonly string _connectionString;
    private readonly object _lock = new();

    private sealed record StoredCarListing(
        string Id,
        string MakeKey,
        string MakeAr,
        string MakeEn,
        string ModelKey,
        string ModelAr,
        string ModelEn,
        string? Trim,
        int Year,
        string ColorKey,
        string ColorAr,
        string ColorEn,
        BodyType BodyType,
        int PriceUsd,
        bool IsNegotiable,
        bool AcceptsTradeIn,
        ImportSpec ImportSpec,
        string PlateCityKey,
        string PlateAr,
        string PlateEn,
        bool IsManifestOnly,
        int MileageKm,
        string EngineAr,
        string EngineEn,
        bool IsHybrid,
        bool IsFuelEfficient,
        bool IsFamilyFriendly,
        PaintStatus PaintStatus,
        int RepaintedPanels,
        bool ChassisClean,
        bool AirbagsIntact,
        bool FloodFree,
        string ConditionSummaryAr,
        string ConditionSummaryEn,
        ShowroomInfo Showroom,
        DateTimeOffset ListedAtUtc,
        string[] PhotoUrls,
        int CleanlinessScore,
        int EstimatedFairPriceUsd,
        DealBadge DealBadge);

    public SqliteCarCatalogRepository(
        string dbPath,
        ICleanlinessScorer cleanlinessScorer,
        IFairPriceEngine fairPriceEngine)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        _connectionString = $"Data Source={dbPath};Cache=Shared";

        EnsureSchemaAndSeed(cleanlinessScorer, fairPriceEngine);
    }

    private void EnsureSchemaAndSeed(ICleanlinessScorer cleanlinessScorer, IFairPriceEngine fairPriceEngine)
    {
        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = """
                    CREATE TABLE IF NOT EXISTS car_listings (
                        id TEXT PRIMARY KEY,
                        make_key TEXT NOT NULL,
                        model_key TEXT NOT NULL,
                        year INTEGER NOT NULL,
                        price_usd INTEGER NOT NULL,
                        listed_at_utc TEXT NOT NULL,
                        payload_json TEXT NOT NULL
                    );
                    """;
                cmd.ExecuteNonQuery();
            }

            using var countCmd = conn.CreateCommand();
            countCmd.CommandText = "SELECT COUNT(*) FROM car_listings;";
            long count = (long)(countCmd.ExecuteScalar() ?? 0L);

            if (count == 0)
            {
                var seed = IraqiSeedCatalog.CreateScoredSeed(cleanlinessScorer, fairPriceEngine);
                using var tx = conn.BeginTransaction();
                foreach (var car in seed)
                {
                    InsertRow(conn, tx, car);
                }
                tx.Commit();
            }
        }
    }

    public Task<IReadOnlyList<CarListing>> GetAllAsync(CancellationToken ct = default)
    {
        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT payload_json FROM car_listings ORDER BY listed_at_utc DESC;";

            var results = new List<CarListing>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dto = JsonSerializer.Deserialize<StoredCarListing>(reader.GetString(0));
                if (dto is not null) results.Add(ToDomain(dto));
            }
            return Task.FromResult<IReadOnlyList<CarListing>>(results);
        }
    }

    public Task<CarListing?> GetByIdAsync(string id, CancellationToken ct = default)
    {
        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT payload_json FROM car_listings WHERE LOWER(id) = LOWER($id) LIMIT 1;";
            cmd.Parameters.AddWithValue("$id", id);

            var json = cmd.ExecuteScalar() as string;
            if (string.IsNullOrWhiteSpace(json)) return Task.FromResult<CarListing?>(null);

            var dto = JsonSerializer.Deserialize<StoredCarListing>(json);
            return Task.FromResult(dto is null ? null : ToDomain(dto));
        }
    }

    public Task AddAsync(CarListing listing, CancellationToken ct = default)
    {
        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var tx = conn.BeginTransaction();
            InsertRow(conn, tx, listing);
            tx.Commit();
            return Task.CompletedTask;
        }
    }

    private static void InsertRow(SqliteConnection conn, SqliteTransaction tx, CarListing c)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = """
            INSERT OR REPLACE INTO car_listings (id, make_key, model_key, year, price_usd, listed_at_utc, payload_json)
            VALUES ($id, $make, $model, $year, $price, $listed, $json);
            """;
        cmd.Parameters.AddWithValue("$id", c.Id);
        cmd.Parameters.AddWithValue("$make", c.MakeKey);
        cmd.Parameters.AddWithValue("$model", c.ModelKey);
        cmd.Parameters.AddWithValue("$year", c.Year);
        cmd.Parameters.AddWithValue("$price", c.PriceUsd);
        cmd.Parameters.AddWithValue("$listed", c.ListedAtUtc.UtcDateTime.ToString("O"));
        cmd.Parameters.AddWithValue("$json", JsonSerializer.Serialize(FromDomain(c)));
        cmd.ExecuteNonQuery();
    }

    private static StoredCarListing FromDomain(CarListing c) => new(
        c.Id, c.MakeKey, c.MakeAr, c.MakeEn, c.ModelKey, c.ModelAr, c.ModelEn, c.Trim,
        c.Year, c.ColorKey, c.ColorAr, c.ColorEn, c.BodyType, c.PriceUsd, c.IsNegotiable,
        c.AcceptsTradeIn, c.ImportSpec, c.PlateCityKey, c.PlateAr, c.PlateEn, c.IsManifestOnly,
        c.MileageKm, c.EngineAr, c.EngineEn, c.IsHybrid, c.IsFuelEfficient, c.IsFamilyFriendly,
        c.PaintStatus, c.RepaintedPanels, c.ChassisClean, c.AirbagsIntact, c.FloodFree,
        c.ConditionSummaryAr, c.ConditionSummaryEn, c.Showroom, c.ListedAtUtc, c.PhotoUrls,
        c.CleanlinessScore, c.EstimatedFairPriceUsd, c.DealBadge);

    private static CarListing ToDomain(StoredCarListing s)
    {
        var photos = s.PhotoUrls is { Length: > 0 }
            ? s.PhotoUrls
            : [IraqiSeedCatalog.ResolveShowroomPhoto(s.ModelKey, s.ColorKey, s.BodyType)];

        var car = new CarListing
        {
            Id = s.Id, MakeKey = s.MakeKey, MakeAr = s.MakeAr, MakeEn = s.MakeEn,
            ModelKey = s.ModelKey, ModelAr = s.ModelAr, ModelEn = s.ModelEn, Trim = s.Trim,
            Year = s.Year, ColorKey = s.ColorKey, ColorAr = s.ColorAr, ColorEn = s.ColorEn,
            BodyType = s.BodyType, PriceUsd = s.PriceUsd, IsNegotiable = s.IsNegotiable,
            AcceptsTradeIn = s.AcceptsTradeIn, ImportSpec = s.ImportSpec,
            PlateCityKey = s.PlateCityKey, PlateAr = s.PlateAr, PlateEn = s.PlateEn,
            IsManifestOnly = s.IsManifestOnly, MileageKm = s.MileageKm,
            EngineAr = s.EngineAr, EngineEn = s.EngineEn, IsHybrid = s.IsHybrid,
            IsFuelEfficient = s.IsFuelEfficient, IsFamilyFriendly = s.IsFamilyFriendly,
            PaintStatus = s.PaintStatus, RepaintedPanels = s.RepaintedPanels,
            ChassisClean = s.ChassisClean, AirbagsIntact = s.AirbagsIntact, FloodFree = s.FloodFree,
            ConditionSummaryAr = s.ConditionSummaryAr, ConditionSummaryEn = s.ConditionSummaryEn,
            Showroom = s.Showroom, ListedAtUtc = s.ListedAtUtc, PhotoUrls = photos
        };
        car.ApplyValuation(s.CleanlinessScore, s.EstimatedFairPriceUsd, s.DealBadge);
        return car;
    }
}

/// <summary>
/// Persistent SQLite Private Iraqi Data Flywheel log adapter.
/// </summary>
public sealed class SqliteFlywheelLogger : IFlywheelLogger
{
    private readonly string _connectionString;
    private readonly object _lock = new();

    public SqliteFlywheelLogger(string dbPath)
    {
        var dir = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        _connectionString = $"Data Source={dbPath};Cache=Shared";

        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS flywheel_logs (
                    id TEXT PRIMARY KEY,
                    timestamp_utc TEXT NOT NULL,
                    event_type TEXT NOT NULL,
                    session_id TEXT,
                    transcript_ar TEXT,
                    result_count INTEGER NOT NULL,
                    relaxed_applied INTEGER NOT NULL,
                    listing_id TEXT,
                    notes TEXT
                );
                """;
            cmd.ExecuteNonQuery();
        }
    }

    public Task RecordAsync(FlywheelLogEntry entry, CancellationToken ct = default)
    {
        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT OR REPLACE INTO flywheel_logs
                    (id, timestamp_utc, event_type, session_id, transcript_ar, result_count, relaxed_applied, listing_id, notes)
                VALUES
                    ($id, $ts, $ev, $sid, $tr, $cnt, $rel, $lid, $notes);
                """;
            cmd.Parameters.AddWithValue("$id", entry.Id);
            cmd.Parameters.AddWithValue("$ts", entry.TimestampUtc.UtcDateTime.ToString("O"));
            cmd.Parameters.AddWithValue("$ev", entry.EventType);
            cmd.Parameters.AddWithValue("$sid", (object?)entry.SessionId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$tr", (object?)entry.TranscriptAr ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$cnt", entry.ResultCount);
            cmd.Parameters.AddWithValue("$rel", entry.RelaxedApplied ? 1 : 0);
            cmd.Parameters.AddWithValue("$lid", (object?)entry.ListingId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$notes", (object?)entry.Notes ?? DBNull.Value);
            cmd.ExecuteNonQuery();
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<FlywheelLogEntry>> GetRecentAsync(int take = 50, CancellationToken ct = default)
    {
        lock (_lock)
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT id, timestamp_utc, event_type, session_id, transcript_ar, result_count, relaxed_applied, listing_id, notes FROM flywheel_logs ORDER BY timestamp_utc DESC LIMIT $take;";
            cmd.Parameters.AddWithValue("$take", take);

            var list = new List<FlywheelLogEntry>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new FlywheelLogEntry(
                    Id: r.GetString(0),
                    TimestampUtc: DateTimeOffset.Parse(r.GetString(1)),
                    EventType: r.GetString(2),
                    SessionId: r.IsDBNull(3) ? null : r.GetString(3),
                    TranscriptAr: r.IsDBNull(4) ? null : r.GetString(4),
                    ResultCount: r.GetInt32(5),
                    RelaxedApplied: r.GetInt32(6) != 0,
                    ListingId: r.IsDBNull(7) ? null : r.GetString(7),
                    Notes: r.IsDBNull(8) ? null : r.GetString(8)));
            }
            return Task.FromResult<IReadOnlyList<FlywheelLogEntry>>(list);
        }
    }
}
