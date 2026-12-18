using System.Security.Claims;

using ListingsApi.Auth;
using ListingsApi.Contracts;
using ListingsApi.Services;
using ListingsApi.Validators;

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

        // POST /api/listings/{id}/photo — загрузка фотографии (тонкий endpoint)
        group.MapPost("/{id:int}/photo",
            async Task<Results<Ok<PhotoResponse>, NotFound, ForbidHttpResult, ValidationProblem>>(
                int id,
                IFormFile file,
                ClaimsPrincipal user,
                ListingService service,
                CancellationToken ct) =>
            await service.SetPhotoAsync(id, user.GetUserId(), file, user.IsInRole("Admin"), ct) switch
            {
                { Result: ChangeResult.NotFound } => TypedResults.NotFound(),
                { Result: ChangeResult.Forbidden } => TypedResults.Forbid(),
                { Error: { } e } => TypedResults.ValidationProblem(
                    new Dictionary<string, string[]> { ["file"] = [e] }),
                { PhotoId: var photoId, Url: var url } => TypedResults.Ok(new PhotoResponse(photoId ?? 0, url!)),
            })
        .RequireAuthorization()
        .DisableAntiforgery()
        .WithName("UploadListingPhoto");

        // DELETE /api/listings/{id}/photos/{photoId} — удаление одного фото
        group.MapDelete("/{id:int}/photos/{photoId:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                int photoId,
                ClaimsPrincipal user,
                ListingService service) =>
            await service.DeletePhotoByIdAsync(id, photoId, user.GetUserId(), user.IsInRole("Admin")) switch
            {
                ChangeResult.Ok => TypedResults.NoContent(),
                ChangeResult.NotFound => TypedResults.NotFound(),
                _ => TypedResults.Forbid()
            })
        .RequireAuthorization()
        .WithName("DeleteListingPhotoById");

        // DELETE /api/listings/{id}/photo — удаление всех фото объявления
        group.MapDelete("/{id:int}/photo",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service) =>
            await service.DeleteAllPhotosAsync(id, user.GetUserId(), user.IsInRole("Admin")) switch
            {
                ChangeResult.Ok => TypedResults.NoContent(),
                ChangeResult.NotFound => TypedResults.NotFound(),
                _ => TypedResults.Forbid()
            })
        .RequireAuthorization()
        .WithName("DeleteListingPhoto");

        // PUT /api/listings/{id} — изменение
        group.MapPut("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                UpdateListingRequest request,
                ClaimsPrincipal user,
                ListingService service) =>
            await service.UpdateAsync(
                id,
                request,
                user.GetUserId(),
                user.IsInRole("Admin")) switch
            {
                ChangeResult.Ok => TypedResults.NoContent(),
                ChangeResult.NotFound => TypedResults.NotFound(),
                _ => TypedResults.Forbid()
            })
        .RequireAuthorization()
        .AddEndpointFilter<ValidationFilter<UpdateListingRequest>>()
        .ProducesValidationProblem()
        .WithName("UpdateListing");

        // DELETE /api/listings/{id} — удаление
        group.MapDelete("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service) =>
            await service.DeleteAsync(
                id,
                user.GetUserId(),
                user.IsInRole("Admin")) switch
            {
                ChangeResult.Ok => TypedResults.NoContent(),
                ChangeResult.NotFound => TypedResults.NotFound(),
                _ => TypedResults.Forbid()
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
