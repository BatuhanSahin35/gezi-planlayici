using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.ExternalClients.GooglePlaces.Models;

namespace GeziPlanlayici.Api.ExternalClients.GooglePlaces;

// Henüz DI'ya kayıtlı değil (bkz. Program.cs / PlacesProvider:UseMock) — API key elde
// edilince appsettings.json'da "PlacesProvider:UseMock"u false yapmak, devreye almak için
// yeterli.
public class GooglePlacesProvider : IPlacesProvider
{
    // "places.id" field mask'te açıkça istenmese de yanıtta gelmez ve uygulamanın kimlik
    // (id) olarak kullandığı alan olduğundan burada zorunlu tutuluyor. Diğerleri talep
    // edildiği gibi minimal tutuldu: displayName (isim), formattedAddress, location,
    // rating, userRatingCount.
    // nextPageToken üst seviye (places. önekisiz) bir alan olduğundan field mask'te ayrıca
    // belirtilmesi gerekiyor — aksi halde yanıtta hiç dönmez ve sayfalama ilk sayfada kalır.
    private const string FieldMask =
        "places.id,places.displayName,places.formattedAddress,places.location," +
        "places.rating,places.userRatingCount,places.photos,nextPageToken";

    private const string NoOpeningHoursMessage = "Açılış saatleri bilgisi mevcut değil";

    // Text Search tek istekte en fazla 20 sonuç veriyor (API'nin sabit üst sınırı, bizim
    // seçimimiz değil) — örtük bir varsayılana güvenmemek için açıkça yazıyoruz.
    private const int PageSize = 20;

    // PageSize × PageCount = havuz büyüklüğü (bkz. RecommendationLimits.MaxResults ile aynı
    // tutulmalı). 2 sayfa (40 sonuç), tek sayfadan (20) daha geniş bir seçim havuzu sağlarken
    // 3 sayfaya (60) kıyasla kullanıcıya daha az kalabalık gelir — bilinçli bir orta nokta.
    private const int PageCount = 2;

    // Google, yeni verilen bir nextPageToken'ın issue edildikten hemen sonra henüz geçerli
    // olmayabileceğini belgeliyor; art arda sayfa isteklerinde bu kısa gecikmeyi bekliyoruz.
    private static readonly TimeSpan NextPageDelay = TimeSpan.FromSeconds(2);

    // "En iyi" iddiasının bir tabanı olsun diye düşük puanlı yerleri baştan eliyoruz.
    private const double MinRating = 4.0;

    // Bilinen şehirler için regionCode ipucu (Google'ın sonuç önceliklendirmesini ve adres
    // formatını o ülkeye göre ayarlaması için) — desteklenmeyen bir şehir gelirse regionCode
    // boş bırakılır, filtre uygulanmaz (yanlış ülkeye yanlı sonuç vermektense hiç vermemek
    // tercih edildi). Anahtarlar CityKeyNormalizer ile normalize edilir (bkz. o dosyadaki not).
    private static readonly IReadOnlyDictionary<string, string> KnownCityRegionCodes =
        new Dictionary<string, string>
        {
            [CityKeyNormalizer.Normalize("Roma")] = "IT",
            [CityKeyNormalizer.Normalize("Barselona")] = "ES",
            [CityKeyNormalizer.Normalize("İstanbul")] = "TR",
        };

    // Genel "{şehir} gezilecek yerler" metin araması, Google'ın metne-alaka sıralaması yüzünden
    // bazı çok bilinen yerleri hiç döndürmeyebiliyor (Fethiye'de Ölüdeniz/Kelebekler Vadisi/
    // Saklıkent/Babadağ ile doğrudan Google Places API'ye ham istekle doğrulandı — bu yerler
    // "beach"/"national_park"/"hiking_area" gibi tiplerde kayıtlı ve genel sorguda düşük
    // sıralanıyorlar, includedType filtresinden bağımsız bir sorun). Burada listelenen yerler,
    // genel aramaya ek olarak adlarıyla ayrı ayrı aranıp sonuç havuzuna eklenir — böylece hangi
    // tipte kayıtlı olurlarsa olsunlar kullanıcıya mutlaka gösterilirler. Şimdilik yalnızca bu
    // sorunun gözlemlendiği Fethiye için dolduruldu; aynı belirtiyi gösteren başka bir şehir
    // bulunursa aynı şekilde eklenebilir.
    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> MustIncludeAttractions =
        new Dictionary<string, IReadOnlyList<string>>
        {
            [CityKeyNormalizer.Normalize("Fethiye")] =
                ["Ölüdeniz", "Kelebekler Vadisi", "Saklıkent Kanyonu", "Babadağ"],
        };

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        // regionCode bilinmeyen şehirlerde null kalıyor; Google'a "regionCode": null
        // göndermek yerine alanı tamamen çıkarıyoruz.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<GooglePlacesProvider> _logger;

