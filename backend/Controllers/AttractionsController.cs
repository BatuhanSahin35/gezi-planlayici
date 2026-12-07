using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GeziPlanlayici.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttractionsController : ControllerBase
{
    private readonly IAttractionService _attractionService;

    public AttractionsController(IAttractionService attractionService)
    {
        _attractionService = attractionService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AttractionDto>>> GetByCity(
        [FromQuery] string city, CancellationToken cancellationToken)
    {
        var attractions = await _attractionService.GetAttractionsAsync(city, cancellationToken);
        return Ok(attractions);
    }
}
