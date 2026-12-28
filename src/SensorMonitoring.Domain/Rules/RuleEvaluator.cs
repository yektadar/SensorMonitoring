using SensorMonitoring.Domain.Readings;

namespace SensorMonitoring.Domain.Rules;

public sealed record Violation(string RuleId, string Reason);

public sealed record Classification(
    SensorReading Reading, IReadOnlyList<Violation> Violations, int Evaluations = 0)
{
    public bool IsAcceptable => Violations.Count == 0;
}

public sealed class RuleEvaluator(IEnumerable<IRuleOperator> operators)
{
    private readonly Dictionary<string, IRuleOperator> _operators =
        operators.ToDictionary(o => o.Name, StringComparer.OrdinalIgnoreCase);

    public Classification Evaluate(SensorReading reading, IEnumerable<Rule> rules)
    {
        var violations = new List<Violation>();
        var evaluations = 0;

        foreach (var rule in rules.Where(r => r.AppliesTo(reading)))
        {
            if (!_operators.TryGetValue(rule.Operator, out var op))
                continue;

            evaluations++;

            if (!op.IsSatisfied(rule, reading.Value))
                violations.Add(new(rule.Id,
                    $"{rule.Name}: value {reading.Value} does not satisfy {rule.Operator}"));
        }

        return new(reading, violations, evaluations);
    }
}
