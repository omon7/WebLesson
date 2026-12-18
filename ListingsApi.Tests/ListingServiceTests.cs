using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Data.Entities;
using ListingsApi.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ListingsApi.Tests;

public class ListingServiceTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly FakePhotoStorage _photos = new();
    private readonly FakeNotifier _notifier = new();
    private readonly ListingService _service;

    public ListingServiceTests()
    {
        _conn = new SqliteConnection("Data Source=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _db.Users.AddRange(
            new User { Id = 1, Email = "u1@test.uz", PasswordHash = "hash", CreatedAt = DateTime.UtcNow },
            new User { Id = 7, Email = "u7@test.uz", PasswordHash = "hash", CreatedAt = DateTime.UtcNow },
            new User { Id = 42, Email = "u42@test.uz", PasswordHash = "hash", CreatedAt = DateTime.UtcNow },
            new User { Id = 99, Email = "u99@test.uz", PasswordHash = "hash", CreatedAt = DateTime.UtcNow }
        );
        _db.SaveChanges();

        _service = new ListingService(_db, _photos, _notifier, NullLogger<ListingService>.Instance);
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }

    static IFormFile ValidJpeg(string name)
    {
        byte[] bytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10];
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
    }

    static IFormFile TextFile(string name)
    {
        byte[] bytes = "plain text"u8.ToArray();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name);
    }

    [Fact]
    public async Task Создатель_становится_автором()
    {
        var created = await _service.CreateAsync(new("Квартира", 100, 2, 1, null), ownerId: 7);

        Assert.NotNull(created);
        Assert.Equal(7, created.OwnerId);
    }

    [Fact]
    public async Task После_создания_уходит_одно_событие()
    {
        var created = await _service.CreateAsync(new("Кв", 100, 2, 1, null), ownerId: 1);

        Assert.Equal([$"created:{created!.Id}"], _notifier.Events);
    }

    [Fact]
    public async Task После_обновления_уходит_событие_updated()
    {
        var created = await _service.CreateAsync(new("Кв", 100, 2, 1, null), ownerId: 1);
        _notifier.Events.Clear();

        var res = await _service.UpdateAsync(created!.Id, new("Кв 2", 150, 2, 1, null), userId: 1);

        Assert.Equal(ChangeResult.Ok, res);
        Assert.Equal([$"updated:{created.Id}"], _notifier.Events);
    }

    [Fact]
    public async Task При_отказе_событий_нет()
    {
        await _service.CreateAsync(new("Кв", 100, 2, 999, null), ownerId: 1);
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task Несуществующий_район_даёт_null()
    {
        var created = await _service.CreateAsync(new("Квартира", 100, 2, 999, null), ownerId: 1);
        Assert.Null(created);
    }

    [Fact]
    public async Task Чужое_объявление_нельзя_изменить()
    {
        var created = await _service.CreateAsync(new("Квартира", 100, 2, 1, null), ownerId: 1);

        var result = await _service.UpdateAsync(created!.Id, new("Другая", 100, 2, 1, null), userId: 2);

        Assert.Equal(ChangeResult.Forbidden, result);
    }

    [Fact]
    public async Task Вторая_страница_по_3_из_8_по_цене()
    {
        for (var i = 1; i <= 8; i++)
            await _service.CreateAsync(new($"Кв {i}", i * 100, 1, 1, null), ownerId: 1);

        var page = await _service.GetPageAsync(null, null, page: 2, pageSize: 3, sort: "price_asc");

        Assert.Equal(11, page.Total);
        Assert.Equal(3, page.Items.Count);
        Assert.Equal(400, page.Items[0].Price);
    }

    [Fact]
    public async Task PageSize_не_больше_50()
    {
        var page = await _service.GetPageAsync(null, null, page: 1, pageSize: 99999, sort: "new");
        Assert.Equal(50, page.PageSize);
    }

    [Fact]
    public async Task Фильтр_по_району_возвращает_только_нужные_и_верный_total()
    {
        await _service.CreateAsync(new("Кв Чиланзар 1", 500, 2, DistrictId: 1, null), ownerId: 1);
        await _service.CreateAsync(new("Кв Чиланзар 2", 600, 2, DistrictId: 1, null), ownerId: 1);
        await _service.CreateAsync(new("Кв Юнусабад", 700, 3, DistrictId: 2, null), ownerId: 1);

        var page = await _service.GetPageAsync(districtId: 1, maxPrice: null, page: 1, pageSize: 10, sort: "new");

        Assert.Equal(3, page.Total);
        Assert.All(page.Items, item => Assert.Equal(1, item.DistrictId));
    }

    [Fact]
    public async Task Фото_автора_сохраняется_через_хранилище()
    {
        var created = await _service.CreateAsync(new("Кв", 1, 1, 1, null), ownerId: 1);

        var result = await _service.SetPhotoAsync(created!.Id, userId: 1, ValidJpeg("a.jpg"));

        Assert.Equal(ChangeResult.Ok, result.Result);
        Assert.Equal("/uploads/a.jpg", result.Url);
        Assert.Equal(["a.jpg"], _photos.Saved);
    }

    [Fact]
    public async Task Фото_чужого_объявления_запрещено_и_не_сохраняется()
    {
        var created = await _service.CreateAsync(new("Кв", 1, 1, 1, null), ownerId: 1);

        var result = await _service.SetPhotoAsync(created!.Id, userId: 2, ValidJpeg("a.jpg"));

        Assert.Equal(ChangeResult.Forbidden, result.Result);
        Assert.Empty(_photos.Saved);
    }

    [Fact]
    public async Task Текстовый_файл_даёт_ошибку_и_не_сохраняется()
    {
        var created = await _service.CreateAsync(new("Кв", 1, 1, 1, null), ownerId: 1);

        var result = await _service.SetPhotoAsync(created!.Id, userId: 1, TextFile("notes.txt"));

        Assert.Equal("Только JPG, PNG или WEBP", result.Error);
        Assert.Empty(_photos.Saved);
    }

    [Fact]
    public async Task Удаление_фото_по_id_удаляет_файл_из_хранилища()
    {
        var created = await _service.CreateAsync(new("Кв", 1, 1, 1, null), ownerId: 1);
        var uploaded = await _service.SetPhotoAsync(created!.Id, userId: 1, ValidJpeg("del.jpg"));

        var delResult = await _service.DeletePhotoByIdAsync(created.Id, uploaded.PhotoId!.Value, userId: 1);

        Assert.Equal(ChangeResult.Ok, delResult);
        Assert.Contains("/uploads/del.jpg", _photos.Deleted);
    }

    [Fact]
    public async Task GetMineAsync_возвращает_только_мои_объявления()
    {
        await _service.CreateAsync(new("Моё", 100, 1, 1, null), ownerId: 42);
        await _service.CreateAsync(new("Чужое", 200, 1, 1, null), ownerId: 99);

        var mine = await _service.GetMineAsync(42);

        Assert.Single(mine);
        Assert.Equal("Моё", mine[0].Title);
    }
}

