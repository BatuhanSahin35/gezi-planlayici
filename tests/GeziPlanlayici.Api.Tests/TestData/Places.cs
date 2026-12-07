using GeziPlanlayici.Api.Dtos;

namespace GeziPlanlayici.Api.Tests.TestData;

internal static class Places
{
    public static AttractionDto Attraction(string id, double lat, double lng, string neighborhood = "Merkez")
        => new(id, $"Mekan {id}", neighborhood, "Açıklama", "7/24 açık", lat, lng);

    public static RestaurantDto Restaurant(string id, double lat, double lng, string neighborhood = "Merkez")
        => new(id, $"Restoran {id}", neighborhood, 4.5, "120", "Açıklama", lat, lng);
}