    public GooglePlacesProvider(HttpClient httpClient, ILogger<GooglePlacesProvider> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AttractionDto>> SearchAttractionsAsync(string city, CancellationToken cancellationToken = default)
    {
        // includedType kasıtlı olarak verilmiyor: "tourist_attraction" ile denendiğinde (strict
        // olsun olmasın) Fethiye gibi doğa ağırlıklı destinasyonlarda Ölüdeniz, Kelebekler
        // Vadisi, Saklıkent gibi en bilinen yerler tamamen kayboluyordu — Google'da bunlar
        // "beach"/"national_park"/"hiking_area" gibi başka tiplerde kayıtlı ve tek bir tipe
        // sabitlenince devre dışı kalıyorlar (doğrudan Google Places API'ye ham istekle
        // doğrulandı). Serbest metin sorgusu ("gezilecek yerler") zaten yeterince yönlendirici;
        // kaliteyi minRating koruyor.
        var places = await SearchPlacesAsync(city, $"{city} gezilecek yerler", includedType: null, cancellationToken);
        var withMustIncludes = await AddMustIncludeAttractionsAsync(city, places, cancellationToken);
        return withMustIncludes.Select(MapToAttraction).ToList();
    }

    // MustIncludeAttractions'ta tanımlıysa, o şehir için mutlaka gösterilmesi istenen yerleri
    // adlarıyla ayrı ayrı arayıp (genel aramada zaten varsa tekrar eklemeden) listenin başına
    // ekler — kullanıcı bunları sıralamaya güvenmeden ilk bakışta görsün diye.
    private async Task<IReadOnlyList<GooglePlace>> AddMustIncludeAttractionsAsync(
        string city, IReadOnlyList<GooglePlace> places, CancellationToken cancellationToken)
    {
        if (!MustIncludeAttractions.TryGetValue(CityKeyNormalizer.Normalize(city), out var mustSeeNames))
        {
            return places;
        }

        var knownIds = places.Select(place => place.Id).ToHashSet();
        var mustSeePlaces = new List<GooglePlace>();

        foreach (var name in mustSeeNames)
        {
            var (matches, _) = await FetchPageAsync(
                $"{name} {city}", includedType: null, regionCode: null, pageToken: null, cancellationToken);

            // En alakalı (ilk) eşleşmeyi al — burada amaç bilinen, tekil bir yeri bulmak,
            // yeni bir arama havuzu oluşturmak değil.
            var bestMatch = matches.FirstOrDefault();
            if (bestMatch is not null && knownIds.Add(bestMatch.Id))
            {
                mustSeePlaces.Add(bestMatch);
            }
        }

        return [.. mustSeePlaces, .. places];
    }

    public async Task<IReadOnlyList<RestaurantDto>> SearchRestaurantsAsync(string city, CancellationToken cancellationToken = default)
    {
        var places = await SearchPlacesAsync(
            city, $"{city} en iyi restoranlar", includedType: "restaurant", cancellationToken);
        return places.Select(MapToRestaurant).ToList();
    }

    private async Task<IReadOnlyList<GooglePlace>> SearchPlacesAsync(
        string city, string textQuery, string? includedType, CancellationToken cancellationToken)
    {
        KnownCityRegionCodes.TryGetValue(CityKeyNormalizer.Normalize(city), out var regionCode);

        var places = new List<GooglePlace>();
        string? pageToken = null;

        for (var page = 0; page < PageCount; page++)
        {
            var (pagePlaces, nextPageToken) = await FetchPageAsync(
                textQuery, includedType, regionCode, pageToken, cancellationToken);
            places.AddRange(pagePlaces);

            if (nextPageToken is null)
            {
                // Google'ın bu sorgu için verecek başka sonucu kalmadı — hedef sayfa sayısına
                // ulaşmasak bile beklemenin/tekrar denemenin anlamı yok.
                break;
            }

            pageToken = nextPageToken;

            if (page < PageCount - 1)
            {
                await Task.Delay(NextPageDelay, cancellationToken);
            }
        }

        // Text Search'ün rankPreference'ı yalnızca RELEVANCE/DISTANCE destekler; Nearby
        // Search'teki gibi bir POPULARITY seçeneği yok. "En bilindik" sıralamasını burada,
        // elimizdeki en güvenilir bilinirlik göstergesiyle (yorum sayısı) kendimiz yapıyoruz.
        return places.OrderByDescending(place => place.UserRatingCount ?? 0).ToList();
    }

    private async Task<(IReadOnlyList<GooglePlace> Places, string? NextPageToken)> FetchPageAsync(
        string textQuery, string? includedType, string? regionCode, string? pageToken,
        CancellationToken cancellationToken)
    {
        // "./" öneki gerekli: BaseAddress'e göre relative resolve edilmesi için — aksi halde
        // ":" karakteri "places" bir URI şeması sanılıp ("places://...") isteği kırar.
        using var request = new HttpRequestMessage(HttpMethod.Post, "./places:searchText")
        {
            Content = JsonContent.Create(
                new
                {
                    textQuery,
                    languageCode = "tr",
                    regionCode,
                    pageSize = PageSize,
                    // Sonraki sayfa isteklerinde de ilk istekle aynı gövde gönderilir, sadece
                    // pageToken eklenir — Google'ın belgelediği sayfalama şekli budur.
                    pageToken,
                    // includedType opsiyonel: restoranlarda "restaurant" ile gönderiliyor,
                    // mekanlarda hiç gönderilmiyor (bkz. SearchAttractionsAsync'teki not) — null
                    // olunca JsonOptions'ın WhenWritingNull ayarı alanı gövdeden tamamen çıkarır.
                    includedType,
                    minRating = MinRating,
                },
                options: JsonOptions),
        };
        request.Headers.Add("X-Goog-FieldMask", FieldMask);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Google Places API isteği başarısız oldu: {StatusCode} {Body}", response.StatusCode, body);
            throw new GooglePlacesApiException(response.StatusCode, ExtractErrorMessage(body));
        }

        var payload = JsonSerializer.Deserialize<PlacesSearchResponse>(body, JsonOptions);
        return (payload?.Places ?? [], payload?.NextPageToken);
    }

