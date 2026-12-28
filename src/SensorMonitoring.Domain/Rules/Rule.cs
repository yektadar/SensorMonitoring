using SensorMonitoring.Domain.Readings;

namespace SensorMonitoring.Domain.Rules;

public sealed record Rule(
    string Id, string Name, bool Enabled, string Metric, string? DeviceId,
    string Operator, IReadOnlyDictionary<string, double> Parameters)
{
    public bool AppliesTo(SensorReading reading) =>
        Enabled
        && string.Equals(Metric, reading.Metric, StringComparison.OrdinalIgnoreCase)
        && (DeviceId is null || DeviceId == reading.DeviceId);
}
