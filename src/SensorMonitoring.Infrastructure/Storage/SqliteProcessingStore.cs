
using Microsoft.Data.Sqlite;
using SensorMonitoring.Application.Aggregation;
using SensorMonitoring.Application.Storage;
using SensorMonitoring.Domain.Readings;
using SensorMonitoring.Domain.Rules;

namespace SensorMonitoring.Infrastructure.Storage;

public sealed class SqliteProcessingStore(string connectionString)
    : IProcessingStore, IAcceptableReadingQuery
{
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS Readings(
            DeviceId TEXT NOT NULL,
            Metric TEXT NOT NULL,
            Ts INTEGER NOT NULL,
            Seq INTEGER NOT NULL,
            Value REAL NOT NULL,
            IsAcceptable INTEGER NOT NULL,
            PRIMARY KEY(DeviceId, Metric, Ts, Seq));

        CREATE TABLE IF NOT EXISTS Violations(
            DeviceId TEXT NOT NULL,
            Metric TEXT NOT NULL,
            Ts INTEGER NOT NULL,
            Seq INTEGER NOT NULL,
            RuleId TEXT NOT NULL,
            Reason TEXT NOT NULL,
            PRIMARY KEY(DeviceId, Metric, Ts, Seq, RuleId));

        CREATE TABLE IF NOT EXISTS Alerts(
            RuleId TEXT NOT NULL,
            DeviceId TEXT NOT NULL,
            Metric TEXT NOT NULL,
            StartTs INTEGER NOT NULL,
            EndTs INTEGER NOT NULL,
            Peak REAL NOT NULL,
            PRIMARY KEY(RuleId, DeviceId, Metric, StartTs));
        """;

    public async Task<ReadingSelection> SelectNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(readings);

        await using var db = new SqliteConnection(connectionString);
        await db.OpenAsync(ct);
        await EnsureSchemaAsync(db, ct);

        var newReadings = new List<SensorReading>();
        int duplicates = 0, conflictingDuplicates = 0;

        await using var tx = db.BeginTransaction();

        foreach (var reading in readings)
        {
            await using var command = db.CreateCommand();
            command.Transaction = tx;
            command.CommandText = """
                SELECT Value FROM Readings
                WHERE DeviceId = $device
                  AND Metric = $metric
                  AND Ts = $ts
                  AND Seq = $seq;
                """;

            AddReadingKeyParameters(command, reading);

            var existingValue = await command.ExecuteScalarAsync(ct);

            if (existingValue is null)
            {
                newReadings.Add(reading);
                continue;
            }

            var storedValue = Convert.ToDouble(existingValue);

            if (storedValue == reading.Value)
                duplicates++;
            else
                conflictingDuplicates++;
        }

        await tx.CommitAsync(ct);

        return new(newReadings, duplicates, conflictingDuplicates);
    }

    public async Task<SaveResult> SaveAsync(
        IReadOnlyList<Classification> results,
        IReadOnlyList<Alert> alerts,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(alerts);

        await using var db = new SqliteConnection(connectionString);
        await db.OpenAsync(ct);
        await EnsureSchemaAsync(db, ct);

        await using var tx = db.BeginTransaction();

        int readings = 0;
        int duplicates = 0;
        int conflictingDuplicates = 0;
        int violations = 0;
        int newAlerts = 0;

        foreach (var classification in results)
        {
            var reading = classification.Reading;

            var inserted = await InsertAsync(db, tx, """
                INSERT INTO Readings
                    (DeviceId, Metric, Ts, Seq, Value, IsAcceptable)
                VALUES
                    ($device, $metric, $ts, $seq, $value, $acceptable)
                ON CONFLICT(DeviceId, Metric, Ts, Seq) DO NOTHING;
                """, ct,
                ("$device", reading.DeviceId),
                ("$metric", reading.Metric),
                ("$ts", reading.Timestamp.UtcTicks),
                ("$seq", reading.Seq),
                ("$value", reading.Value),
                ("$acceptable", classification.IsAcceptable ? 1 : 0));

            if (inserted == 0)
            {
                var existingValue = await GetStoredValueAsync(
                    db, tx, reading, ct);

                if (existingValue == reading.Value)
                    duplicates++;
                else
                    conflictingDuplicates++;

                continue;
            }

            readings++;

            foreach (var violation in classification.Violations)
            {
                violations += await InsertAsync(db, tx, """
                    INSERT INTO Violations
                        (DeviceId, Metric, Ts, Seq, RuleId, Reason)
                    VALUES
                        ($device, $metric, $ts, $seq, $ruleId, $reason)
                    ON CONFLICT(DeviceId, Metric, Ts, Seq, RuleId) DO NOTHING;
                    """, ct,
                    ("$device", reading.DeviceId),
                    ("$metric", reading.Metric),
                    ("$ts", reading.Timestamp.UtcTicks),
                    ("$seq", reading.Seq),
                    ("$ruleId", violation.RuleId),
                    ("$reason", violation.Reason));
            }
        }

        foreach (var alert in alerts)
        {
            newAlerts += await InsertAsync(db, tx, """
                INSERT INTO Alerts
                    (RuleId, DeviceId, Metric, StartTs, EndTs, Peak)
                VALUES
                    ($ruleId, $device, $metric, $start, $end, $peak)
                ON CONFLICT(RuleId, DeviceId, Metric, StartTs) DO NOTHING;
                """, ct,
                ("$ruleId", alert.RuleId),
                ("$device", alert.DeviceId),
                ("$metric", alert.Metric),
                ("$start", alert.StartTs.UtcTicks),
                ("$end", alert.EndTs.UtcTicks),
                ("$peak", alert.Peak));
        }

        await tx.CommitAsync(ct);

        return new(
            readings,
            duplicates,
            conflictingDuplicates,
            violations,
            newAlerts);
    }

    public async Task<IReadOnlyList<DataPoint>> GetAsync(
        string deviceId,
        string metric,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default)
    {
        await using var db = new SqliteConnection(connectionString);
        await db.OpenAsync(ct);

        await using var command = db.CreateCommand();
        command.CommandText = """
            SELECT Ts, Value FROM Readings
            WHERE DeviceId = $device
              AND Metric = $metric
              AND Ts >= $from
              AND Ts < $to
              AND IsAcceptable = 1
            ORDER BY Ts;
            """;

        command.Parameters.AddWithValue("$device", deviceId);
        command.Parameters.AddWithValue("$metric", metric);
        command.Parameters.AddWithValue("$from", from.UtcTicks);
        command.Parameters.AddWithValue("$to", to.UtcTicks);

        var points = new List<DataPoint>();

        await using var reader = await command.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            points.Add(new(
                new DateTimeOffset(reader.GetInt64(0), TimeSpan.Zero),
                reader.GetDouble(1)));
        }

        return points;
    }

    private static async Task EnsureSchemaAsync(
        SqliteConnection db,
        CancellationToken ct)
    {
        await using var command = db.CreateCommand();
        command.CommandText = Schema;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static void AddReadingKeyParameters(
        SqliteCommand command,
        SensorReading reading)
    {
        command.Parameters.AddWithValue("$device", reading.DeviceId);
        command.Parameters.AddWithValue("$metric", reading.Metric);
        command.Parameters.AddWithValue("$ts", reading.Timestamp.UtcTicks);
        command.Parameters.AddWithValue("$seq", reading.Seq);
    }

    private static async Task<double> GetStoredValueAsync(
        SqliteConnection db,
        SqliteTransaction tx,
        SensorReading reading,
        CancellationToken ct)
    {
        await using var command = db.CreateCommand();
        command.Transaction = tx;
        command.CommandText = """
            SELECT Value FROM Readings
            WHERE DeviceId = $device
              AND Metric = $metric
              AND Ts = $ts
              AND Seq = $seq;
            """;

        AddReadingKeyParameters(command, reading);

        var value = await command.ExecuteScalarAsync(ct);

        if (value is null)
            throw new InvalidOperationException(
                "Reading conflict detected, but the stored Reading was not found.");

        return Convert.ToDouble(value);
    }

    private static async Task<int> InsertAsync(
        SqliteConnection db,
        SqliteTransaction tx,
        string sql,
        CancellationToken ct,
        params (string Name, object Value)[] parameters)
    {
        await using var command = db.CreateCommand();
        command.Transaction = tx;
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);

        return await command.ExecuteNonQueryAsync(ct);
    }
}
