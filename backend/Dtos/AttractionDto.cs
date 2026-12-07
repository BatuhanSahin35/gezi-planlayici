using GeziPlanlayici.Api.Services.Clustering;

namespace GeziPlanlayici.Api.Dtos;

public record AttractionDto(
    string Id, string Name, string Neighborhood, string Description,
    string OpenInfo, double Lat, double Lng, string? PhotoUrl = null) : IGeoLocated;
