using SensorMonitoring.Application.Rules;
using SensorMonitoring.Domain.Rules;

namespace SensorMonitoring.UnitTests;

public sealed class RuleSetValidatorTests
{
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Signatures =
        StandardOperators.All.ToDictionary(
            op => op.Name,
            op => op.RequiredParameters);

    private readonly RuleSetValidator _validator = new(Signatures);

    [Fact]
    public void Validate_WhenRuleIdsAreDuplicated_ShouldThrowInvalidDataException()
    {
        var rules = new[]
        {
            CreateRule(id: "rule-1"),
            CreateRule(id: "RULE-1")
        };

        Assert.Throws<InvalidDataException>(() => _validator.Validate(rules));
    }

    [Fact]
    public void Validate_WhenOperatorIsUnknown_ShouldThrowInvalidDataException()
    {
        var rules = new[]
        {
            CreateRule(operatorName: "UnknownOperator")
        };

        Assert.Throws<InvalidDataException>(() => _validator.Validate(rules));
    }

    [Fact]
    public void Validate_WhenRequiredParameterIsMissing_ShouldThrowInvalidDataException()
    {
        var rules = new[]
        {
            CreateRule(
                operatorName: "GreaterThan",
                parameters: new Dictionary<string, double>())
        };

        Assert.Throws<InvalidDataException>(() => _validator.Validate(rules));
    }

    [Fact]
    public void Validate_WhenMinimumIsGreaterThanMaximum_ShouldThrowInvalidDataException()
    {
        var rules = new[]
        {
            CreateRule(
                operatorName: "Between",
                parameters: new Dictionary<string, double>
                {
                    ["min"] = 20,
                    ["max"] = 10
                })
        };

        Assert.Throws<InvalidDataException>(() => _validator.Validate(rules));
    }

    [Fact]
    public void Validate_WhenRulesAreValid_ShouldNotThrow()
    {
        var rules = new[]
        {
            CreateRule(
                id: "rule-1",
                operatorName: "GreaterThan",
                parameters: new Dictionary<string, double>
                {
                    ["value"] = 25
                }),
            CreateRule(
                id: "rule-2",
                operatorName: "Between",
                parameters: new Dictionary<string, double>
                {
                    ["min"] = 10,
                    ["max"] = 30
                })
        };

        var exception = Record.Exception(() => _validator.Validate(rules));

        Assert.Null(exception);
    }

    private static Rule CreateRule(
        string id = "rule-1",
        string operatorName = "GreaterThan",
        IReadOnlyDictionary<string, double>? parameters = null)
    {
        parameters ??= new Dictionary<string, double>
        {
            ["value"] = 10
        };

        return new Rule(
            Id: id,
            Name: $"Rule {id}",
            Enabled: true,
            Metric: "temperature",
            DeviceId: null,
            Operator: operatorName,
            Parameters: parameters);
    }
}
