using GeziPlanlayici.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GeziPlanlayici.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Place> Places => Set<Place>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Place>(entity =>
        {
            entity.Property(p => p.Type)
                .HasConversion<string>();

            entity.HasIndex(p => new { p.City, p.Type });
        });
    }
}
