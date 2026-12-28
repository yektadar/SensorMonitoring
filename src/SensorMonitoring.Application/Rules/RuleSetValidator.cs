using SensorMonitoring.Domain.Rules;

namespace SensorMonitoring.Application.Rules;

public sealed class RuleSetValidator(
    IReadOnlyDictionary<string, IReadOnlyList<string>> signatures)
{
    public void Validate(IReadOnlyList<Rule> rules)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rule in rules)
        {
            if (!ids.Add(rule.Id))
                throw new InvalidDataException($"Duplicate rule id: {rule.Id}");

            if (!signatures.TryGetValue(rule.Operator, out var required))
                throw new InvalidDataException($"Unknown operator: {rule.Operator}");

            var missing = required.FirstOrDefault(p => !rule.Parameters.ContainsKey(p));
            if (missing is not null)
                throw new InvalidDataException($"Rule {rule.Id} is missing '{missing}'");

            if (rule.Parameters.TryGetValue("min", out var min) &&
                rule.Parameters.TryGetValue("max", out var max) && min > max)
                throw new InvalidDataException($"Rule {rule.Id} has min > max");
        }
    }
}
