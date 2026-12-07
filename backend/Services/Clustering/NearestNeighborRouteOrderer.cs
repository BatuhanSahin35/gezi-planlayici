namespace GeziPlanlayici.Api.Services.Clustering;

// Önce klasik açgözlü (greedy) en-yakın-komşu sezgiselliğiyle bir başlangıç rotası kurar, sonra
// 2-opt ile iyileştirir. Sadece en-yakın-komşu tek başına yetersiz kalabiliyor: açgözlü seçim
// yüzünden geride kalan tek bir uzak nokta en sona bırakılıp rotanın sonunda uzun bir sıçrama
// yapabiliyor (gözlemlendi — bkz. 2-opt'un çözdüğü örnek). 2-opt bu tür "unutulmuş nokta"
// sıçramalarını, rotadaki iki kenarı çıkarıp aralarını ters çevirerek dener; toplam mesafe
// kısalıyorsa kabul eder.
public class NearestNeighborRouteOrderer : IRouteOrderer
{
    // 2-opt'un artık iyileşme bulamadığı (yakınsadığı) durumda sonsuz döngüye girmemesi için
    // üst sınır — pratikte şehir ölçeğinde (≤15 nokta/gün) birkaç geçişte yakınsıyor.
    private const int MaxTwoOptPasses = 50;

    public List<T> Order<T>(List<T> items) where T : IGeoLocated
    {
        if (items.Count <= 2)
        {
            // 0 veya 1 noktada sıralanacak bir şey yok; 2 noktada tek olası sıra zaten budur.
            return items;
        }

        var route = NearestNeighborOrder(items);
        ImproveWithTwoOpt(route);
        return route;
    }

    private static List<T> NearestNeighborOrder<T>(List<T> items) where T : IGeoLocated
    {
        // Otelin konumu elimizde olmadığından (TripInput sadece otel adını tutuyor,
        // koordinatını değil) başlangıç noktası olarak listedeki ilk öğe kullanılıyor.
        var remaining = new List<T>(items);
        var ordered = new List<T>(items.Count) { remaining[0] };
        remaining.RemoveAt(0);

        while (remaining.Count > 0)
        {
            var current = ordered[^1];
            var nearestIndex = 0;
            var nearestDistance = double.MaxValue;

            for (var i = 0; i < remaining.Count; i++)
            {
                var distance = GeoMath.SquaredDistance(current.Lat, current.Lng, remaining[i].Lat, remaining[i].Lng);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestIndex = i;
                }
            }

            ordered.Add(remaining[nearestIndex]);
            remaining.RemoveAt(nearestIndex);
        }

        return ordered;
    }

    // Açık bir yol üzerinde (kapalı tur değil — rota otelde başlayıp otelde bitmiyor, sadece
    // günün kendi noktaları arasında) çalışan standart 2-opt. [i..j] segmentini ters çevirmenin
    // maliyetini, sadece sınırdaki iki kenara (segmentin öncesi/sonrası) bakarak hesaplıyor —
    // segment içi kenarlar ters çevrildiğinde aynı uzunlukta kalır, yeniden hesaplamaya gerek yok.
    private static void ImproveWithTwoOpt<T>(List<T> route) where T : IGeoLocated
    {
        for (var pass = 0; pass < MaxTwoOptPasses; pass++)
        {
            var improved = false;

            for (var i = 0; i < route.Count - 1; i++)
            {
                for (var j = i + 1; j < route.Count; j++)
                {
                    if (TryReverseIfShorter(route, i, j))
                    {
                        improved = true;
                    }
                }
            }

            if (!improved)
            {
                break;
            }
        }
    }

    private static bool TryReverseIfShorter<T>(List<T> route, int i, int j) where T : IGeoLocated
    {
        var hasBefore = i > 0;
        var hasAfter = j < route.Count - 1;

        var currentCost =
            (hasBefore ? Distance(route[i - 1], route[i]) : 0) +
            (hasAfter ? Distance(route[j], route[j + 1]) : 0);

        var newCost =
            (hasBefore ? Distance(route[i - 1], route[j]) : 0) +
            (hasAfter ? Distance(route[i], route[j + 1]) : 0);

        if (newCost >= currentCost)
        {
            return false;
        }

        route.Reverse(i, j - i + 1);
        return true;
    }

    private static double Distance<T>(T a, T b) where T : IGeoLocated
        => GeoMath.Distance(a.Lat, a.Lng, b.Lat, b.Lng);
}
