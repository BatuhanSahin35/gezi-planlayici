using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services;
using GeziPlanlayici.Api.Services.Clustering;
using GeziPlanlayici.Api.Tests.TestData;

namespace GeziPlanlayici.Api.Tests.Services;

public class TripPlannerServiceTests
{
    private const string City = "Test";

    private static readonly AttractionDto[] Attractions =
    [
        Places.Attraction("west-a1", 41.00, 28.00, "Batı"),
        Places.Attraction("west-a2", 41.01, 28.01, "Batı"),
        Places.Attraction("east-a1", 41.00, 29.00, "Doğu"),
        Places.Attraction("east-a2", 41.01, 29.01, "Doğu"),
        Places.Attraction("unselected", 41.02, 29.02, "Doğu"),
    ];

    private static readonly RestaurantDto[] Restaurants =
    [
        Places.Restaurant("west-r1", 41.00, 28.02, "Batı"),
        Places.Restaurant("east-r1", 41.00, 29.02, "Doğu"),
    ];

    private readonly TripPlannerService _service = new(
        new StubAttractionService(Attractions),
        new StubRestaurantService(Restaurants),
        new KMeansDayClusterer(),
        new NearestItemDayBalancer(),
        new NearestNeighborRouteOrderer());

    [Fact]
    public async Task CreatePlan_GroupsSelectionsByAreaPerDay()
    {
        var request = Request(days: 2,
            attractionIds: ["west-a1", "west-a2", "east-a1", "east-a2"],
            restaurantIds: ["west-r1", "east-r1"]);

        var plan = await _service.CreatePlanAsync(request);

        Assert.Equal([1, 2], plan.Select(d => d.DayNumber));
        Assert.Equal("Batı", plan[0].AreaFocus);
        Assert.Equal("Doğu", plan[1].AreaFocus);
        Assert.All(plan[0].Attractions, a => Assert.StartsWith("west", a.Id));
        Assert.All(plan[1].Attractions, a => Assert.StartsWith("east", a.Id));
        Assert.Equal("west-r1", Assert.Single(plan[0].Restaurants).Id);
        Assert.Equal("east-r1", Assert.Single(plan[1].Restaurants).Id);
    }

    [Fact]
    public async Task CreatePlan_IgnoresUnselectedAndUnknownIds()
    {
        var request = Request(days: 1, attractionIds: ["west-a1", "does-not-exist"], restaurantIds: []);

        var plan = await _service.CreatePlanAsync(request);

        var day = Assert.Single(plan);
        Assert.Equal("west-a1", Assert.Single(day.Attractions).Id);
        Assert.DoesNotContain(day.Attractions, a => a.Id == "unselected");
    }

    [Fact]
    public async Task CreatePlan_GivesEveryDayARestaurantWhenEnoughAreSelected()
    {
        var request = Request(days: 2, attractionIds: ["west-a1", "west-a2"], restaurantIds: ["west-r1", "east-r1"]);

        var plan = await _service.CreatePlanAsync(request);

        Assert.All(plan, day => Assert.NotEmpty(day.Restaurants));
    }

    [Fact]
    public async Task CreatePlan_TreatsNonPositiveDaysAsOneDay()
    {
        var request = Request(days: 0, attractionIds: ["west-a1"], restaurantIds: []);

        var plan = await _service.CreatePlanAsync(request);

        Assert.Single(plan);
    }

    private static TripPlanRequestDto Request(int days, List<string> attractionIds, List<string> restaurantIds)
        => new(new TripInput(City, days, "Otel"), attractionIds, restaurantIds);

    private sealed class StubAttractionService(IReadOnlyList<AttractionDto> attractions) : IAttractionService
    {
        public Task<IReadOnlyList<AttractionDto>> GetAttractionsAsync(string city, CancellationToken cancellationToken = default)
            => Task.FromResult(attractions);
    }

    private sealed class StubRestaurantService(IReadOnlyList<RestaurantDto> restaurants) : IRestaurantService
    {
        public Task<IReadOnlyList<RestaurantDto>> GetRestaurantsAsync(string city, CancellationToken cancellationToken = default)
            => Task.FromResult(restaurants);
    }
}
