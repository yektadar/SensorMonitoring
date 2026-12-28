using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using SensorMonitoring.Domain.Readings;

namespace SensorMonitoring.Application.Readings;

public sealed record RawReading(
    string? DeviceId,
    string? Metric,
    string? Ts,
    double? Value,
    long? Seq);

public sealed record ValidationResult
{
    private ValidationResult(SensorReading? reading, string? error) =>
        (Reading, Error) = (reading, error);

    public SensorReading? Reading { get; }
    public string? Error { get; }

    [MemberNotNullWhen(true, nameof(Reading))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsValid => Reading is not null;

    public static ValidationResult Success(SensorReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        return new(reading, null);
    }

    public static ValidationResult Failure(string error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new(null, error);
    }
}

public sealed class ReadingValidator
{
    private const string UtcFormat = "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'";

    private readonly PhysicalRangePolicy _rangePolicy;

    public ReadingValidator(PhysicalRangePolicy rangePolicy)
    {
        ArgumentNullException.ThrowIfNull(rangePolicy);
        _rangePolicy = rangePolicy;
    }

    public ValidationResult Validate(RawReading raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        if (string.IsNullOrWhiteSpace(raw.DeviceId))
            return Fail("deviceId is missing");

        if (string.IsNullOrWhiteSpace(raw.Metric))
            return Fail("metric is missing");

        if (raw.Seq is not long seq)
            return Fail("seq is missing");

        if (raw.Value is not double value || !double.IsFinite(value))
            return Fail("value is missing or not finite");

        if (!DateTimeOffset.TryParseExact(
                raw.Ts,
                UtcFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out var ts))
        {
            return Fail("ts is not a valid UTC timestamp");
        }

        var deviceId = raw.DeviceId.Trim();
        var metric = raw.Metric.Trim().ToLowerInvariant();

        if (!_rangePolicy.Allows(metric, value))
            return Fail("value is out of physical range");

        var reading = new SensorReading(deviceId, metric, ts, value, seq);

        return ValidationResult.Success(reading);
    }

    private static ValidationResult Fail(string error) =>
        ValidationResult.Failure(error);
}
