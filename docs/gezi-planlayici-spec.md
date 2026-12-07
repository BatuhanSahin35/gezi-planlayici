# Gezi Planlama Web Uygulaması — Proje Spesifikasyonu

## Mimari

- **Backend:** ASP.NET Core Web API (.NET 9) — `GeziPlanlayici.Api`
  - Google Places API çağrılarını backend yapar (API anahtarı frontend'e asla sızmaz).
  - SOLID prensiplerine uygun katman yapısı: Controller → Service → Repository/External Client.
- **Frontend:** React + TypeScript (Vite), Tailwind CSS, Lucide Icons
  - Saf bir SPA'dır; kendi sunucu tarafı route/API'si yoktur — tüm veri backend'in sunduğu API'lerden `fetch` ile çekilir. Geliştirmede Vite dev-server proxy'si (`/api/*` → backend) kullanılır, CORS de backend'de yapılandırılıdır (bkz. backend `Program.cs`).
- **İletişim:** Frontend, backend'e `fetch` ile REST çağrıları yapar (CORS backend'de yapılandırılacak).

### Uygulamanın temel felsefesi
Kullanıcıyı katı saatlik çizelgelere boğmadan; mekanları ve lezzet duraklarını adım adım seçtirip, gün bazlı coğrafi havuzlara (esnek planlara) dağıtmak ve Google Maps üzerinde tüm durakları topluca işaretlemektir.

---

## Backend — API Endpoint'leri (taslak)

```
GET  /api/attractions?city={city}         → Attraction[] döner (Google Places'ten çekilip DTO'ya map'lenir)
GET  /api/restaurants?city={city}         → Restaurant[] döner
POST /api/trips/plan                      → Seçilen mekan/restoran ID'lerini + gün sayısını alır,
                                             coğrafi yakınlığa göre günlere dağıtır, DayPlan[] döner
```

- `POST /api/trips/plan` içindeki gün dağıtım mantığı: seçilen noktaların enlem/boylamına göre basit bir
  kümeleme (nearest-neighbor / k-means benzeri) ile aynı semtteki/yakın mekanları aynı güne atar.
- Google Places API'den gelen `rating`, `user_ratings_total`, `opening_hours` alanları backend'de
  DTO'lara dönüştürülüp frontend'e o şekilde gönderilir — bu veriler tamamen gerçek/canlı API verisidir,
  statik/mock veri kullanılmaz.
- **Önemli kısıt:** Google Places API resmi olarak "yoğunluk / popüler saatler" (peak hours) verisini
  API alanı olarak sunmuyor. Bu bilgi sadece Google Maps arayüzünde görsel olarak gösteriliyor, herkese
  açık bir API'si yok. Bu yüzden `peakHours` alanı gerçek veriyle doldurulamaz — ya tamamen kaldırılmalı
  ya da "opening_hours" içindeki bilgiyle sınırlı tutulmalı (örn. sadece "açık/kapalı" ve çalışma saatleri).

---

## Frontend — Kullanıcı Akışı (User Flow)

