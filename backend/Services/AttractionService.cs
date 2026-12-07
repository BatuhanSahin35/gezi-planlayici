using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.ExternalClients;

namespace GeziPlanlayici.Api.Services;

public class AttractionService : IAttractionService
{
    private readonly IPlacesProvider _placesProvider;

    public AttractionService(IPlacesProvider placesProvider)
    {
        _placesProvider = placesProvider;
    }

    public async Task<IReadOnlyList<AttractionDto>> GetAttractionsAsync(string city, CancellationToken cancellationToken = default)
    {
        var attractions = await _placesProvider.SearchAttractionsAsync(city, cancellationToken);
        return attractions.Take(RecommendationLimits.MaxResults).ToList();
    }
}
