namespace SensorMonitoring.Application.Aggregation;

public sealed record DataPoint(DateTimeOffset Ts, double Value);

public sealed record Bucket(
    DateTimeOffset Start, int Count, double Average, double Min, double Max);

public interface IAcceptableReadingQuery
{
    Task<IReadOnlyList<DataPoint>> GetAsync(string deviceId, string metric,
        DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
}

public static class Aggregator
{
    public static IReadOnlyList<Bucket> Aggregate(
        IEnumerable<DataPoint> points,
        DateTimeOffset from,
        DateTimeOffset to,
        TimeSpan size)
    {
        ArgumentNullException.ThrowIfNull(points);

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(
            size, TimeSpan.Zero);

        if (from >= to)
            throw new ArgumentException(
                "'from' must be earlier than 'to'.",
                nameof(from));

        return points
            .Where(p => p.Ts >= from && p.Ts < to)
            .GroupBy(p => (p.Ts - from).Ticks / size.Ticks)
            .OrderBy(g => g.Key)
            .Select(g => new Bucket(
                from.AddTicks(g.Key * size.Ticks),
                g.Count(),
                g.Average(p => p.Value),
                g.Min(p => p.Value),
                g.Max(p => p.Value)))
            .ToList();
    }
}
