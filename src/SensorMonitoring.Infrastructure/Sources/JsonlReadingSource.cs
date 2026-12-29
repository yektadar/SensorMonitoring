using System.Runtime.CompilerServices;
using System.Text.Json;
using SensorMonitoring.Application.Ingestion;
using SensorMonitoring.Application.Readings;

namespace SensorMonitoring.Infrastructure.Sources;

public sealed class JsonlReadingSource(string path) : IReadingSource
{
    public async IAsyncEnumerable<SourceLine> ReadAsync(
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var number = 0;
        await foreach (var text in File.ReadLinesAsync(path, ct))
            yield return Parse(++number, text);
    }

    private static SourceLine Parse(int number, string text)
    {
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return new(number, null, "line is not a JSON object");

            var raw = new RawReading(
                Text(root, "deviceId"),
                Text(root, "metric"),
                Text(root, "ts"),
                Get(root, "value")?.GetDouble(),
                Get(root, "seq")?.GetInt64());

            return new(number, raw, null);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            return new(number, null, "malformed JSON or wrong field type");
        }
    }

    private static JsonElement? Get(JsonElement root, string name) =>
        root.TryGetProperty(name, out var p) && p.ValueKind != JsonValueKind.Null ? p : null;

    private static string? Text(JsonElement root, string name) => Get(root, name)?.GetString();
}
