using SensorMonitoring.Application.Aggregation;

namespace SensorMonitoring.UnitTests;

public sealed class AggregatorTests
{
    [Fact]
    public void Aggregate_GroupsPointsAndExcludesUpperBound()
    {
        var t = DateTimeOffset.UnixEpoch;

        DataPoint[] points =
        [
            new(t, 10),
            new(t.AddSeconds(5), 20),
            new(t.AddSeconds(20), 99)
        ];

        var bucket = Assert.Single(Aggregator.Aggregate(
            points, t, t.AddSeconds(20), TimeSpan.FromSeconds(10)));

        Assert.Equal(new Bucket(t, 2, 15, 10, 20), bucket);
    }

    [Fact]
    public void Aggregate_WhenPointsSpanMultipleBuckets_ShouldReturnOrderedBuckets()
    {
        var t = DateTimeOffset.UnixEpoch;

        DataPoint[] points =
        [
            new(t.AddSeconds(25), 30),
            new(t.AddSeconds(5), 10),
            new(t.AddSeconds(15), 20)
        ];

        var buckets = Aggregator.Aggregate(
            points, t, t.AddSeconds(30), TimeSpan.FromSeconds(10));

        Assert.Collection(
            buckets,
            bucket => Assert.Equal(
                new Bucket(t, 1, 10, 10, 10), bucket),
            bucket => Assert.Equal(
                new Bucket(t.AddSeconds(10), 1, 20, 20, 20), bucket),
            bucket => Assert.Equal(
                new Bucket(t.AddSeconds(20), 1, 30, 30, 30), bucket));
    }

    [Fact]
    public void Aggregate_WhenPointIsExactlyOnBucketBoundary_ShouldPlaceItInNextBucket()
    {
        var t = DateTimeOffset.UnixEpoch;

        DataPoint[] points =
        [
            new(t.AddSeconds(10), 20)
        ];

        var bucket = Assert.Single(Aggregator.Aggregate(
            points, t, t.AddSeconds(20), TimeSpan.FromSeconds(10)));

        Assert.Equal(
            new Bucket(t.AddSeconds(10), 1, 20, 20, 20), bucket);
    }

    [Fact]
    public void Aggregate_WhenPointsAreEmpty_ShouldReturnEmptyResult()
    {
        var t = DateTimeOffset.UnixEpoch;

        var buckets = Aggregator.Aggregate(
            [], t, t.AddMinutes(1), TimeSpan.FromSeconds(10));

        Assert.Empty(buckets);
    }

    [Fact]
    public void Aggregate_WhenBucketHasNoPoints_ShouldNotCreateEmptyBucket()
    {
        var t = DateTimeOffset.UnixEpoch;

        DataPoint[] points =
        [
            new(t.AddSeconds(2), 10),
            new(t.AddSeconds(22), 30)
        ];

        var buckets = Aggregator.Aggregate(
            points, t, t.AddSeconds(30), TimeSpan.FromSeconds(10));

        Assert.Collection(
            buckets,
            bucket => Assert.Equal(t, bucket.Start),
            bucket => Assert.Equal(t.AddSeconds(20), bucket.Start));
    }

    [Fact]
    public void Aggregate_WhenPointsIsNull_ShouldThrowArgumentNullException()
    {
        var t = DateTimeOffset.UnixEpoch;

        Assert.Throws<ArgumentNullException>(() =>
            Aggregator.Aggregate(
                null!, t, t.AddMinutes(1), TimeSpan.FromSeconds(10)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Aggregate_WhenBucketSizeIsNotPositive_ShouldThrowArgumentOutOfRangeException(
        int seconds)
    {
        var t = DateTimeOffset.UnixEpoch;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Aggregator.Aggregate(
                [], t, t.AddMinutes(1), TimeSpan.FromSeconds(seconds)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void Aggregate_WhenFromIsNotEarlierThanTo_ShouldThrowArgumentException(
        int seconds)
    {
        var t = DateTimeOffset.UnixEpoch;

        Assert.Throws<ArgumentException>(() =>
            Aggregator.Aggregate(
                [], t, t.AddSeconds(seconds), TimeSpan.FromSeconds(10)));
    }
}
