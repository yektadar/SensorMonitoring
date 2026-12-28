using Microsoft.Extensions.Logging;
using SensorMonitoring.Application.Readings;
using SensorMonitoring.Domain.Readings;

namespace SensorMonitoring.Application.Ingestion;

public sealed record IngestionResult(
    int TotalLines, int Parsed, int Invalid, int Duplicates, int ConflictingDuplicates,
    IReadOnlyList<SensorReading> Readings);

public sealed class IngestionPipeline(
    ReadingValidator validator, ILogger<IngestionPipeline> logger)
{
    public async Task<IngestionResult> RunAsync(
        IReadingSource source, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        int total = 0, parsed = 0, invalid = 0, duplicates = 0, conflictingDuplicates = 0;
        var seen = new Dictionary<ReadingKey, double>();
        var accepted = new List<SensorReading>();

        await foreach (var line in source.ReadAsync(ct))
        {
            total++;
            if (line.Reading is null)
            {
                invalid++;
                logger.LogWarning("Line {Line} rejected: {Error}", line.Number, line.Error);
                continue;
            }

            parsed++;
            var result = validator.Validate(line.Reading);
            if (!result.IsValid)
            {
                invalid++;
                logger.LogWarning("Line {Line} rejected: {Error}", line.Number, result.Error);
                continue;
            }

            var reading = result.Reading;
            if (!seen.TryAdd(reading.Key, reading.Value))
            {
                duplicates++;
                if (seen[reading.Key] != reading.Value)
                {
                    conflictingDuplicates++;
                    logger.LogWarning("Line {Line}: conflicting duplicate ignored", line.Number);
                }
                continue;
            }

            accepted.Add(reading);
        }

        return new(total, parsed, invalid, duplicates, conflictingDuplicates, accepted);
    }
}
