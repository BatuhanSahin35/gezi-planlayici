using GeziPlanlayici.Api.Dtos;

namespace GeziPlanlayici.Api.ExternalClients;

// Attraction/restaurant verisinin nereden geldiğini (Google Places, mock veri, ileride
// başka bir sağlayıcı) Services katmanından tamamen gizleyen soyutlama. Services bu
// arayüze bağlıdır, somut bir implementasyona değil (DIP) — sağlayıcı Program.cs'te
// tek bir DI kaydı değiştirilerek takas edilir.
public interface IPlacesProvider
{
    Task<IReadOnlyList<AttractionDto>> SearchAttractionsAsync(string city, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RestaurantDto>> SearchRestaurantsAsync(string city, CancellationToken cancellationToken = default);
}
