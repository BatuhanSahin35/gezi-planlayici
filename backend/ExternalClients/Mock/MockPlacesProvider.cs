using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.ExternalClients;

namespace GeziPlanlayici.Api.ExternalClients.Mock;

// Google Places API anahtarı elde edilene kadar kullanılan geçici sağlayıcı. Sadece birkaç
// örnek şehir için elle yazılmış, gerçekçi veri döndürür; kapsam dışı bir şehir sorgulanırsa
// (gerçek API'nin "sonuç yok" davranışıyla tutarlı olarak) boş liste döner, hata fırlatmaz.
//
// Gerçek entegrasyona geçiş: appsettings.json'da "PlacesProvider:UseMock"u false yapın ve
// GooglePlaces:ApiKey'i tanımlayın (bkz. Program.cs) — bu sınıfa dokunmaya gerek yoktur.
public class MockPlacesProvider : IPlacesProvider
{
    private static readonly Dictionary<string, List<AttractionDto>> AttractionsByCity =
        new()
        {
            [CityKeyNormalizer.Normalize("Roma")] =
            [
                new AttractionDto(
                    "roma-colosseo", "Colosseo", "Monti",
                    "Antik Roma'nın ikonik amfitiyatrosu; gladyatör dövüşlerine ev sahipliği yapmıştı.",
                    "Pazartesi-Pazar: 09:00–19:00", 41.8902, 12.4922),
                new AttractionDto(
                    "roma-trevi", "Trevi Çeşmesi", "Trevi",
                    "18. yüzyıldan kalma barok üslupta ünlü çeşme; dilek tutup sikke atma geleneğiyle bilinir.",
                    "7/24 açık (dış mekan)", 41.9009, 12.4833),
                new AttractionDto(
                    "roma-vatikan-muzeleri", "Vatikan Müzeleri", "Vatikan",
                    "Michelangelo'nun Sistine Şapeli tavan freskleri dahil devasa bir sanat koleksiyonu.",
                    "Pazartesi-Cumartesi: 08:00–18:00, Pazar kapalı", 41.9065, 12.4536),
            ],
            [CityKeyNormalizer.Normalize("Barselona")] =
            [
                new AttractionDto(
                    "barselona-sagrada-familia", "Sagrada Família", "Eixample",
                    "Antoni Gaudí'nin tamamlanmamış başyapıtı; dünyaca ünlü bazilika.",
                    "Pazartesi-Pazar: 09:00–18:00", 41.4036, 2.1744),
                new AttractionDto(
                    "barselona-park-guell", "Park Güell", "Gràcia",
                    "Gaudí'nin renkli mozaikleriyle bezeli, şehre nefes kesen manzaralar sunan halka açık park.",
                    "Pazartesi-Pazar: 09:30–19:30", 41.4145, 2.1527),
                new AttractionDto(
                    "barselona-barri-gotic", "Gotik Mahalle (Barri Gòtic)", "Ciutat Vella",
                    "Dar taş sokakları ve ortaçağ mimarisiyle şehrin tarihi kalbi.",
                    "7/24 açık (dış mekan)", 41.3833, 2.1765),
            ],
            [CityKeyNormalizer.Normalize("İstanbul")] =
            [
                new AttractionDto(
                    "istanbul-ayasofya", "Ayasofya", "Sultanahmet",
                    "Bin yılı aşkın tarihiyle Bizans ve Osmanlı mirasını bir arada taşıyan simge yapı.",
                    "Pazartesi-Pazar: 09:00–19:00", 41.0086, 28.9802),
                new AttractionDto(
                    "istanbul-topkapi-sarayi", "Topkapı Sarayı", "Sultanahmet",
                    "Osmanlı padişahlarının yüzyıllar boyunca ikamet ettiği saray kompleksi.",
                    "Çarşamba hariç her gün: 09:00–18:00", 41.0115, 28.9834),
                new AttractionDto(
                    "istanbul-kapalicarsi", "Kapalıçarşı", "Beyazıt",
                    "Dünyanın en eski ve en büyük kapalı çarşılarından biri; binlerce dükkanıyla.",
                    "Pazartesi-Cumartesi: 09:00–19:00, Pazar kapalı", 41.0106, 28.9681),
            ],
        };

