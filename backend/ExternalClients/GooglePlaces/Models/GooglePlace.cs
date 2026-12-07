namespace GeziPlanlayici.Api.ExternalClients.GooglePlaces.Models;

// Google Places API (New) "places:searchText" yanıtındaki tek bir mekanın alanları.
// Sadece istenen field mask'te yer alan alanlar tanımlı (bkz. GooglePlacesProvider.FieldMask);
// tam şema için: https://developers.google.com/maps/documentation/places/web-service/reference/rest/v1/places
internal record GooglePlace(
    string Id,
    LocalizedText? DisplayName,
    string? FormattedAddress,
    PlaceLocation? Location,
    double? Rating,
    int? UserRatingCount,
    IReadOnlyList<GooglePlacePhoto>? Photos);

internal record LocalizedText(string Text, string? LanguageCode);

internal record PlaceLocation(double Latitude, double Longitude);

// "name" burada bir dosya adı değil, fotoğrafın kaynak kimliği: "places/{placeId}/photos/{photoId}"
// formatında bir kaynak yolu — GooglePlacesPhotoProvider bunu Photo Media uç noktasına aynen iletir.
internal record GooglePlacePhoto(string Name);
