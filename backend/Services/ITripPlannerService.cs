using GeziPlanlayici.Api.Dtos;

namespace GeziPlanlayici.Api.Services;

public interface ITripPlannerService
{
    Task<IReadOnlyList<DayPlanDto>> CreatePlanAsync(TripPlanRequestDto request, CancellationToken cancellationToken = default);
}
