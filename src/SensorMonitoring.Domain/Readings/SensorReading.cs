namespace SensorMonitoring.Domain.Readings;

public readonly record struct ReadingKey(
string DeviceId, string Metric, DateTimeOffset Timestamp, long Seq);

public sealed record SensorReading(
    string DeviceId, string Metric, DateTimeOffset Timestamp, double Value, long Seq)
{
    public ReadingKey Key => new(DeviceId, Metric, Timestamp, Seq);
}
