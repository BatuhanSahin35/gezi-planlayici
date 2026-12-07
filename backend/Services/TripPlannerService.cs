using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services.Clustering;

namespace GeziPlanlayici.Api.Services;

public class TripPlannerService : ITripPlannerService
{
    // Bir günün restoransız kalmasını önlemek için garanti edilen minimum restoran sayısı.
    private const int MinRestaurantsPerDay = 1;

    private readonly IAttractionService _attractionService;
    private readonly IRestaurantService _restaurantService;
    private readonly IDayClusterer _dayClusterer;
    private readonly IDayBalancer _dayBalancer;
    private readonly IRouteOrderer _routeOrderer;

    public TripPlannerService(
        IAttractionService attractionService,
        IRestaurantService restaurantService,
        IDayClusterer dayClusterer,
        IDayBalancer dayBalancer,
        IRouteOrderer routeOrderer)
    {
        _attractionService = attractionService;
        _restaurantService = restaurantService;
        _dayClusterer = dayClusterer;
        _dayBalancer = dayBalancer;
        _routeOrderer = routeOrderer;
    }

    public async Task<IReadOnlyList<DayPlanDto>> CreatePlanAsync(
        TripPlanRequestDto request, CancellationToken cancellationToken = default)
    {
        var days = Math.Max(1, request.Trip.Days);

        // Seçilen ID'lerin ait olduğu tam mekan bilgisini almak için şehrin tüm mekanları
        // yeniden çekilip ID'ye göre filtreleniyor (Services katmanı üzerinden — ExternalClients'a
        // doğrudan erişmiyoruz, DIP korunuyor).
        var cityAttractions = await _attractionService.GetAttractionsAsync(request.Trip.City, cancellationToken);
        var cityRestaurants = await _restaurantService.GetRestaurantsAsync(request.Trip.City, cancellationToken);

        var selectedAttractionIds = new HashSet<string>(request.SelectedAttractionIds);
        var selectedRestaurantIds = new HashSet<string>(request.SelectedRestaurantIds);

        var selectedAttractions = cityAttractions.Where(a => selectedAttractionIds.Contains(a.Id)).ToList();
        var selectedRestaurants = cityRestaurants.Where(r => selectedRestaurantIds.Contains(r.Id)).ToList();

        // 1) Gezilecek yerleri coğrafi yakınlığa göre kümele, sonra günler arası aşırı
        //    dengesizliği (bir gün tek mekanla kalırken başka bir günün mekanla dolup taşması
        //    gibi) azalt — bkz. IDayBalancer.
        var attractionPoints = selectedAttractions
            .Select(a => new GeoPoint<AttractionDto>(a, a.Lat, a.Lng))
            .ToList();
        var attractionsByDay = _dayClusterer.ClusterByDay(attractionPoints, days).ToList();
        _dayBalancer.Balance(attractionsByDay);

        // 2) Restoranları, o günün gezilecek yer merkezine en yakın güne ata — restoranlar
        //    böylece o günkü gezi bölgesiyle aynı bölgeden seçilmiş olur.
        var overallReference = GeoMath.Centroid<IGeoLocated>(
            [.. selectedAttractions.Cast<IGeoLocated>(), .. selectedRestaurants.Cast<IGeoLocated>()]);
        var dayReferencePoints = attractionsByDay
            .Select(day => day.Count > 0 ? GeoMath.Centroid(day) : overallReference)
            .ToList();

        var restaurantsByDay = AssignToNearestDay(selectedRestaurants, dayReferencePoints, days);

        // 3) Her günde en az bir restoran olmasını garanti et (bkz. MinRestaurantsPerDay) —
        //    fazlası olan günlerden, boş kalan güne en yakın restoranı taşı.
        _dayBalancer.EnsureMinimumPerDay(restaurantsByDay, MinRestaurantsPerDay, dayReferencePoints);

        var dayPlans = new List<DayPlanDto>(days);
        for (var i = 0; i < days; i++)
        {
            // 4) O günün mekanlarını/restoranlarını bir ziyaret sırasına diz — kümeleme
            //    (adım 1-3) sadece hangi mekanın hangi güne düştüğüne karar verdi, sırayı
            //    hesaplamadı. Frontend, Google Maps rota linkini bu sırayla kuruyor (bkz.
            //    lib/googleMaps.ts) — sıralama olmadan link gereksiz ileri-geri gidiyordu.
            var orderedAttractions = _routeOrderer.Order(attractionsByDay[i]);
            var orderedRestaurants = _routeOrderer.Order(restaurantsByDay[i]);

            dayPlans.Add(new DayPlanDto(
                DayNumber: i + 1,
                AreaFocus: DetermineAreaFocus(orderedAttractions, orderedRestaurants),
                Attractions: orderedAttractions,
                Restaurants: orderedRestaurants,
                // Google Maps URL'i backend'de değil frontend'de oluşturuluyor (spec.md,
                // Adım 4) — Türkçe karakter/boşluk encodeURIComponent'i orada uygulanıyor.
                GoogleMapsUrl: string.Empty));
        }

        return dayPlans;
    }

    // Her restoranı, coğrafi olarak en yakın referans noktasına (o günün gezilecek yer
    // merkezine) sahip güne atar — sabit referans noktalarına karşı tek geçişlik bir
    // en-yakın-merkez ataması (IDayClusterer'ın yaptığı yinelemeli k-means'ten farklı olarak,
    // burada merkezler zaten adım 1'de belirlendi).
    private static List<List<RestaurantDto>> AssignToNearestDay(
        List<RestaurantDto> restaurants, IReadOnlyList<(double Lat, double Lng)> dayReferencePoints, int days)
    {
        var result = new List<List<RestaurantDto>>(days);
        for (var i = 0; i < days; i++)
        {
            result.Add([]);
        }

        foreach (var restaurant in restaurants)
        {
            var nearestDay = 0;
            var bestDistance = double.MaxValue;

            for (var day = 0; day < days; day++)
            {
                var distance = GeoMath.SquaredDistance(
                    restaurant.Lat, restaurant.Lng, dayReferencePoints[day].Lat, dayReferencePoints[day].Lng);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearestDay = day;
                }
            }

            result[nearestDay].Add(restaurant);
        }

        return result;
    }

    private static string DetermineAreaFocus(List<AttractionDto> attractions, List<RestaurantDto> restaurants)
    {
        var neighborhoods = attractions.Select(a => a.Neighborhood)
            .Concat(restaurants.Select(r => r.Neighborhood))
            .Where(n => !string.IsNullOrWhiteSpace(n));

        return neighborhoods
            .GroupBy(n => n)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .FirstOrDefault() ?? string.Empty;
    }
}
