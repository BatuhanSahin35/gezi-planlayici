using System.Net;

namespace GeziPlanlayici.Api.ExternalClients.GooglePlaces;

// Google Places API bir hata döndürdüğünde fırlatılır; upstream servisin başarısız olduğunu
// (bizim kodumuzdaki bir hatadan ayrı olarak) taşımak için ayrı bir tip olarak tutuluyor.
public class GooglePlacesApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
