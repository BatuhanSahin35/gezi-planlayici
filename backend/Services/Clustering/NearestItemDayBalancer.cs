namespace GeziPlanlayici.Api.Services.Clustering;

public class NearestItemDayBalancer : IDayBalancer
{
    public void Balance<T>(List<List<T>> dayBuckets) where T : IGeoLocated
    {
        if (dayBuckets.Count <= 1)
        {
            return;
        }

        // Her adım en dolu günden en boş güne tam olarak bir öğe taşıyıp aradaki farkı 2
        // azaltır; bu yüzden döngü kendiliğinden yakınsar. Yine de bir mantık hatasına karşı
        // (bkz. KMeansDayClusterer.MaxIterations'daki aynı savunmacı yaklaşım) üst sınır koyuyoruz.
        var maxIterations = Math.Max(1, dayBuckets.Sum(bucket => bucket.Count) * 2);

        for (var iteration = 0; iteration < maxIterations; iteration++)
        {
            var maxIndex = IndexOfExtreme(dayBuckets, findMax: true);
            var minIndex = IndexOfExtreme(dayBuckets, findMax: false);

            if (dayBuckets[maxIndex].Count - dayBuckets[minIndex].Count <= 1)
            {
                break;
            }

            var itemToMove = dayBuckets[minIndex].Count > 0
                ? NearestTo(dayBuckets[maxIndex], GeoMath.Centroid(dayBuckets[minIndex]))
                : FarthestFromOwnCentroid(dayBuckets[maxIndex]);

            dayBuckets[maxIndex].Remove(itemToMove);
            dayBuckets[minIndex].Add(itemToMove);
        }
    }

    public void EnsureMinimumPerDay<T>(
        List<List<T>> dayBuckets, int minimumPerDay, IReadOnlyList<(double Lat, double Lng)> dayReferencePoints)
        where T : IGeoLocated
    {
        for (var day = 0; day < dayBuckets.Count; day++)
        {
            while (dayBuckets[day].Count < minimumPerDay)
            {
                if (!TryTakeNearestFromSurplusDay(dayBuckets, day, minimumPerDay, dayReferencePoints[day], out var item, out var donorDay))
                {
                    // Yeterli sayıda öğe yok (toplam < days * minimumPerDay) — bu gün minimumun
                    // altında kalır, en iyi çaba budur.
                    break;
                }

                dayBuckets[donorDay].Remove(item);
                dayBuckets[day].Add(item);
            }
        }
    }

    private static bool TryTakeNearestFromSurplusDay<T>(
        List<List<T>> dayBuckets, int targetDay, int minimumPerDay, (double Lat, double Lng) reference,
        out T item, out int donorDay)
        where T : IGeoLocated
    {
        item = default!;
        donorDay = -1;
        var bestDistance = double.MaxValue;

        for (var day = 0; day < dayBuckets.Count; day++)
        {
            if (day == targetDay || dayBuckets[day].Count <= minimumPerDay)
            {
                continue;
            }

            foreach (var candidate in dayBuckets[day])
            {
                var distance = GeoMath.SquaredDistance(candidate.Lat, candidate.Lng, reference.Lat, reference.Lng);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    item = candidate;
                    donorDay = day;
                }
            }
        }

        return donorDay != -1;
    }

    private static int IndexOfExtreme<T>(List<List<T>> dayBuckets, bool findMax)
    {
        var extremeIndex = 0;
        for (var i = 1; i < dayBuckets.Count; i++)
        {
            var isMoreExtreme = findMax
                ? dayBuckets[i].Count > dayBuckets[extremeIndex].Count
                : dayBuckets[i].Count < dayBuckets[extremeIndex].Count;

            if (isMoreExtreme)
            {
                extremeIndex = i;
            }
        }

        return extremeIndex;
    }

    private static T NearestTo<T>(List<T> items, (double Lat, double Lng) target) where T : IGeoLocated
        => items.MinBy(item => GeoMath.SquaredDistance(item.Lat, item.Lng, target.Lat, target.Lng))!;

    private static T FarthestFromOwnCentroid<T>(List<T> items) where T : IGeoLocated
    {
        var centroid = GeoMath.Centroid(items);
        return items.MaxBy(item => GeoMath.SquaredDistance(item.Lat, item.Lng, centroid.Lat, centroid.Lng))!;
    }
}
