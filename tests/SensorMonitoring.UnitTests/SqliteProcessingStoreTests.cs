
using Microsoft.Data.Sqlite;
using SensorMonitoring.Domain.Readings;
using SensorMonitoring.Domain.Rules;
using SensorMonitoring.Infrastructure.Storage;

namespace SensorMonitoring.UnitTests;

public sealed class SqliteProcessingStoreTests : IDisposable
{
    private readonly string _databasePath;
    private readonly SqliteProcessingStore _store;

    public SqliteProcessingStoreTests()
    {
        _databasePath = Path.Combine(
            Path.GetTempPath(),
            $"{Guid.NewGuid():N}.db");

        _store = new SqliteProcessingStore(
                    $"Data Source={_databasePath};Pooling=False");
    }

    [Fact]
    public async Task SelectNewReadingsAsync_ShouldIdentifyDuplicatesAndConflicts()
    {
        var timestamp = DateTimeOffset.UtcNow;

        var original = new SensorReading(
            "device-1", "temperature", timestamp, 25, 1);

        var duplicate = original;

        var conflict = original with { Value = 30 };

        await _store.SaveAsync(
            [new Classification(original, [])], []);

        var result = await _store.SelectNewReadingsAsync(
            [original, duplicate, conflict]);

        Assert.Empty(result.NewReadings);
        Assert.Equal(2, result.Duplicates);
        Assert.Equal(1, result.ConflictingDuplicates);
    }

    [Fact]
    public async Task SaveAsync_ShouldPreserveFirstValue_WhenReadingKeyConflicts()
    {
        var timestamp = DateTimeOffset.UtcNow;

        var original = new SensorReading(
            "device-1", "temperature", timestamp, 25, 1);

        var conflict = original with { Value = 30 };

        var firstSave = await _store.SaveAsync(
            [new Classification(original, [])], []);

        var secondSave = await _store.SaveAsync(
            [new Classification(conflict, [])], []);

        Assert.Equal(1, firstSave.Readings);
        Assert.Equal(0, firstSave.ConflictingDuplicates);

        Assert.Equal(0, secondSave.Readings);
        Assert.Equal(1, secondSave.ConflictingDuplicates);

        var stored = await _store.GetAsync(
            "device-1",
            "temperature",
            DateTimeOffset.MinValue,
            DateTimeOffset.MaxValue);

        var reading = Assert.Single(stored);

        Assert.Equal(25, reading.Value);
    }

    [Fact]
    public async Task SaveAsync_ShouldNotInsertViolationsForDuplicateOrConflictingReadings()
    {
        var timestamp = DateTimeOffset.UtcNow;

        var original = new SensorReading(
            "device-1", "temperature", timestamp, 25, 1);

        var duplicate = original;

        var conflict = original with { Value = 30 };

        var violation = new Violation(
            "rule-1", "Temperature exceeded threshold");

        var firstSave = await _store.SaveAsync(
            [new Classification(original, [violation])], []);

        var duplicateSave = await _store.SaveAsync(
            [new Classification(duplicate, [violation])], []);

        var conflictSave = await _store.SaveAsync(
            [new Classification(conflict, [violation])], []);

        Assert.Equal(1, firstSave.Readings);
        Assert.Equal(1, firstSave.Violations);

        Assert.Equal(1, duplicateSave.Duplicates);
        Assert.Equal(0, duplicateSave.Violations);

        Assert.Equal(1, conflictSave.ConflictingDuplicates);
        Assert.Equal(0, conflictSave.Violations);
    }


    [Fact]
    public async Task SaveAsync_ConcurrentSameReading_ShouldInsertOnlyOnce()
    {
        var reading = new SensorReading(
            "device-1",
            "temperature",
            DateTimeOffset.UtcNow,
            25,
            1);

        var classification = new Classification(reading, []);

        var firstStore = new SqliteProcessingStore(
            $"Data Source={_databasePath};Pooling=False");

        var secondStore = new SqliteProcessingStore(
            $"Data Source={_databasePath};Pooling=False");

        var results = await Task.WhenAll(
            firstStore.SaveAsync([classification], []),
            secondStore.SaveAsync([classification], []));

        Assert.Equal(1, results.Sum(r => r.Readings));
        Assert.Equal(1, results.Sum(r => r.Duplicates));
        Assert.Equal(0, results.Sum(r => r.ConflictingDuplicates));
    }

    [Fact]
    public async Task SaveAsync_ShouldRollbackReading_WhenViolationInsertFails()
    {
        var connectionString =
            $"Data Source={_databasePath};Pooling=False";

        // Initialize database schema.
        await _store.SaveAsync([], []);

        // Force SQLite to reject every Violation insertion.
        await using (var db = new SqliteConnection(connectionString))
        {
            await db.OpenAsync();

            await using var command = db.CreateCommand();
            command.CommandText = """
            CREATE TRIGGER RejectViolation
            BEFORE INSERT ON Violations
            BEGIN
                SELECT RAISE(ABORT, 'Forced violation failure');
            END;
            """;

            await command.ExecuteNonQueryAsync();
        }

        var reading = new SensorReading(
            "device-1",
            "temperature",
            DateTimeOffset.UtcNow,
            25,
            1);

        var violation = new Violation(
            "rule-1",
            "Temperature exceeded threshold");

        var classification = new Classification(
            reading,
            [violation]);

        await Assert.ThrowsAsync<SqliteException>(
            () => _store.SaveAsync([classification], []));

        var selection = await _store.SelectNewReadingsAsync([reading]);

        Assert.Single(selection.NewReadings);
        Assert.Equal(0, selection.Duplicates);
    }

    public void Dispose()
    {
        SqliteConnectionCleanup();
    }

    private void SqliteConnectionCleanup()
    {
        if (File.Exists(_databasePath))
            File.Delete(_databasePath);
    }
}
