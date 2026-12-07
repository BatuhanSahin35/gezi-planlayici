using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services.Clustering;
using GeziPlanlayici.Api.Tests.TestData;

namespace GeziPlanlayici.Api.Tests.Services.Clustering;

public class NearestItemDayBalancerTests
{
    private readonly NearestItemDayBalancer _balancer = new();

    [Fact]
    public void Balance_SpreadsItemsUntilDaysDifferByAtMostOne()
    {
        List<List<AttractionDto>> buckets =
        [
            [
                Places.Attraction("a1", 41.00, 29.00),
                Places.Attraction("a2", 41.01, 29.01),
                Places.Attraction("a3", 41.02, 29.02),
                Places.Attraction("a4", 41.03, 29.03),
                Places.Attraction("a5", 41.04, 29.04),
            ],
            [],
        ];

        _balancer.Balance(buckets);

        Assert.True(Math.Abs(buckets[0].Count - buckets[1].Count) <= 1);
        Assert.Equal(5, buckets.Sum(b => b.Count));
    }

    [Fact]
    public void Balance_MovesTheItemNearestToTheEmptierDay()
    {
        var nearDayTwo = Places.Attraction("near", 41.0, 28.9);
        List<List<AttractionDto>> buckets =
        [
            [Places.Attraction("far-1", 41.0, 29.5), Places.Attraction("far-2", 41.0, 29.6), nearDayTwo],
            [Places.Attraction("day2", 41.0, 28.0)],
        ];

        _balancer.Balance(buckets);

        Assert.Contains(nearDayTwo, buckets[1]);
    }

    [Fact]
    public void EnsureMinimumPerDay_TakesNearestItemFromDayWithSurplus()
    {
        var nearDayTwo = Places.Restaurant("near", 41.0, 28.1);
        List<List<RestaurantDto>> buckets =
        [
            [Places.Restaurant("far", 41.0, 29.0), nearDayTwo],
            [],
        ];
        (double, double)[] references = [(41.0, 29.0), (41.0, 28.0)];

        _balancer.EnsureMinimumPerDay(buckets, minimumPerDay: 1, references);

        Assert.Equal([nearDayTwo], buckets[1]);
        Assert.Single(buckets[0]);
    }

    [Fact]
    public void EnsureMinimumPerDay_WithTooFewItems_DoesNotThrow()
    {
        List<List<RestaurantDto>> buckets = [[Places.Restaurant("only", 41.0, 29.0)], [], []];
        (double, double)[] references = [(41.0, 29.0), (41.0, 28.0), (41.0, 27.0)];

        _balancer.EnsureMinimumPerDay(buckets, minimumPerDay: 1, references);

        Assert.Equal(1, buckets.Sum(b => b.Count));
    }
}
