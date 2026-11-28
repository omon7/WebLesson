using System.Security.Claims;
using System.IO;

using ListingsApi.Auth;
using ListingsApi.Contracts;
using ListingsApi.Services;
using ListingsApi.Validators;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace ListingsApi.Endpoints;

public static class ListingEndpoints
{
    public static IEndpointRouteBuilder MapListingEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/listings");

        // GET /api/listings — публичный список с пагинацией
        group.MapGet("/", async (
            ListingService service,
            int? districtId,
            decimal? maxPrice,
            int page = 1,
            int pageSize = 10,
            string sort = "new") =>
        {
            var result = await service.GetPageAsync(
                districtId,
                maxPrice,
                page,
                pageSize,
                sort);

            return TypedResults.Ok(result);
        })
        .WithName("GetListings")
        .WithSummary("Одна страница объявлений с фильтром и сортировкой");

        // GET /api/listings/mine — мои объявления
        group.MapGet("/mine", async (
            ClaimsPrincipal user,
            ListingService service) =>
        {
            var items = await service.GetMineAsync(user.GetUserId());
            return Results.Ok(items);
        })
        .RequireAuthorization()
        .WithName("GetMyListings")
        .WithSummary("Объявления текущего пользователя");

        // GET /api/listings/{id} — публичное объявление
        group.MapGet("/{id:int}", async (
            int id,
            ListingService service) =>
        {
            var listing = await service.GetAsync(id);

            return listing is not null
                ? Results.Ok(listing)
                : Results.NotFound();
        })
        .WithName("GetListing");

        // POST /api/listings — создание объявления
        group.MapPost("/", async Task<Results<Created<ListingResponse>, ValidationProblem>>(
            CreateListingRequest request,
            ClaimsPrincipal user,
            ListingService service) =>
        {
            var created = await service.CreateAsync(
                request,
                user.GetUserId());

            if (created is null)
            {
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["districtId"] = ["Район не найден"]
                    });
            }

            return TypedResults.Created(
                $"/api/listings/{created.Id}",
                created);
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidationFilter<CreateListingRequest>>()
        .WithName("CreateListing");

        // POST /api/listings/{id}/photo — загрузка фотографии
        group.MapPost("/{id:int}/photo",
            async Task<Results<Ok<PhotoResponse>, NotFound, ForbidHttpResult, ValidationProblem>>(
                int id,
                IFormFile file,
                ClaimsPrincipal user,
                ListingService service,
                IWebHostEnvironment env) =>
        {
            // Проверяем существование объявления и владельца
            var access = await service.CheckOwnerAsync(
                id,
                user.GetUserId());

            if (access == ChangeResult.NotFound)
                return TypedResults.NotFound();

            if (access == ChangeResult.Forbidden)
                return TypedResults.Forbid();

            // Проверяем фотографию
            var error = PhotoRules.Check(file);

            if (error is not null)
            {
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["file"] = [error]
                    });
            }

            // Создаём уникальное имя файла
            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            var fileName = $"{Guid.NewGuid()}{extension}";

            // Сохраняем фотографию в wwwroot/uploads
            var path = Path.Combine(
                env.WebRootPath,
                "uploads",
                fileName);

            await using (var stream = File.Create(path))
            {
                await file.CopyToAsync(stream);
            }

            // Сохраняем адрес фотографии в базе данных
            var url = $"/uploads/{fileName}";

            await service.SetPhotoAsync(id, url);

            return TypedResults.Ok(new PhotoResponse(url));
        })
        .RequireAuthorization()
        .DisableAntiforgery()
        .WithName("UploadListingPhoto");

        // PUT /api/listings/{id} — изменение только автором
        group.MapPut("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                UpdateListingRequest request,
                ClaimsPrincipal user,
                ListingService service) =>
        {
            return await service.UpdateAsync(
                id,
                request,
                user.GetUserId()) switch
            {
                ChangeResult.Ok =>
                    TypedResults.NoContent(),

                ChangeResult.NotFound =>
                    TypedResults.NotFound(),

                _ =>
                    TypedResults.Forbid()
            };
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidationFilter<UpdateListingRequest>>()
        .ProducesValidationProblem()
        .WithName("UpdateListing");

        // DELETE /api/listings/{id} — удаление только автором
        group.MapDelete("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service) =>
        {
            return await service.DeleteAsync(
                id,
                user.GetUserId()) switch
            {
                ChangeResult.Ok =>
                    TypedResults.NoContent(),

                ChangeResult.NotFound =>
                    TypedResults.NotFound(),

                _ =>
                    TypedResults.Forbid()
            };
        })
        .RequireAuthorization()
        .WithName("DeleteListing");

        // Тестовый endpoint
        group.MapGet("/bad", async (ListingService service) =>
        {
            return await service.BadListAsync();
        })
        .WithName("BadList");

        return app;
    }
}