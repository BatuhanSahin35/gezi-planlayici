using GeziPlanlayici.Api.Models;

namespace GeziPlanlayici.Api.Repositories;

// City burada zaten normalize edilmiş (küçük harf, Türkçe İ/I/ı katlanmış) olarak beklenir —
// bkz. MockPlacesProvider.NormalizeCityKey ile aynı kural.
public interface IPlaceRepository
{
    Task<IReadOnlyList<Place>> GetByCityAsync(string city, PlaceType type, CancellationToken cancellationToken = default);

    // Verilen şehir+tür için önceki tüm kayıtları silip yenileriyle değiştirir. Sade bir
    // AddRangeAsync yerine bunu kullanıyoruz: aksi halde her cache-miss'te eski kayıtların
    // üstüne yenileri eklenir ve tablo sınırsız büyürdü.
    Task ReplaceForCityAsync(string city, PlaceType type, IEnumerable<Place> places, CancellationToken cancellationToken = default);
}
