using SensorMonitoring.Application.Readings;

namespace SensorMonitoring.Application.Ingestion;

public sealed record SourceLine(int Number, RawReading? Reading, string? Error);

public interface IReadingSource
{
    IAsyncEnumerable<SourceLine> ReadAsync(CancellationToken ct = default);
}
