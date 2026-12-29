
using SensorMonitoring.Domain.Readings;
using SensorMonitoring.Domain.Rules;

namespace SensorMonitoring.Application.Storage;

public sealed record ReadingSelection(
    IReadOnlyList<SensorReading> NewReadings,
    int Duplicates,
    int ConflictingDuplicates);

public sealed record SaveResult(
    int Readings,
    int Duplicates,
    int ConflictingDuplicates,
    int Violations,
    int Alerts);

public interface IProcessingStore
{
    Task<ReadingSelection> SelectNewReadingsAsync(
        IReadOnlyList<SensorReading> readings,
        CancellationToken ct = default);

    Task<SaveResult> SaveAsync(
        IReadOnlyList<Classification> results,
        IReadOnlyList<Alert> alerts,
        CancellationToken ct = default);
}
