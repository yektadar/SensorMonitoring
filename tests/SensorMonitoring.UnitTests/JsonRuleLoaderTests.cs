using SensorMonitoring.Domain.Rules;
using SensorMonitoring.Infrastructure.Sources;

namespace SensorMonitoring.UnitTests;

public sealed class JsonRuleLoaderTests
{
    [Fact]
    public void Load_WhenJsonContainsValidRules_ShouldMapAllProperties()
    {
        const string json =
            """
            [
              {
                "id": "R1",
                "name": "High Temperature",
                "enabled": true,
                "metric": "temperature",
                "deviceId": "PUMP-01",
                "operator": "GreaterThan",
                "value": 80
              },
              {
                "id": "R2",
                "name": "Pressure Band",
                "enabled": false,
                "metric": "pressure",
                "operator": "Between",
                "min": 2,
                "max": 10
              }
            ]
            """;

        using var file = new TemporaryFile(json);

        var rules = JsonRuleLoader.Load(file.Path);

        Assert.Equal(2, rules.Count);

        var first = rules[0];

        Assert.Equal("R1", first.Id);
        Assert.Equal("High Temperature", first.Name);
        Assert.True(first.Enabled);
        Assert.Equal("temperature", first.Metric);
        Assert.Equal("PUMP-01", first.DeviceId);
        Assert.Equal("GreaterThan", first.Operator);
        Assert.Equal(80, first.Parameters["value"]);

        var second = rules[1];

        Assert.Equal("R2", second.Id);
        Assert.False(second.Enabled);
        Assert.Null(second.DeviceId);
        Assert.Equal("Between", second.Operator);
        Assert.Equal(2, second.Parameters["min"]);
        Assert.Equal(10, second.Parameters["max"]);
    }

    [Fact]
    public void Load_WhenIdIsMissing_ShouldUseNameAsId()
    {
        const string json =
            """
            [
              {
                "name": "High Temperature",
                "enabled": true,
                "metric": "temperature",
                "operator": "GreaterThan",
                "value": 80
              }
            ]
            """;

        using var file = new TemporaryFile(json);

        var rule = Assert.Single(JsonRuleLoader.Load(file.Path));

        Assert.Equal("High Temperature", rule.Id);
        Assert.Equal("High Temperature", rule.Name);
    }

    [Fact]
    public void Load_WhenRuleContainsAdditionalNumericProperty_ShouldIncludeItInParameters()
    {
        const string json =
            """
            [
              {
                "id": "R1",
                "name": "High Temperature",
                "enabled": true,
                "metric": "temperature",
                "operator": "GreaterThan",
                "value": 80,
                "priority": 2
              }
            ]
            """;

        using var file = new TemporaryFile(json);

        var rule = Assert.Single(JsonRuleLoader.Load(file.Path));

        Assert.Equal(80, rule.Parameters["value"]);
        Assert.Equal(2, rule.Parameters["priority"]);
    }

    [Fact]
    public void Load_WhenJsonIsInvalid_ShouldThrowJsonException()
    {
        using var file = new TemporaryFile("[invalid json");

        Assert.ThrowsAny<System.Text.Json.JsonException>(
            () => JsonRuleLoader.Load(file.Path));
    }

    [Fact]
    public void Load_WhenRootIsNotAnArray_ShouldThrowInvalidOperationException()
    {
        using var file = new TemporaryFile(
            """{"id":"R1","name":"High Temperature"}""");

        Assert.Throws<InvalidOperationException>(
            () => JsonRuleLoader.Load(file.Path));
    }

    private sealed class TemporaryFile : IDisposable
    {
        public string Path { get; } = System.IO.Path.GetTempFileName();

        public TemporaryFile(string content)
        {
            File.WriteAllText(Path, content);
        }

        public void Dispose()
        {
            File.Delete(Path);
        }
    }
}