    private static string ExtractErrorMessage(string responseBody)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBody);
            if (document.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message))
            {
                return message.GetString() ?? "Google Places API hatası.";
            }
        }
        catch (JsonException)
        {
            // Beklenmeyen bir gövde formatı — ham içerikle devam edilir.
        }

        return responseBody;
    }

    // Neighborhood boş kalıyor: field mask'te addressComponents istenmediği için (spec/talep
    // gereği minimal tutuldu) semt bilgisini çıkaracak bir kaynak yok. Description yerine,
    // elimizdeki tek adres verisi olan formattedAddress kullanılıyor.
    private static AttractionDto MapToAttraction(GooglePlace place) => new(
        Id: place.Id,
        Name: place.DisplayName?.Text ?? string.Empty,
        Neighborhood: string.Empty,
        Description: place.FormattedAddress ?? string.Empty,
        OpenInfo: NoOpeningHoursMessage,
        Lat: place.Location?.Latitude ?? 0,
        Lng: place.Location?.Longitude ?? 0,
        PhotoUrl: BuildPhotoUrl(place));

    private static RestaurantDto MapToRestaurant(GooglePlace place) => new(
        Id: place.Id,
        Name: place.DisplayName?.Text ?? string.Empty,
        Neighborhood: string.Empty,
        Rating: place.Rating ?? 0,
        ReviewCount: (place.UserRatingCount ?? 0).ToString(CultureInfo.InvariantCulture),
        Description: place.FormattedAddress ?? string.Empty,
        Lat: place.Location?.Latitude ?? 0,
        Lng: place.Location?.Longitude ?? 0,
        PhotoUrl: BuildPhotoUrl(place));

    // API key'i frontend'e sızdırmamak için doğrudan Google'ın foto URL'sini değil, kendi
    // PhotosController'ımızın (bkz. Controllers/PhotosController.cs) yolunu döndürüyoruz —
    // o, isteği API key'i kendi ekleyerek Google'a proxy'ler.
    private static string? BuildPhotoUrl(GooglePlace place)
    {
        var photoName = place.Photos?.FirstOrDefault()?.Name;
        return photoName is null ? null : $"/api/photos?name={Uri.EscapeDataString(photoName)}";
    }
}
