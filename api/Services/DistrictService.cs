using ListingsApi.Contracts;
using ListingsApi.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ListingsApi.Services;

public class DistrictService(AppDbContext db, IMemoryCache cache)
{
    public const string CacheKey = "districts";

    public async Task<List<DistrictResponse>> GetAllAsync() =>
        (await cache.GetOrCreateAsync(CacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return await db.Districts
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .Select(d => new DistrictResponse(
                    d.Id,
                    d.Name,
                    d.Listings.Count))
                .ToListAsync();
        }))!;
}
