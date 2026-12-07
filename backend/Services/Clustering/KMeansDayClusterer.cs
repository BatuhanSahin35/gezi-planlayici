namespace GeziPlanlayici.Api.Services.Clustering;

// spec.md'nin istediği "basit bir kümeleme (nearest-neighbor / k-means benzeri)": şehir
// ölçeğindeki mesafeler için düzlemsel (haversine değil) öklid mesafesi yeterli bir yaklaşıklık —
// bilinçli bir sadeleştirme. Rastgelelik yok: aynı girdi her zaman aynı sonucu üretir.
public class KMeansDayClusterer : IDayClusterer
{
    private const int MaxIterations = 20;

    public IReadOnlyList<List<T>> ClusterByDay<T>(IReadOnlyList<GeoPoint<T>> points, int days)
    {
        if (days < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "En az 1 gün olmalıdır.");
        }

        var result = new List<List<T>>(days);
        for (var i = 0; i < days; i++)
        {
            result.Add([]);
        }

        if (points.Count == 0)
        {
            return result;
        }

        var clusterCount = Math.Min(days, points.Count);
        var centroids = SeedCentroids(points, clusterCount);
        var assignments = new int[points.Count];

        for (var iteration = 0; iteration < MaxIterations; iteration++)
        {
            var changed = AssignToNearestCentroid(points, centroids, assignments);
            RecomputeCentroids(points, assignments, centroids);

            if (!changed && iteration > 0)
            {
                break;
            }
        }

        // Kümeleri batıdan doğuya (centroid boylamına göre) sıralayıp gün 1..clusterCount'a ata
        // — komşu semtlerin ardışık günlere düşme ihtimalini artıran kozmetik bir dokunuş.
        var clusterOrder = Enumerable.Range(0, clusterCount)
            .OrderBy(cluster => centroids[cluster].Lng)
            .ToArray();

        for (var day = 0; day < clusterCount; day++)
        {
            var cluster = clusterOrder[day];
            for (var i = 0; i < points.Count; i++)
            {
                if (assignments[i] == cluster)
                {
                    result[day].Add(points[i].Item);
                }
            }
        }

        return result;
    }

    private static (double Lat, double Lng)[] SeedCentroids<T>(IReadOnlyList<GeoPoint<T>> points, int k)
    {
        // Deterministik seed: enleme göre sıralayıp k noktayı eşit aralıklarla seç.
        var sorted = points.OrderBy(p => p.Lat).ThenBy(p => p.Lng).ToArray();
        var centroids = new (double, double)[k];

        for (var i = 0; i < k; i++)
        {
            var index = k == 1 ? 0 : i * (sorted.Length - 1) / (k - 1);
            centroids[i] = (sorted[index].Lat, sorted[index].Lng);
        }

        return centroids;
    }

    private static bool AssignToNearestCentroid<T>(
        IReadOnlyList<GeoPoint<T>> points, (double Lat, double Lng)[] centroids, int[] assignments)
    {
        var changed = false;

        for (var i = 0; i < points.Count; i++)
        {
            var nearest = NearestCentroidIndex(points[i], centroids);
            if (assignments[i] != nearest)
            {
                assignments[i] = nearest;
                changed = true;
            }
        }

        return changed;
    }

    private static int NearestCentroidIndex<T>(GeoPoint<T> point, (double Lat, double Lng)[] centroids)
    {
        var best = 0;
        var bestDistance = double.MaxValue;

        for (var i = 0; i < centroids.Length; i++)
        {
            var distance = GeoMath.SquaredDistance(point.Lat, point.Lng, centroids[i].Lat, centroids[i].Lng);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    private static void RecomputeCentroids<T>(
        IReadOnlyList<GeoPoint<T>> points, int[] assignments, (double Lat, double Lng)[] centroids)
    {
        var sumLat = new double[centroids.Length];
        var sumLng = new double[centroids.Length];
        var count = new int[centroids.Length];

        for (var i = 0; i < points.Count; i++)
        {
            var cluster = assignments[i];
            sumLat[cluster] += points[i].Lat;
            sumLng[cluster] += points[i].Lng;
            count[cluster]++;
        }

        for (var c = 0; c < centroids.Length; c++)
        {
            // count==0: bu kümeye hiç nokta düşmedi, merkezi olduğu gibi bırak — sonraki
            // iterasyonda başka noktalar yakınına düşerse yeniden canlanabilir.
            if (count[c] > 0)
            {
                centroids[c] = (sumLat[c] / count[c], sumLng[c] / count[c]);
            }
        }
    }
}
