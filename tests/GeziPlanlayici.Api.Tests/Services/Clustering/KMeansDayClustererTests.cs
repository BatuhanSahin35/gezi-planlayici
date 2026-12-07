using GeziPlanlayici.Api.Services.Clustering;

namespace GeziPlanlayici.Api.Tests.Services.Clustering;

public class KMeansDayClustererTests
{
    private readonly KMeansDayClusterer _clusterer = new();

    [Fact]
    public void ClusterByDay_GroupsNearbyPointsIntoSameDay_OrderedWestToEast()
    {
        GeoPoint<string>[] points =
        [
            new("east-1", 41.00, 29.00),
            new("west-1", 41.00, 28.00),
            new("east-2", 41.01, 29.01),
            new("west-2", 41.01, 28.01),
        ];

        var days = _clusterer.ClusterByDay(points, days: 2);

        Assert.Equal(["west-1", "west-2"], days[0].Order());
        Assert.Equal(["east-1", "east-2"], days[1].Order());
    }

    [Fact]
    public void ClusterByDay_WithFewerPointsThanDays_LeavesExtraDaysEmpty()
    {
        GeoPoint<string>[] points = [new("only", 41.0, 29.0)];

        var days = _clusterer.ClusterByDay(points, days: 3);

        Assert.Equal(3, days.Count);
        Assert.Equal(1, days.Sum(d => d.Count));
    }

    [Fact]
    public void ClusterByDay_WithNoPoints_ReturnsEmptyDays()
    {
        var days = _clusterer.ClusterByDay(Array.Empty<GeoPoint<string>>(), days: 2);

        Assert.Equal(2, days.Count);
        Assert.All(days, Assert.Empty);
    }

    [Fact]
    public void ClusterByDay_WithZeroDays_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _clusterer.ClusterByDay(Array.Empty<GeoPoint<string>>(), days: 0));
    }
}
