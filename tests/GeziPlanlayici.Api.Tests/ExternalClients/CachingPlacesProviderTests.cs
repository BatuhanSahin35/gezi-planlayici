using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.ExternalClients;
using GeziPlanlayici.Api.ExternalClients.Caching;
using GeziPlanlayici.Api.Models;
using GeziPlanlayici.Api.Repositories;
using GeziPlanlayici.Api.Tests.TestData;
using Microsoft.Extensions.Logging.Abstractions;

namespace GeziPlanlayici.Api.Tests.ExternalClients;

public class CachingPlacesProviderTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private readonly CountingPlacesProvider _inner = new();
    private readonly InMemoryPlaceRepository _repository = new();
    private readonly CachingPlacesProvider _cachingProvider;

    public CachingPlacesProviderTests()
    {
        _cachingProvider = new CachingPlacesProvider(
            _inner, _repository, new FixedTimeProvider(FixedNow), NullLogger<CachingPlacesProvider>.Instance);
    }

    [Fact]
    public async Task SecondAttractionLookup_IsServedFromCache()
    {
        var first = await _cachingProvider.SearchAttractionsAsync("İstanbul");
        var second = await _cachingProvider.SearchAttractionsAsync("istanbul");

        Assert.Equal(1, _inner.AttractionCalls);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task SecondRestaurantLookup_IsServedFromCache()
    {
        var first = await _cachingProvider.SearchRestaurantsAsync("Roma");
        var second = await _cachingProvider.SearchRestaurantsAsync("Roma");

        Assert.Equal(1, _inner.RestaurantCalls);
        Assert.Equal(first, second);
    }

    [Fact]
    public async Task CachedPlaces_UseNormalizedCityKeyAndCurrentTime()
    {
        await _cachingProvider.SearchAttractionsAsync("İstanbul");

        var stored = Assert.Single(_repository.Stored);
        Assert.Equal("istanbul", stored.City);
        Assert.Equal(FixedNow.UtcDateTime, stored.FetchedAt);
    }

    [Fact]
    public async Task EmptyResults_AreNotCached()
    {
        _inner.ReturnEmpty = true;

        await _cachingProvider.SearchAttractionsAsync("Atlantis");
        await _cachingProvider.SearchAttractionsAsync("Atlantis");

        Assert.Equal(2, _inner.AttractionCalls);
        Assert.Empty(_repository.Stored);
    }

    private sealed class CountingPlacesProvider : IPlacesProvider
    {
        public int AttractionCalls { get; private set; }
        public int RestaurantCalls { get; private set; }
        public bool ReturnEmpty { get; set; }

        public Task<IReadOnlyList<AttractionDto>> SearchAttractionsAsync(string city, CancellationToken cancellationToken = default)
        {
            AttractionCalls++;
            IReadOnlyList<AttractionDto> result = ReturnEmpty ? [] : [Places.Attraction("a1", 41.0, 29.0)];
            return Task.FromResult(result);
        }

        public Task<IReadOnlyList<RestaurantDto>> SearchRestaurantsAsync(string city, CancellationToken cancellationToken = default)
        {
            RestaurantCalls++;
            IReadOnlyList<RestaurantDto> result = ReturnEmpty ? [] : [Places.Restaurant("r1", 41.0, 29.0)];
            return Task.FromResult(result);
        }
    }

    private sealed class InMemoryPlaceRepository : IPlaceRepository
    {
        public List<Place> Stored { get; } = [];

        public Task<IReadOnlyList<Place>> GetByCityAsync(string city, PlaceType type, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Place> result = Stored.Where(p => p.City == city && p.Type == type).ToList();
            return Task.FromResult(result);
        }

        public Task ReplaceForCityAsync(string city, PlaceType type, IEnumerable<Place> places, CancellationToken cancellationToken = default)
        {
            Stored.RemoveAll(p => p.City == city && p.Type == type);
            Stored.AddRange(places);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
