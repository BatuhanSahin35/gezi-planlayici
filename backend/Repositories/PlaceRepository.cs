using GeziPlanlayici.Api.Data;
using GeziPlanlayici.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GeziPlanlayici.Api.Repositories;

public class PlaceRepository(AppDbContext dbContext) : IPlaceRepository
{
    public async Task<IReadOnlyList<Place>> GetByCityAsync(string city, PlaceType type, CancellationToken cancellationToken = default)
    {
        return await dbContext.Places
            .Where(p => p.City == city && p.Type == type)
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceForCityAsync(string city, PlaceType type, IEnumerable<Place> places, CancellationToken cancellationToken = default)
    {
        await dbContext.Places
            .Where(p => p.City == city && p.Type == type)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.Places.AddRangeAsync(places, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
