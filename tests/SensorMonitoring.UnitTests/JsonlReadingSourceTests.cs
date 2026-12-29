using SensorMonitoring.Infrastructure.Sources;

public class JsonlReadingSourceTests
{
    [Fact]
    public async Task Reads_valid_json_line()
    {
        const string json =
            """{"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:00Z","value":70.5,"seq":1}""";

        using var file = new TemporaryFile(json);
        var source = new JsonlReadingSource(file.Path);

        var line = Assert.Single(await ReadAllAsync(source));

        Assert.Equal(1, line.Number);
        Assert.Null(line.Error);

        Assert.NotNull(line.Reading);
        Assert.Equal("PUMP-01", line.Reading.DeviceId);
        Assert.Equal("temperature", line.Reading.Metric);
        Assert.Equal("2025-06-01T08:00:00Z", line.Reading.Ts);
        Assert.Equal(70.5, line.Reading.Value);
        Assert.Equal(1, line.Reading.Seq);
    }

    [Fact]
    public async Task Preserves_line_numbers_when_a_line_is_invalid()
    {
        const string content =
            """
            {"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:00Z","value":70,"seq":1}
            { invalid json }
            {"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:02Z","value":72,"seq":2}
            """;

        using var file = new TemporaryFile(content);
        var source = new JsonlReadingSource(file.Path);

        var lines = await ReadAllAsync(source);

        Assert.Equal(3, lines.Count);

        Assert.Equal(1, lines[0].Number);
        Assert.NotNull(lines[0].Reading);
        Assert.Null(lines[0].Error);

        Assert.Equal(2, lines[1].Number);
        Assert.Null(lines[1].Reading);
        Assert.NotNull(lines[1].Error);

        Assert.Equal(3, lines[2].Number);
        Assert.NotNull(lines[2].Reading);
        Assert.Null(lines[2].Error);
    }

    [Fact]
    public async Task Returns_error_when_json_root_is_not_an_object()
    {
        using var file = new TemporaryFile("""[1, 2, 3]""");
        var source = new JsonlReadingSource(file.Path);

        var line = Assert.Single(await ReadAllAsync(source));

        Assert.Equal(1, line.Number);
        Assert.Null(line.Reading);
        Assert.Equal("line is not a JSON object", line.Error);
    }

    [Fact]
    public async Task Returns_error_when_field_has_wrong_type()
    {
        const string json =
            """{"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:00Z","value":"invalid","seq":1}""";

        using var file = new TemporaryFile(json);
        var source = new JsonlReadingSource(file.Path);

        var line = Assert.Single(await ReadAllAsync(source));

        Assert.Equal(1, line.Number);
        Assert.Null(line.Reading);
        Assert.Equal("malformed JSON or wrong field type", line.Error);
    }

    [Fact]
    public async Task Treats_empty_line_as_invalid_json()
    {
        using var file = new TemporaryFile("");
        var source = new JsonlReadingSource(file.Path);

        var lines = await ReadAllAsync(source);

        Assert.Empty(lines);
    }

    [Fact]
    public async Task Throws_when_operation_is_cancelled()
    {
        using var file = new TemporaryFile(
            """{"deviceId":"PUMP-01","metric":"temperature","ts":"2025-06-01T08:00:00Z","value":70,"seq":1}""");

        var source = new JsonlReadingSource(file.Path);
        using var cts = new CancellationTokenSource();

        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () =>
            {
                await foreach (var _ in source.ReadAsync(cts.Token))
                {
                }
            });
    }

    private static async Task<List<SensorMonitoring.Application.Ingestion.SourceLine>>
        ReadAllAsync(JsonlReadingSource source)
    {
        var lines = new List<SensorMonitoring.Application.Ingestion.SourceLine>();

        await foreach (var line in source.ReadAsync())
            lines.Add(line);

        return lines;
    }

    private sealed class TemporaryFile : IDisposable
    {
        public string Path { get; } = System.IO.Path.GetTempFileName();

        public TemporaryFile(string content)
        {
            File.WriteAllText(Path, content);
        }

        public void Dispose()
        {
            File.Delete(Path);
        }
    }
}
