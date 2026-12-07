using System.Text.Json;
using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Models;
using GeziPlanlayici.Api.Repositories;

namespace GeziPlanlayici.Api.ExternalClients.Caching;

// IPlacesProvider'ı saran bir cache katmanı (decorator pattern). Aynı şehir için art arda
// gelen istekleri her seferinde asıl sağlayıcıya (Google Places API ya da mock veri)
// yöneltmek yerine, o şehir için DB'de kayıt olduğu sürece sonucu SQLite'taki Place
// tablosundan döndürür — amaç Google Places API'nin çağrı başına ücretine karşı gereksiz
// tekrar isteklerini önlemek. Cache süresiz: bir şehir bir kez çekildikten sonra (mock/Google
// fark etmez) DB kaydı silinmediği sürece bir daha asıl sağlayıcıya gidilmez. Program.cs'te
// asıl sağlayıcıyı (mock ya da Google) sarmalayarak IPlacesProvider olarak kaydedilir;
// Services katmanı bu sarmalamadan tamamen habersizdir (DIP).
//
// Not: boş sonuç (bir şehir için "sonuç yok") cache'lenmez — böylece "henüz sorgulanmadı" ile
// "sorgulandı ve gerçekten sonuç yok" durumları karıştırılmaz; kapsam dışı bir şehir her
// seferinde tekrar sorgulanır (mock için ücretsiz, Google için kabul edilebilir bir ödün).
public class CachingPlacesProvider(
    IPlacesProvider inner,
    IPlaceRepository placeRepository,
    TimeProvider timeProvider,
    ILogger<CachingPlacesProvider> logger) : IPlacesProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IReadOnlyList<AttractionDto>> SearchAttractionsAsync(string city, CancellationToken cancellationToken = default)
        => GetOrFetchAttractionsAsync(city, cancellationToken);

    public Task<IReadOnlyList<RestaurantDto>> SearchRestaurantsAsync(string city, CancellationToken cancellationToken = default)
        => GetOrFetchRestaurantsAsync(city, cancellationToken);

    private async Task<IReadOnlyList<AttractionDto>> GetOrFetchAttractionsAsync(string city, CancellationToken cancellationToken)
    {
        var cityKey = CityKeyNormalizer.Normalize(city);

        var cached = await GetCacheAsync(cityKey, PlaceType.Attraction, cancellationToken);
        if (cached is not null)
        {
            return cached.Select(p => Deserialize<AttractionDto>(p.PayloadJson)).ToList();
        }

        var fetched = await inner.SearchAttractionsAsync(city, cancellationToken);
        if (fetched.Count > 0)
        {
            var fetchedAt = timeProvider.GetUtcNow().UtcDateTime;
            var places = fetched.Select(dto => new Place
            {
                City = cityKey,
                Name = dto.Name,
                FormattedAddress = dto.Neighborhood,
                Rating = null,
                UserRatingCount = null,
                OpeningHoursJson = dto.OpenInfo,
                Type = PlaceType.Attraction,
                FetchedAt = fetchedAt,
                PayloadJson = JsonSerializer.Serialize(dto, JsonOptions),
            });
            await placeRepository.ReplaceForCityAsync(cityKey, PlaceType.Attraction, places, cancellationToken);
        }

        return fetched;
    }

    private async Task<IReadOnlyList<RestaurantDto>> GetOrFetchRestaurantsAsync(string city, CancellationToken cancellationToken)
    {
        var cityKey = CityKeyNormalizer.Normalize(city);

        var cached = await GetCacheAsync(cityKey, PlaceType.Restaurant, cancellationToken);
        if (cached is not null)
        {
            return cached.Select(p => Deserialize<RestaurantDto>(p.PayloadJson)).ToList();
        }

        var fetched = await inner.SearchRestaurantsAsync(city, cancellationToken);
        if (fetched.Count > 0)
        {
            var fetchedAt = timeProvider.GetUtcNow().UtcDateTime;
            var places = fetched.Select(dto => new Place
            {
                City = cityKey,
                Name = dto.Name,
                FormattedAddress = dto.Neighborhood,
                Rating = dto.Rating,
                UserRatingCount = int.TryParse(dto.ReviewCount, out var count) ? count : null,
                OpeningHoursJson = null,
                Type = PlaceType.Restaurant,
                FetchedAt = fetchedAt,
                PayloadJson = JsonSerializer.Serialize(dto, JsonOptions),
            });
            await placeRepository.ReplaceForCityAsync(cityKey, PlaceType.Restaurant, places, cancellationToken);
        }

        return fetched;
    }

    private async Task<IReadOnlyList<Place>?> GetCacheAsync(string cityKey, PlaceType type, CancellationToken cancellationToken)
    {
        var cached = await placeRepository.GetByCityAsync(cityKey, type, cancellationToken);
        if (cached.Count == 0)
        {
            logger.LogInformation("Cache miss ({City}, {Type}): kayıt yok, sağlayıcıdan çekiliyor.", cityKey, type);
            return null;
        }

        logger.LogInformation("Cache hit ({City}, {Type}): {Count} kayıt DB'den döndürüldü.", cityKey, type, cached.Count);
        return cached;
    }

    private static T Deserialize<T>(string payloadJson) =>
        JsonSerializer.Deserialize<T>(payloadJson, JsonOptions)
        ?? throw new InvalidOperationException($"Place.PayloadJson, {typeof(T).Name} olarak çözümlenemedi.");
}
