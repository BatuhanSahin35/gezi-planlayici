namespace GeziPlanlayici.Api.Models;

// Google Places'ten çekilen mekan verisinin yerel (SQLite) önbelleği. Amaç, aynı şehir için
// tekrar eden aramalarda API'ye her seferinde gitmemek — MockPlacesProvider/GooglePlacesProvider
// çağrılarının sonucu buraya yazılıp FetchedAt ile ne zaman alındığı takip edilebilir.
public class Place
{
    public int Id { get; set; }

    // NormalizeCityKey (bkz. MockPlacesProvider) ile aynı kurala göre küçük harfe indirgenmiş
    // şehir anahtarı; şehir bazlı sorgularda Türkçe İ/I/ı uyuşmazlığını önlemek için.
    public required string City { get; set; }

    public required string Name { get; set; }

    public required string FormattedAddress { get; set; }

    public double? Rating { get; set; }

    public int? UserRatingCount { get; set; }

    // Google'ın currentOpeningHours yapısı serbest biçimli olduğundan, ayrı bir tabloya
    // normalize etmek yerine JSON olarak saklanıyor.
    public string? OpeningHoursJson { get; set; }

    public required PlaceType Type { get; set; }

    public DateTime FetchedAt { get; set; }

    // AttractionDto/RestaurantDto'nun tam serileştirilmiş hâli. Yukarıdaki alanlar (Name,
    // Rating...) sorgulanabilirlik için var; ancak DTO'ları kayıpsız geri üretmek için gereken
    // Lat/Lng, Description gibi alanları tek tek sütunlaştırmak yerine burada JSON olarak
    // saklıyoruz — bkz. CachingPlacesProvider.
    public required string PayloadJson { get; set; }
}
