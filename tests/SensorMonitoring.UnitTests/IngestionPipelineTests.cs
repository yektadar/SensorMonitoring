using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging.Abstractions;
using SensorMonitoring.Application.Ingestion;
using SensorMonitoring.Application.Readings;
using SensorMonitoring.Domain.Readings;

public class IngestionPipelineTests
{
    [Fact]
    public async Task Keeps_first_reading_when_duplicated()
    {
        var pipeline = new IngestionPipeline(
            new ReadingValidator(new PhysicalRangePolicy(new Dictionary<string, MetricRange>())),
            NullLogger<IngestionPipeline>.Instance);

        var result = await pipeline.RunAsync(new FakeSource(70, 99));

        Assert.Equal(1, result.Duplicates);
        Assert.Equal(70, Assert.Single(result.Readings).Value);
    }

    private sealed class FakeSource(params double[] values) : IReadingSource
    {
        public async IAsyncEnumerable<SourceLine> ReadAsync(
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            await Task.CompletedTask;
            for (var i = 0; i < values.Length; i++)
                yield return new(i + 1,
                    new RawReading("PUMP-01", "temperature", "2025-06-01T08:00:00Z", values[i], 1),
                    null);
        }
    }
}
