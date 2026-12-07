using GeziPlanlayici.Api.ExternalClients;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace GeziPlanlayici.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PhotosController : ControllerBase
{
    // Google'ın Photo Media API'sinde de kullanılan varsayılan; sunucu tarafında sabitleyip
    // client'ın key'e ihtiyaç duymadan sadece foto kaynağını seçmesini sağlıyoruz.
    private const int DefaultMaxWidthPx = 800;

    // Bir foto kaynağının (name) içeriği değişmez; tarayıcının aynı fotoğrafı disk
    // cache'inden sunabilmesi için uzun bir Cache-Control ömrü veriyoruz. Bu olmadan her
    // sayfa yenilemesinde tüm kartların fotoğrafları için Google'a gerçek bir Photo Media
    // isteği (ücretli) tekrar gidiyordu.
    private static readonly TimeSpan PhotoCacheDuration = TimeSpan.FromDays(30);

    private readonly IPlacePhotoProvider _placePhotoProvider;

    public PhotosController(IPlacePhotoProvider placePhotoProvider)
    {
        _placePhotoProvider = placePhotoProvider;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string name, [FromQuery] int maxWidthPx = DefaultMaxWidthPx, CancellationToken cancellationToken = default)
    {
        var photo = await _placePhotoProvider.GetPhotoAsync(name, maxWidthPx, cancellationToken);
        if (photo is null)
        {
            return NotFound();
        }

        Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue
        {
            Public = true,
            MaxAge = PhotoCacheDuration,
        };

        return File(photo.Content, photo.ContentType);
    }
}
