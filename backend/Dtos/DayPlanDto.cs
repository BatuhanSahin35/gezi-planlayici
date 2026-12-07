namespace GeziPlanlayici.Api.Dtos;

public record DayPlanDto(
    int DayNumber, string AreaFocus,
    List<AttractionDto> Attractions, List<RestaurantDto> Restaurants,
    string GoogleMapsUrl);
