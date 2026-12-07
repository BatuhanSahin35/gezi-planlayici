using GeziPlanlayici.Api.Dtos;

namespace GeziPlanlayici.Api.Services;

public interface IRestaurantService
{
    Task<IReadOnlyList<RestaurantDto>> GetRestaurantsAsync(string city, CancellationToken cancellationToken = default);
}
