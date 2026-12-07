namespace GeziPlanlayici.Api.ExternalClients;

// AttractionDto/RestaurantDto.PhotoUrl'ün gösterdiği fotoğraf baytlarını getiren soyutlama.
// Google Places'in foto kaynak kimliği (place.Photos[].Name) API key gerektiren ayrı bir
// isteğe ihtiyaç duyduğundan, IPlacesProvider'dan bilinçli olarak ayrı tutuldu (SRP) —
// PhotosController bu arayüze bağlıdır, somut sağlayıcıya değil (DIP).
public interface IPlacePhotoProvider
{
    Task<PlacePhoto?> GetPhotoAsync(string photoName, int maxWidthPx, CancellationToken cancellationToken = default);
}
