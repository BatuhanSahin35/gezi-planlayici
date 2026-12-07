# Gezi Planlayıcı

Bir şehirde gezilecek yerleri ve yeme-içme duraklarını adım adım seçtirip, coğrafi yakınlığa göre
günlere dağıtan bir gezi planlama uygulaması. Katı saatlik çizelgeler yerine gün bazlı esnek planlar
üretir ve her günün rotasını Google Maps'te tek tıkla açar.

## Özellikler

- **Adım adım sihirbaz:** şehir, gün sayısı ve konaklama noktası → gezilecek yerler → restoranlar → plan
- **Mekan kartları:** semt rozeti, kısa açıklama, çalışma saatleri, Google puanı ve yorum sayısı
- **Akıllı gün dağıtımı:** seçilen noktalar k-means ile günlere kümelenir, günler arasında dengelenir ve
  her gün içinde en yakın komşu yöntemiyle ziyaret sırası belirlenir
- **Google Maps rotası:** otelden başlayıp otelde biten yürüyüş rotası
- **Mock / gerçek veri:** API anahtarı olmadan hazır verilerle çalışır; tek bir ayarla Google Places
  API'ye geçer
- **Önbellek:** Places sonuçları SQLite'ta önbelleğe alınır

## Teknolojiler

| Katman   | Teknoloji |
|----------|-----------|
| Backend  | ASP.NET Core Web API (.NET 9), Entity Framework Core + SQLite, Swagger |
| Frontend | React 19, TypeScript, Vite |
| Veri     | Google Places API (New), geliştirmede mock sağlayıcı |

## Proje Yapısı

```
gezi-planlayici/
├── backend/    # ASP.NET Core Web API (GeziPlanlayici.Api)
│   ├── Controllers/       # api/[controller] uçları
│   ├── Services/          # iş mantığı + Clustering/ (gün dağıtımı)
│   ├── ExternalClients/   # IPlacesProvider: Mock/, GooglePlaces/, Caching/
│   ├── Repositories/      # EF Core veri erişimi
│   └── Migrations/
├── frontend/   # React + TypeScript (Vite)
│   └── src/
│       ├── components/    # sihirbaz adımları ve kartlar
│       ├── context/       # TripContext (sihirbaz durumu)
│       └── lib/api.ts     # tek fetch sarmalayıcısı
├── tests/      # GeziPlanlayici.Api.Tests (xUnit)
└── docs/       # proje spesifikasyonu
```

Backend katmanları tek yönlü bağımlıdır: `Controllers → Services → ExternalClients`. Her katman bir
öncekinin somut sınıfına değil, arayüzüne bağlıdır.

## Kurulum

### Gereksinimler

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) ve npm

### 1. Backend

```bash
cd backend
dotnet run --launch-profile http     # http://localhost:5094
```

SQLite veritabanı (`gezi.db`) ilk açılışta otomatik oluşturulur; bekleyen migration'lar her açılışta
uygulanır.

Swagger arayüzü geliştirme ortamında http://localhost:5094/swagger adresinde açılır.

> Klasörde `.csproj` dosyasının yanında bir `.sln` de varsa komutlara
> `--project GeziPlanlayici.Api.csproj` ekleyin.

### 2. Frontend

```bash
cd frontend
npm install
npm run dev                          # http://localhost:5173
```

Vite geliştirme sunucusu `/api/*` isteklerini backend'e yönlendirir; ayrıca bir CORS ayarı gerekmez.

## Mock Veri ve Google Places API

Varsayılan olarak (`PlacesProvider:UseMock: true`) uygulama **Roma**, **Barselona** ve **İstanbul** için
hazır verilerle çalışır; API anahtarı gerekmez. Diğer şehirler boş liste döner.

Gerçek Google Places verisine geçmek için:

1. `backend/appsettings.json` içinde `PlacesProvider:UseMock` değerini `false` yapın.
2. API anahtarını **user secrets** ile tanımlayın (asla `appsettings*.json` içine yazmayın):

   ```bash
   cd backend
   dotnet user-secrets set "GooglePlaces:ApiKey" "<API_KEY>"
   ```

Google tarafındaki hatalar (geçersiz anahtar, kota vb.) `502` durum kodlu bir `ProblemDetails` yanıtına
dönüştürülür.

## API

| Metot | Uç | Açıklama |
|-------|----|----------|
| `GET`  | `/api/attractions?city={şehir}` | Şehirdeki gezilecek yerler |
| `GET`  | `/api/restaurants?city={şehir}` | Şehirdeki restoranlar |
| `POST` | `/api/trips/plan` | Seçilen mekanları günlere dağıtır, gün planlarını döner |
| `GET`  | `/api/photos?name={fotoğraf}&maxWidthPx={genişlik}` | Mekan fotoğrafı (yalnızca gerçek API modunda) |

## Komutlar

| Konum | Komut | Açıklama |
|-------|-------|----------|
| `backend/`  | `dotnet build` | Derleme |
| `backend/`  | `dotnet run --launch-profile https` | HTTPS ile çalıştırma (`dotnet dev-certs https --trust` gerekir) |
| `tests/GeziPlanlayici.Api.Tests/` | `dotnet test` | Backend birim + entegrasyon testleri (xUnit) |
| `frontend/` | `npm run build` | Tip kontrolü + üretim derlemesi |
| `frontend/` | `npm run lint` | ESLint |
