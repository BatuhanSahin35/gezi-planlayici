namespace GeziPlanlayici.Api.Services;

// Kullanıcıya sunulan öneri sayısını sınırlayan iş kuralı. Sağlayıcıdan (mock, Google Places,
// ileride başka biri) bağımsız olarak tek bir yerden garanti edilir — provider'lar kendi
// tarafında bir üst sınır uygulasa da (bkz. GooglePlacesProvider.PageSize) bu, son sözü
// söyleyen kural.
internal static class RecommendationLimits
{
    public const int MaxResults = 40;
}
