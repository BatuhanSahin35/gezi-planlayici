namespace GeziPlanlayici.Api.Services.Clustering;

// Kümelenecek herhangi bir öğeyi (attraction, restoran, ...) coğrafi konumuna etiketler —
// kümeleyici, öğenin kendisiyle ilgilenmez, sadece Lat/Lng'sini kullanır.
public sealed record GeoPoint<T>(T Item, double Lat, double Lng);
