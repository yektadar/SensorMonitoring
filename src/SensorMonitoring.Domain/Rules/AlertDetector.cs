using SensorMonitoring.Domain.Readings;

namespace SensorMonitoring.Domain.Rules;

public sealed record Alert(
    string RuleId, string DeviceId, string Metric,
    DateTimeOffset StartTs, DateTimeOffset EndTs, double Peak);

public sealed class AlertDetector(
    IEnumerable<IStatefulRuleOperator> operators, TimeSpan cooldown)
{
    private readonly Dictionary<string, IStatefulRuleOperator> _operators =
        operators.ToDictionary(o => o.Name, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Alert> Detect(
        IEnumerable<SensorReading> readings, IReadOnlyList<Rule> rules,
        Action<string, Episode, bool>? onEpisode = null)
    {
        var alerts = new List<Alert>();

        foreach (var series in readings.GroupBy(r => (r.DeviceId, r.Metric)))
        {
            var ordered = series.OrderBy(r => r.Timestamp).ThenBy(r => r.Seq).ToList();

            foreach (var rule in rules.Where(r => r.AppliesTo(ordered[0])))
            {
                if (!_operators.TryGetValue(rule.Operator, out var op))
                    continue;

                DateTimeOffset? lastRaised = null;

                foreach (var e in op.Detect(rule, ordered))
                {
                    var suppressed = e.RaisedAt - lastRaised < cooldown;
                    onEpisode?.Invoke(rule.Id, e, suppressed);
                    if (suppressed) continue;

                    lastRaised = e.RaisedAt;
                    alerts.Add(new(rule.Id, series.Key.DeviceId, series.Key.Metric,
                        e.Start, e.End, e.Peak));
                }
            }
        }

        return alerts;
    }
}
