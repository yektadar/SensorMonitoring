using System.Collections.Frozen;

namespace SensorMonitoring.Domain.Readings;

public sealed record MetricRange
{
    public double Min { get; }
    public double Max { get; }

    public MetricRange(double min, double max)
    {
        if (!double.IsFinite(min) || !double.IsFinite(max) || min > max)
            throw new ArgumentException("Invalid metric range.");
        (Min, Max) = (min, max);
    }

    public bool Contains(double value) => value >= Min && value <= Max;
}

public sealed class PhysicalRangePolicy
{
    private readonly FrozenDictionary<string, MetricRange> _ranges;

    public PhysicalRangePolicy(IReadOnlyDictionary<string, MetricRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        _ranges = ranges.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    public bool Allows(string metric, double value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metric);

        if (!double.IsFinite(value))
            return false;

        return !_ranges.TryGetValue(metric, out var range)
               || range.Contains(value);
    }
}
