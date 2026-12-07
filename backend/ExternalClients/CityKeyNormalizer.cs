namespace GeziPlanlayici.Api.ExternalClients;

// Şehir bazlı tüm aramalarda (mock veri anahtarı, DB cache anahtarı) kullanılan ortak
// normalizasyon kuralı. Düz StringComparer.OrdinalIgnoreCase, Türkçe İ/I/ı harflerini
// eşleştirmez (İ→i eşleşmesi kültüre özgü bir kuraldır, ordinal değil) — bu yüzden
// "istanbul" (düz ASCII) "İstanbul" anahtarıyla eşleşmezdi. Bu dört harfi elle katlayıp
// öyle karşılaştırıyoruz.
internal static class CityKeyNormalizer
{
    public static string Normalize(string city) => city
        .Trim()
        .Replace('İ', 'i')
        .Replace('I', 'i')
        .Replace('ı', 'i')
        .ToLowerInvariant();
}
