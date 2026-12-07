using System.Net;
using System.Net.Http.Json;
using GeziPlanlayici.Api.Dtos;

namespace GeziPlanlayici.Api.Tests.Integration;

public class ApiEndpointsTests(GeziApiFactory factory) : IClassFixture<GeziApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Startup_CreatesDatabaseByApplyingMigrations()
    {
        var response = await _client.GetAsync("/api/attractions?city=Roma");

        response.EnsureSuccessStatusCode();
        Assert.True(File.Exists(factory.DatabasePath));
    }

    [Fact]
    public async Task GetAttractions_ForMockCity_ReturnsPlaces()
    {
        var attractions = await _client.GetFromJsonAsync<List<AttractionDto>>("/api/attractions?city=istanbul");

        Assert.NotNull(attractions);
        Assert.NotEmpty(attractions);
    }

    [Fact]
    public async Task GetRestaurants_ForUnknownCity_ReturnsEmptyList()
    {
        var response = await _client.GetAsync("/api/restaurants?city=Atlantis");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty((await response.Content.ReadFromJsonAsync<List<RestaurantDto>>())!);
    }

    [Fact]
    public async Task PostTripPlan_ReturnsOnePlanPerDay()
    {
        var attractions = (await _client.GetFromJsonAsync<List<AttractionDto>>("/api/attractions?city=Roma"))!;
        var restaurants = (await _client.GetFromJsonAsync<List<RestaurantDto>>("/api/restaurants?city=Roma"))!;
        var request = new TripPlanRequestDto(
            new TripInput("Roma", 2, "Otel"),
            attractions.Select(a => a.Id).ToList(),
            restaurants.Select(r => r.Id).ToList());

        var response = await _client.PostAsJsonAsync("/api/trips/plan", request);

        response.EnsureSuccessStatusCode();
        var plan = await response.Content.ReadFromJsonAsync<List<DayPlanDto>>();
        Assert.Equal(2, plan!.Count);
        Assert.Equal(attractions.Count, plan.Sum(d => d.Attractions.Count));
    }
}
