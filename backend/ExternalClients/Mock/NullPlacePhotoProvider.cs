namespace GeziPlanlayici.Api.ExternalClients.Mock;

// Mock modda hiçbir yer/restoranın PhotoUrl'ü olmadığından (MockPlacesProvider hiç
// ayarlamıyor) bu uca zaten istek gitmez; yine de IPlacePhotoProvider her koşulda DI'da
// kayıtlı olsun diye (PhotosController'ın constructor injection'ı hata vermesin) bir
// null-object sağlanıyor — IPlacesProvider için MockPlacesProvider'ın oynadığı role benzer.
public class NullPlacePhotoProvider : IPlacePhotoProvider
{
    public Task<PlacePhoto?> GetPhotoAsync(string photoName, int maxWidthPx, CancellationToken cancellationToken = default)
        => Task.FromResult<PlacePhoto?>(null);
}
