namespace SensorMonitoring.Domain.Rules;

public interface IRuleOperator
{
    string Name { get; }
    IReadOnlyList<string> RequiredParameters { get; }
    bool IsSatisfied(Rule rule, double value);
}

public sealed class ComparisonOperator(string name, Func<double, double, bool> compare)
    : IRuleOperator
{
    public string Name => name;
    public IReadOnlyList<string> RequiredParameters => ["value"];
    public bool IsSatisfied(Rule rule, double value) => compare(value, rule.Parameters["value"]);
}

public sealed class BetweenOperator : IRuleOperator
{
    public string Name => "Between";
    public IReadOnlyList<string> RequiredParameters => ["min", "max"];
    public bool IsSatisfied(Rule rule, double value) =>
        value >= rule.Parameters["min"] && value <= rule.Parameters["max"];
}

public static class StandardOperators
{
    public static IReadOnlyList<IRuleOperator> All { get; } =
    [
        new ComparisonOperator("GreaterThan", (a, b) => a > b),
        new ComparisonOperator("GreaterThanOrEqual", (a, b) => a >= b),
        new ComparisonOperator("LessThan", (a, b) => a < b),
        new ComparisonOperator("LessThanOrEqual", (a, b) => a <= b),
        new ComparisonOperator("Equal", (a, b) => Math.Abs(a - b) < 1e-9),
        new BetweenOperator()
    ];
}
