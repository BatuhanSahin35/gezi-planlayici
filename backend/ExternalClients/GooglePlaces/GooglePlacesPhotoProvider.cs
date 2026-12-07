namespace GeziPlanlayici.Api.ExternalClients.GooglePlaces;

// Henüz DI'ya kayıtlı değil (bkz. Program.cs / PlacesProvider:UseMock) — GooglePlacesProvider
// ile aynı koşulda devreye girer.
public class GooglePlacesPhotoProvider(HttpClient httpClient, ILogger<GooglePlacesPhotoProvider> logger)
    : IPlacePhotoProvider
{
    public async Task<PlacePhoto?> GetPhotoAsync(string photoName, int maxWidthPx, CancellationToken cancellationToken = default)
    {
        // "./" öneki: BaseAddress'e göre relative resolve edilmesi için (bkz. GooglePlacesProvider'daki
        // ":" gotcha'sıyla aynı gerekçe). skipHttpRedirect göndermiyoruz; HttpClient varsayılan
        // olarak Google'ın döndürdüğü 302'yi takip edip asıl görüntü baytlarını (Google'ın
        // içerik CDN'inden) doğrudan getirir — ayrı bir JSON+ikinci istek adımına gerek kalmaz.
        var requestUri = $"./{photoName}/media?maxWidthPx={maxWidthPx}";

        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Google Places fotoğrafı alınamadı: {StatusCode} {PhotoName}", response.StatusCode, photoName);
            return null;
        }

        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "image/jpeg";
        return new PlacePhoto(content, contentType);
    }
}
