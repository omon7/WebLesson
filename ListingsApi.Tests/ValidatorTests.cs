using FluentValidation.TestHelper;
using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Validators;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Tests;

public class ValidatorTests : IDisposable
{
    private readonly SqliteConnection _conn;
    private readonly AppDbContext _db;
    private readonly CreateListingRequestValidator _validator;

    public ValidatorTests()
    {
        _conn = new SqliteConnection("Data Source=:memory:");
        _conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _validator = new CreateListingRequestValidator(_db);
    }

    public void Dispose() { _db.Dispose(); _conn.Dispose(); }

    [Fact]
    public async Task Комнаты_равные_0_дают_ошибку_по_rooms()
    {
        var request = new CreateListingRequest("Хорошая квартира", 50000, Rooms: 0, DistrictId: 1, null);
        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Rooms);
    }

    [Fact]
    public async Task Несуществующий_район_даёт_ошибку_Район_не_найден()
    {
        var request = new CreateListingRequest("Хорошая квартира", 50000, Rooms: 2, DistrictId: 999, null);
        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.DistrictId)
            .WithErrorMessage("Район не найден");
    }
}
