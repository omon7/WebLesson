using ListingsApi.Data;
using ListingsApi.Data.Entities;
using ListingsApi.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ListingsApi.Tests;

public class DistrictServiceTests : IDisposable
{
    private readonly SqliteConnection _conn = new("Data Source=:memory:");
    private readonly AppDbContext _db;
    private readonly DistrictService _service;

    public DistrictServiceTests()
    {
        _conn.Open();
        _db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options);
        _db.Database.EnsureCreated();
        _service = new DistrictService(_db, new MemoryCache(new MemoryCacheOptions()));
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }

    [Fact]
    public async Task Второй_вызов_отдаёт_из_кэша()
    {
        var first = await _service.GetAllAsync();

        _db.Districts.Add(new District { Name = "Новый район" });
        await _db.SaveChangesAsync();
        var second = await _service.GetAllAsync();

        Assert.Equal(first.Count, second.Count);
    }

    [Fact]
    public async Task Районы_отсортированы_по_имени()
    {
        var all = await _service.GetAllAsync();
        Assert.Equal(all.OrderBy(d => d.Name).Select(d => d.Id), all.Select(d => d.Id));
    }
}

