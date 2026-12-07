using GeziPlanlayici.Api.ExternalClients.GooglePlaces;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GeziPlanlayici.Api.Middleware;

// Controller'ları try/catch ile kirletmemek için GooglePlacesApiException'ı burada
// tek bir yerden 502 Bad Gateway + ProblemDetails'e çeviriyoruz. Başka bir exception
// tipiyse false döner ve ASP.NET Core'un varsayılan hata işleyicisine bırakılır.
public class GooglePlacesExceptionHandler(ILogger<GooglePlacesExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not GooglePlacesApiException googlePlacesException)
        {
            return false;
        }

        logger.LogError(
            googlePlacesException,
            "Google Places API çağrısı sırasında hata oluştu: {StatusCode}",
            googlePlacesException.StatusCode);

        httpContext.Response.StatusCode = StatusCodes.Status502BadGateway;

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Google Places API isteği başarısız oldu",
                Detail = googlePlacesException.Message,
            },
            cancellationToken);

        return true;
    }
}
