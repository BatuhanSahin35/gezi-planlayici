using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GeziPlanlayici.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TripsController : ControllerBase
{
    private readonly ITripPlannerService _tripPlannerService;

    public TripsController(ITripPlannerService tripPlannerService)
    {
        _tripPlannerService = tripPlannerService;
    }

    [HttpPost("plan")]
    public async Task<ActionResult<IReadOnlyList<DayPlanDto>>> Plan(
        [FromBody] TripPlanRequestDto request, CancellationToken cancellationToken)
    {
        var dayPlans = await _tripPlannerService.CreatePlanAsync(request, cancellationToken);
        return Ok(dayPlans);
    }
}
