namespace GeziPlanlayici.Api.Services.Clustering;

// Şehir ölçeğindeki mesafe karşılaştırmaları için düzlemsel (haversine değil) öklid mesafesi
// yeterli bir yaklaşıklık — bilinçli bir sadeleştirme (bkz. KMeansDayClusterer'daki aynı not).
// Karşılaştırma amaçlı kullanıldığından karekök alınmıyor (SquaredDistance sıralama için yeterli).
internal static class GeoMath
{
    public static double SquaredDistance(double lat1, double lng1, double lat2, double lng2)
    {
        var dLat = lat1 - lat2;
        var dLng = lng1 - lng2;
        return (dLat * dLat) + (dLng * dLng);
    }

    // Tek bir çifti diğerine göre "en yakın mı" diye kıyaslarken SquaredDistance yeterli (karekök
    // alma sırayı değiştirmez). Ama birden fazla mesafeyi TOPLAYIP karşılaştırmak gerektiğinde
    // (örn. NearestNeighborRouteOrderer'daki 2-opt: iki kenarın toplam uzunluğunu başka iki
    // kenarınkiyle kıyaslıyor) kareli mesafelerin toplamı gerçek mesafelerin toplamıyla aynı
    // sırayı vermez — bu yüzden orada gerçek (kareköklü) mesafe gerekli.
    public static double Distance(double lat1, double lng1, double lat2, double lng2)
        => Math.Sqrt(SquaredDistance(lat1, lng1, lat2, lng2));

    public static (double Lat, double Lng) Centroid<T>(IReadOnlyCollection<T> points) where T : IGeoLocated
    {
        if (points.Count == 0)
        {
            return (0, 0);
        }

        return (points.Average(p => p.Lat), points.Average(p => p.Lng));
    }
}
