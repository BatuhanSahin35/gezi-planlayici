using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.ExternalClients;

namespace GeziPlanlayici.Api.Services;

public class RestaurantService : IRestaurantService
{
    private readonly IPlacesProvider _placesProvider;

    public RestaurantService(IPlacesProvider placesProvider)
    {
        _placesProvider = placesProvider;
    }

    public async Task<IReadOnlyList<RestaurantDto>> GetRestaurantsAsync(string city, CancellationToken cancellationToken = default)
    {
        var restaurants = await _placesProvider.SearchRestaurantsAsync(city, cancellationToken);
        return restaurants.Take(RecommendationLimits.MaxResults).ToList();
    }
}
