using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace GeziPlanlayici.Api.Tests.Integration;

// Her test sınıfı için ayrı, geçici bir SQLite dosyası kullanır; böylece testler geliştiricinin
// yerel gezi.db dosyasına dokunmaz ve açılıştaki migration'ı sıfırdan bir veritabanında doğrular.
public sealed class GeziApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } = Path.Combine(Path.GetTempPath(), $"gezi-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={DatabasePath}");
        builder.UseSetting("PlacesProvider:UseMock", "true");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        File.Delete(DatabasePath);
    }
}
