using System.Text.Json;
using SensorMonitoring.Domain.Rules;

namespace SensorMonitoring.Infrastructure.Sources;

public static class JsonRuleLoader
{
    public static IReadOnlyList<Rule> Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.EnumerateArray().Select(Map).ToList();
    }

    private static Rule Map(JsonElement e)
    {
        var name = e.GetProperty("name").GetString()!;
        var parameters = e.EnumerateObject()
            .Where(p => p.Value.ValueKind == JsonValueKind.Number)
            .ToDictionary(p => p.Name, p => p.Value.GetDouble(), StringComparer.OrdinalIgnoreCase);

        return new Rule(
            e.TryGetProperty("id", out var id) ? id.GetString()! : name,
            name,
            e.GetProperty("enabled").GetBoolean(),
            e.GetProperty("metric").GetString()!,
            e.TryGetProperty("deviceId", out var device) ? device.GetString() : null,
            e.GetProperty("operator").GetString()!,
            parameters);
    }
}
