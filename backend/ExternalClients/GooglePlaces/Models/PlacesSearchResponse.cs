namespace GeziPlanlayici.Api.ExternalClients.GooglePlaces.Models;

internal record PlacesSearchResponse(List<GooglePlace>? Places, string? NextPageToken);
