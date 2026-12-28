using SensorMonitoring.Application.Readings;
using SensorMonitoring.Domain.Readings;

public class ReadingValidatorTests
{
    [Theory]
    [InlineData("2025-06-01T08:00:00Z", true)]
    [InlineData("2025-06-01T08:00:00.123Z", true)]
    [InlineData("2025-06-01T08:00:00", false)]
    [InlineData("2025-06-01T08:00:00+03:30", false)]
    public void Validates_timestamp(string ts, bool expected)
    {
        var policy = new PhysicalRangePolicy(new Dictionary<string, MetricRange>());
        var validator = new ReadingValidator(policy);

        var result = validator.Validate(new("PUMP-01", "temperature", ts, 70, 1));

        Assert.Equal(expected, result.IsValid);
    }
}