    private static readonly Dictionary<string, List<RestaurantDto>> RestaurantsByCity =
        new()
        {
            [CityKeyNormalizer.Normalize("Roma")] =
            [
                new RestaurantDto(
                    "roma-trattoria-nonna-rosa", "Trattoria Da Nonna Rosa", "Trastevere",
                    4.6, "2140", "Ev yapımı makarna ve geleneksel Roma mutfağı sunan samimi bir mekan.",
                    41.8896, 12.4692),
                new RestaurantDto(
                    "roma-pizzeria-il-forno", "Pizzeria Il Forno di Marco", "Monti",
                    4.4, "980", "Odun ateşinde pişen ince hamur pizzalarıyla bilinen mahalle fırını.",
                    41.8947, 12.4880),
                new RestaurantDto(
                    "roma-osteria-del-ghetto", "Osteria Del Ghetto", "Ghetto Ebraico",
                    4.7, "1560", "Roma-Yahudi mutfağının klasiklerini sunan tarihi bir osteria.",
                    41.8925, 12.4772),
            ],
            [CityKeyNormalizer.Normalize("Barselona")] =
            [
                new RestaurantDto(
                    "barselona-bar-rambla-tapas", "Bar Rambla Tapas", "El Raval",
                    4.3, "1320", "Geleneksel İspanyol tapaslarını uygun fiyata sunan hareketli bir bar.",
                    41.3809, 2.1699),
                new RestaurantDto(
                    "barselona-can-marina", "Can Marina Paella House", "Barceloneta",
                    4.5, "1875", "Deniz manzaralı, otantik deniz mahsulü paellasıyla ünlü restoran.",
                    41.3807, 2.1898),
                new RestaurantDto(
                    "barselona-el-raco-gotic", "El Racó Gòtic", "Barri Gòtic",
                    4.6, "940", "Gotik Mahalle'nin ara sokaklarında saklı, Katalan mutfağı sunan küçük bir mekan.",
                    41.3828, 2.1759),
            ],
            [CityKeyNormalizer.Normalize("İstanbul")] =
            [
                new RestaurantDto(
                    "istanbul-bogaz-manzarali", "Boğaz Manzaralı Balık Sofrası", "Ortaköy",
                    4.5, "2310", "Boğaz manzarası eşliğinde taze balık ve meze sunan restoran.",
                    41.0475, 29.0271),
                new RestaurantDto(
                    "istanbul-kadikoy-meyhanesi", "Kadıköy Meyhanesi", "Kadıköy",
                    4.6, "1680", "Anadolu yakasının canlı sokaklarında geleneksel meyhane kültürü.",
                    40.9905, 29.0277),
                new RestaurantDto(
                    "istanbul-sultanahmet-lezzet-duragi", "Sultanahmet Lezzet Durağı", "Sultanahmet",
                    4.2, "3025", "Turistik bölgede geleneksel Osmanlı-Türk mutfağı sunan popüler bir durak.",
                    41.0058, 28.9769),
            ],
        };

    public Task<IReadOnlyList<AttractionDto>> SearchAttractionsAsync(string city, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<AttractionDto> result = AttractionsByCity.TryGetValue(CityKeyNormalizer.Normalize(city), out var attractions)
            ? attractions
            : [];

        return Task.FromResult(result);
    }

    public Task<IReadOnlyList<RestaurantDto>> SearchRestaurantsAsync(string city, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RestaurantDto> result = RestaurantsByCity.TryGetValue(CityKeyNormalizer.Normalize(city), out var restaurants)
            ? restaurants
            : [];

        return Task.FromResult(result);
    }
}
