namespace GeziPlanlayici.Api.Services.Clustering;

// IDayClusterer yalnızca coğrafi yakınlığı esas aldığından bazı günler tek bir öğeyle
// (hatta hiç öğesiz) kalabilir. IDayBalancer, kümeleme sonucu üzerinde ikinci bir geçiş
// yaparak -- coğrafi anlamı elden geldiğince koruyarak (her zaman en yakın öğeyi taşıyarak) --
// günler arası dengesizliği azaltır. IDayClusterer'dan ayrı bir arayüz: "coğrafi olarak
// kümele" ve "dağılımı dengele" iki farklı sorumluluk (SRP).
public interface IDayBalancer
{
    // Günler arası öğe sayısı farkını (en dolu - en boş <= 1 kalana kadar) azaltır; her
    // adımda en dolu günden en boş güne, o günün merkezine en yakın (veya hedef gün boşsa,
    // kaynak günün merkezinden en uzak/aykırı) öğeyi taşır.
    void Balance<T>(List<List<T>> dayBuckets) where T : IGeoLocated;

    // Toplam öğe sayısı yeterliyse her günde en az `minimumPerDay` öğe olmasını garanti eder;
    // fazlası olan günlerden, `dayReferencePoints[i]` ile verilen o günün coğrafi referans
    // noktasına (ör. o günün gezilecek yer merkezi) en yakın öğeyi taşır. Yeterli öğe yoksa
    // (toplam < days * minimumPerDay) bazı günler minimumun altında kalabilir — bu durumda
    // sessizce en iyi çabayı gösterir, hata fırlatmaz.
    void EnsureMinimumPerDay<T>(
        List<List<T>> dayBuckets, int minimumPerDay, IReadOnlyList<(double Lat, double Lng)> dayReferencePoints)
        where T : IGeoLocated;
}
