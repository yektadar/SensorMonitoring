using SensorMonitoring.Domain.Readings;

namespace SensorMonitoring.Domain.Rules;

public sealed record Episode(
    DateTimeOffset Start, DateTimeOffset End, DateTimeOffset RaisedAt, double Peak);

public interface IStatefulRuleOperator
{
    string Name { get; }
    IReadOnlyList<string> RequiredParameters { get; }
    IEnumerable<Episode> Detect(Rule rule, IReadOnlyList<SensorReading> ordered);
}

public sealed class SustainedAboveOperator(TimeSpan maxGap) : IStatefulRuleOperator
{
    public string Name => "SustainedAbove";
    public IReadOnlyList<string> RequiredParameters => ["threshold", "durationSeconds"];

    public IEnumerable<Episode> Detect(Rule rule, IReadOnlyList<SensorReading> ordered)
    {
        var threshold = rule.Parameters["threshold"];
        var duration = TimeSpan.FromSeconds(rule.Parameters["durationSeconds"]);
        DateTimeOffset? start = null, raisedAt = null;
        DateTimeOffset last = default;
        double peak = 0;

        foreach (var r in ordered)
        {
            var above = r.Value > threshold;
            var gap = start is not null && r.Timestamp - last > maxGap;

            if (start is not null && (gap || !above))
            {
                if (raisedAt is not null)
                    yield return new(start.Value, gap ? last : r.Timestamp, raisedAt.Value, peak);
                start = raisedAt = null;
            }

            if (!above)
                continue;

            if (start is null)
                (start, peak) = (r.Timestamp, r.Value);
            last = r.Timestamp;
            peak = Math.Max(peak, r.Value);

            if (raisedAt is null && last - start >= duration)
                raisedAt = last;
        }

        if (raisedAt is not null)
            yield return new(start!.Value, last, raisedAt.Value, peak);
    }
}
