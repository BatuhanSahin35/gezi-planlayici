namespace GeziPlanlayici.Api.Services.Clustering;

public interface IDayClusterer
{
    // Her zaman `days` uzunluğunda bir liste döner (nokta sayısı days'ten azsa fazla günler
    // boş kalır). Kümeler, girdi sırasına göre değil coğrafi konumlarına (batıdan doğuya) göre
    // sıralanıp gün 1..N'e atanır.
    IReadOnlyList<List<T>> ClusterByDay<T>(IReadOnlyList<GeoPoint<T>> points, int days);
}