### Adım 1: Temel Bilgiler (Giriş Sihirbazı)
- Şehir (Örn: Roma, Barselona, İstanbul)
- Kalınacak Gün Sayısı (Number input)
- Kalınacak Otel / Konaklama Noktası (Metin girdisi — adres olarak backend'e gidip geocode edilebilir)

### Adım 2: Gezilecek Yerler Seçimi (Attraction Cards)
- `/api/attractions?city=...` sonucundan gelen mekanlar kartlar halinde listelenir.
- Her kartta:
  - Mekan Adı & **Semt / Bölge Rozeti** (Badge, örn: `[Trastevere]`, `[Tarihi Yarımada]`)
  - Kısa Açıklama (1-2 cümle)
  - **Bilgi / İpuçları:** Açık olduğu günler/saatler (Places API `opening_hours` verisinden — gerçek veri).
    Yoğunluk/popüler saat bilgisi resmi API'de olmadığı için bu alan gösterilmiyor.
- Kullanıcı gitmek istediklerini kartlara tıklayarak seçer.

### Adım 3: Yeme - İçme Durakları Seçimi (Restaurant Cards)
- `/api/restaurants?city=...` sonucundan gelen restoranlar kartlar halinde listelenir.
- Her kartta:
  - Restoran Adı & **Semt / Bölge Rozeti**
  - **Google Puanı & Yorum Sayısı** (Örn: ⭐ 4.7 • 1.850+ yorum) — gerçek Places API verisi
  - Kısa Açıklama
- Kullanıcı beğendiği lezzet duraklarını seçer.

### Adım 4: Esnek Günlük Plan & Harita Çıktısı
- Seçilen ID'ler + gün sayısı `POST /api/trips/plan`'a gönderilir, `DayPlan[]` alınır.
- **Esnek Yapı:** Saatlik katı sıra YOKTUR. Her günün altında "Gezilecek Yerler Havuzu" ve
  "Lezzet Durakları Havuzu" olarak listelenir.
- **Google Maps İşaretleme Butonu:** Her günün altında "Günün Noktalarını Haritada Aç" butonu.
  URL, backend'den gelen adres/koordinat bilgisiyle **frontend'de** oluşturulur:

  ```ts
  function buildMapsUrl(hotel: string, points: string[]): string {
    const origin = encodeURIComponent(hotel);
    const waypoints = points.map(encodeURIComponent).join('|');
    return `https://www.google.com/maps/dir/?api=1&origin=${origin}&destination=${origin}&waypoints=${waypoints}`;
  }
  ```
  > Not: Türkçe karakter/boşluk içeren adres ve mekan isimleri mutlaka `encodeURIComponent` ile
  > kodlanmalı, aksi halde URL bozulur.

---

## TypeScript Veri Modelleri (Frontend)

```typescript
export interface TripInput {
  city: string;
  days: number;
  hotel: string;
}

export interface Attraction {
  id: string;
  name: string;
  neighborhood: string;
  description: string;
  openInfo: string; // Google Places opening_hours verisinden
  lat: number;
  lng: number;
}

export interface Restaurant {
  id: string;
  name: string;
  neighborhood: string;
  rating: number; // Google Places rating verisinden
  reviewCount: string; // Google Places user_ratings_total verisinden
  description: string;
  lat: number;
  lng: number;
}

export interface DayPlan {
  dayNumber: number;
  areaFocus: string;
  attractions: Attraction[];
  restaurants: Restaurant[];
  googleMapsUrl: string;
}
```

## C# DTO Karşılıkları (Backend)

```csharp
public record TripInput(string City, int Days, string Hotel);

public record AttractionDto(
    string Id, string Name, string Neighborhood, string Description,
    string OpenInfo, double Lat, double Lng);

public record RestaurantDto(
    string Id, string Name, string Neighborhood, double Rating,
    string ReviewCount, string Description,
    double Lat, double Lng);

public record DayPlanDto(
    int DayNumber, string AreaFocus,
    List<AttractionDto> Attractions, List<RestaurantDto> Restaurants,
    string GoogleMapsUrl);
```

---

## Claude Code ile Çalışma Sırası (önerilen aşamalar)

Bu spesifikasyonu Claude Code'a tek seferde vermek yerine aşama aşama ver:

1. Backend: proje iskeleti + katman yapısı (Controller/Service/Repository klasörleri) + DTO'lar
2. Backend: Google Places entegrasyonu (`/api/attractions`, `/api/restaurants`)
3. Backend: `/api/trips/plan` — gün dağıtım mantığı
4. Frontend: proje iskeleti + Tailwind kurulumu + veri modelleri
5. Frontend: Adım 1 (giriş sihirbazı) UI
6. Frontend: Adım 2 & 3 (kart listeleri) UI
7. Frontend: Adım 4 (günlük plan + Maps entegrasyonu) UI
8. Uçtan uca test + küçük düzeltmeler
