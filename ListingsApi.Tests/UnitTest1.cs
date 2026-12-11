
using FluentValidation.TestHelper;
using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Validators;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ListingsApi.Tests;

public class ListingValidatorTests
{
    private static async Task<AppDbContext> CreateDbAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new AppDbContext(options);

        await db.Database.EnsureCreatedAsync();

        return db;
    }

    // Тест 1: пустой заголовок
    [Fact]
    public async Task Empty_title_should_have_validation_error()
    {
        await using var db = await CreateDbAsync();

        var validator = new CreateListingRequestValidator(db);

        var request = new CreateListingRequest(
            "",
            45000,
            2,
            1,
            "Тестовый адрес"
        );

        var result = await validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Title)
            .WithErrorMessage("Укажите заголовок");
    }

    // Тест 2: 11 комнат
    [Fact]
    public async Task Eleven_rooms_should_have_validation_error()
    {
        await using var db = await CreateDbAsync();

        var validator = new CreateListingRequestValidator(db);

        var request = new CreateListingRequest(
            "Тестовая квартира",
            45000,
            11,
            1,
            "Тестовый адрес"
        );

        var result = await validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Rooms)
            .WithErrorMessage("Комнат — от 1 до 10");
    }

    // Тест 3: правильный запрос
    [Fact]
    public async Task Valid_request_should_have_no_validation_errors()
    {
        await using var db = await CreateDbAsync();

        var validator = new CreateListingRequestValidator(db);

        var request = new CreateListingRequest(
            "Двухкомнатная квартира",
            45000,
            2,
            1,
            "ул. Бунёдкор, 5"
        );

        var result = await validator.TestValidateAsync(request);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
