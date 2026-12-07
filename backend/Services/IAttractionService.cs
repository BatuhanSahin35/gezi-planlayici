using GeziPlanlayici.Api.Dtos;

namespace GeziPlanlayici.Api.Services;

public interface IAttractionService
{
    Task<IReadOnlyList<AttractionDto>> GetAttractionsAsync(string city, CancellationToken cancellationToken = default);
}
