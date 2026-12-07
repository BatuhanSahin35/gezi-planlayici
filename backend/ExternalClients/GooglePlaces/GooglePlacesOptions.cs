namespace GeziPlanlayici.Api.ExternalClients.GooglePlaces;

public class GooglePlacesOptions
{
    public const string SectionName = "GooglePlaces";

    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://places.googleapis.com/v1/";
}
