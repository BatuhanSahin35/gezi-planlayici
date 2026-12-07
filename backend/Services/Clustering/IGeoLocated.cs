namespace GeziPlanlayici.Api.Services.Clustering;

// Kümeleme/dengeleme kodunun AttractionDto/RestaurantDto ayrımı yapmadan ortak şekilde
// Lat/Lng okuyabilmesi için.
public interface IGeoLocated
{
    double Lat { get; }
    double Lng { get; }
}
