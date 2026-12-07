using GeziPlanlayici.Api.Services.Clustering;

namespace GeziPlanlayici.Api.Dtos;

public record RestaurantDto(
    string Id, string Name, string Neighborhood, double Rating,
    string ReviewCount, string Description,
    double Lat, double Lng, string? PhotoUrl = null) : IGeoLocated;
