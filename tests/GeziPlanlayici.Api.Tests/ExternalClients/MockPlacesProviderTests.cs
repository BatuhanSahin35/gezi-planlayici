using GeziPlanlayici.Api.ExternalClients.Mock;

namespace GeziPlanlayici.Api.Tests.ExternalClients;

public class MockPlacesProviderTests
{
    private readonly MockPlacesProvider _provider = new();

    [Theory]
    [InlineData("Roma")]
    [InlineData("Barselona")]
    [InlineData("İstanbul")]
    [InlineData("istanbul")]
    public async Task SupportedCities_ReturnAttractionsAndRestaurants(string city)
    {
        var attractions = await _provider.SearchAttractionsAsync(city);
        var restaurants = await _provider.SearchRestaurantsAsync(city);

        Assert.NotEmpty(attractions);
        Assert.NotEmpty(restaurants);
    }

    [Fact]
    public async Task UnknownCity_ReturnsEmptyListsInsteadOfThrowing()
    {
        Assert.Empty(await _provider.SearchAttractionsAsync("Atlantis"));
        Assert.Empty(await _provider.SearchRestaurantsAsync("Atlantis"));
    }

    [Fact]
    public async Task AllPlaceIds_AreUnique()
    {
        var ids = new List<string>();
        foreach (var city in new[] { "Roma", "Barselona", "İstanbul" })
        {
            ids.AddRange((await _provider.SearchAttractionsAsync(city)).Select(a => a.Id));
            ids.AddRange((await _provider.SearchRestaurantsAsync(city)).Select(r => r.Id));
        }

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }
}
