using GeziPlanlayici.Api.Data;
using GeziPlanlayici.Api.ExternalClients;
using GeziPlanlayici.Api.ExternalClients.Caching;
using GeziPlanlayici.Api.ExternalClients.GooglePlaces;
using GeziPlanlayici.Api.ExternalClients.Mock;
using GeziPlanlayici.Api.Middleware;
using GeziPlanlayici.Api.Repositories;
using GeziPlanlayici.Api.Services;
using GeziPlanlayici.Api.Services.Clustering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

const string FrontendCorsPolicy = "FrontendCorsPolicy";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IPlaceRepository, PlaceRepository>();
builder.Services.AddSingleton(TimeProvider.System);

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

// Mekan verisi sağlayıcısı: Google Places API anahtarı elde edilene kadar mock veri
// kullanılır. Gerçek entegrasyona geçmek için appsettings.json'da "PlacesProvider:UseMock"u
// false yapıp GooglePlaces:ApiKey'i tanımlamak yeterli — kod değişikliği gerekmez.
//
// Her iki durumda da asıl sağlayıcı (mock ya da Google) IPlacesProvider olarak DEĞİL, kendi
// somut tipiyle kaydedilir; dışa (Services katmanına) IPlacesProvider olarak sunulan,
// CachingPlacesProvider ile sarmalanmış hâlidir (decorator pattern) — bkz. CachingPlacesProvider.
var useMockPlacesProvider = builder.Configuration.GetValue("PlacesProvider:UseMock", true);

if (useMockPlacesProvider)
{
    builder.Services.AddSingleton<MockPlacesProvider>();
    builder.Services.AddScoped<IPlacesProvider>(sp => new CachingPlacesProvider(
        sp.GetRequiredService<MockPlacesProvider>(),
        sp.GetRequiredService<IPlaceRepository>(),
        sp.GetRequiredService<TimeProvider>(),
        sp.GetRequiredService<ILogger<CachingPlacesProvider>>()));

    // Mock modda hiçbir DTO PhotoUrl doldurmadığından bu uca zaten istek gitmez; yine de
    // IPlacePhotoProvider'ın DI'da kayıtlı olması gerekiyor (PhotosController constructor
    // injection'ı).
    builder.Services.AddSingleton<IPlacePhotoProvider, NullPlacePhotoProvider>();
}
else
{
    builder.Services.AddOptions<GooglePlacesOptions>()
        .Bind(builder.Configuration.GetSection(GooglePlacesOptions.SectionName));

    // GooglePlacesProvider (arama) ve GooglePlacesPhotoProvider (fotoğraf) aynı base
    // adresi/API key'i kullanır; ayarını tek yerden yapıp ikisine de uyguluyoruz (DRY).
    void ConfigureGooglePlacesHttpClient(IServiceProvider serviceProvider, HttpClient client)
    {
        var options = serviceProvider.GetRequiredService<IOptions<GooglePlacesOptions>>().Value;

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "GooglePlaces:ApiKey yapılandırılmamış. Geliştirme ortamında şu komutla ayarlayın: " +
                "dotnet user-secrets set \"GooglePlaces:ApiKey\" \"<API_KEY>\"");
        }

        client.BaseAddress = new Uri(options.BaseUrl);
        client.DefaultRequestHeaders.Add("X-Goog-Api-Key", options.ApiKey);
    }

    builder.Services.AddHttpClient<GooglePlacesProvider>(ConfigureGooglePlacesHttpClient);
    builder.Services.AddHttpClient<GooglePlacesPhotoProvider>(ConfigureGooglePlacesHttpClient);

    builder.Services.AddScoped<IPlacesProvider>(sp => new CachingPlacesProvider(
        sp.GetRequiredService<GooglePlacesProvider>(),
        sp.GetRequiredService<IPlaceRepository>(),
        sp.GetRequiredService<TimeProvider>(),
        sp.GetRequiredService<ILogger<CachingPlacesProvider>>()));

    builder.Services.AddScoped<IPlacePhotoProvider>(sp => sp.GetRequiredService<GooglePlacesPhotoProvider>());
}

builder.Services.AddScoped<IAttractionService, AttractionService>();
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddSingleton<IDayClusterer, KMeansDayClusterer>();
builder.Services.AddSingleton<IDayBalancer, NearestItemDayBalancer>();
builder.Services.AddSingleton<IRouteOrderer, NearestNeighborRouteOrderer>();
builder.Services.AddScoped<ITripPlannerService, TripPlannerService>();

builder.Services.AddExceptionHandler<GooglePlacesExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

await app.ApplyMigrationsAsync();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();

app.UseCors(FrontendCorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();

// Entegrasyon testlerindeki WebApplicationFactory<Program> için Program'ı public yapar.
public partial class Program;
