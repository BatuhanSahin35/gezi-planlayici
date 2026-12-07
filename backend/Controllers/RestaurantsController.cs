using GeziPlanlayici.Api.Dtos;
using GeziPlanlayici.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GeziPlanlayici.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RestaurantsController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantsController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RestaurantDto>>> GetByCity(
        [FromQuery] string city, CancellationToken cancellationToken)
    {
        var restaurants = await _restaurantService.GetRestaurantsAsync(city, cancellationToken);
        return Ok(restaurants);
    }
}
