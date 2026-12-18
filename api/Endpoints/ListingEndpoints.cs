using System.Security.Claims;

using ListingsApi.Auth;
using ListingsApi.Contracts;
using ListingsApi.Services;
using ListingsApi.Validators;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OutputCaching;

namespace ListingsApi.Endpoints;

public static class ListingEndpoints
{
    public const string ListingsCacheTag = "listings-list";

    public static IEndpointRouteBuilder MapListingEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/listings");

        // GET /api/listings — публичный список с пагинацией и OutputCache на 15 сек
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
        .CacheOutput("ListingsPagePolicy")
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

        // POST /api/listings — создание объявления + сброс OutputCache
        group.MapPost("/", async Task<Results<Created<ListingResponse>, ValidationProblem>>(
            CreateListingRequest request,
            ClaimsPrincipal user,
            ListingService service,
            IOutputCacheStore cacheStore,
            CancellationToken ct) =>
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

            await cacheStore.EvictByTagAsync(ListingsCacheTag, ct);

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
                IOutputCacheStore cacheStore,
                CancellationToken ct) =>
        {
            var res = await service.SetPhotoAsync(id, user.GetUserId(), file, user.IsInRole("Admin"), ct);

            if (res.Result == ChangeResult.NotFound)
                return TypedResults.NotFound();

            if (res.Result == ChangeResult.Forbidden)
                return TypedResults.Forbid();

            if (res.Error is not null)
            {
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]> { ["file"] = [res.Error] });
            }

            await cacheStore.EvictByTagAsync(ListingsCacheTag, ct);
            return TypedResults.Ok(new PhotoResponse(res.PhotoId ?? 0, res.Url!));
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
                ListingService service,
                IOutputCacheStore cacheStore,
                CancellationToken ct) =>
        {
            var res = await service.DeletePhotoByIdAsync(id, photoId, user.GetUserId(), user.IsInRole("Admin"));
            if (res == ChangeResult.Ok)
            {
                await cacheStore.EvictByTagAsync(ListingsCacheTag, ct);
                return TypedResults.NoContent();
            }
            return res == ChangeResult.NotFound ? TypedResults.NotFound() : TypedResults.Forbid();
        })
        .RequireAuthorization()
        .WithName("DeleteListingPhotoById");

        // DELETE /api/listings/{id}/photo — удаление всех фото объявления
        group.MapDelete("/{id:int}/photo",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service,
                IOutputCacheStore cacheStore,
                CancellationToken ct) =>
        {
            var res = await service.DeleteAllPhotosAsync(id, user.GetUserId(), user.IsInRole("Admin"));
            if (res == ChangeResult.Ok)
            {
                await cacheStore.EvictByTagAsync(ListingsCacheTag, ct);
                return TypedResults.NoContent();
            }
            return res == ChangeResult.NotFound ? TypedResults.NotFound() : TypedResults.Forbid();
        })
        .RequireAuthorization()
        .WithName("DeleteListingPhoto");

        // PUT /api/listings/{id} — изменение + сброс OutputCache
        group.MapPut("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                UpdateListingRequest request,
                ClaimsPrincipal user,
                ListingService service,
                IOutputCacheStore cacheStore,
                CancellationToken ct) =>
        {
            var res = await service.UpdateAsync(
                id,
                request,
                user.GetUserId(),
                user.IsInRole("Admin"));

            if (res == ChangeResult.Ok)
            {
                await cacheStore.EvictByTagAsync(ListingsCacheTag, ct);
                return TypedResults.NoContent();
            }

            return res == ChangeResult.NotFound ? TypedResults.NotFound() : TypedResults.Forbid();
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidationFilter<UpdateListingRequest>>()
        .ProducesValidationProblem()
        .WithName("UpdateListing");

        // DELETE /api/listings/{id} — удаление + сброс OutputCache
        group.MapDelete("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service,
                IOutputCacheStore cacheStore,
                CancellationToken ct) =>
        {
            var res = await service.DeleteAsync(
                id,
                user.GetUserId(),
                user.IsInRole("Admin"));

            if (res == ChangeResult.Ok)
            {
                await cacheStore.EvictByTagAsync(ListingsCacheTag, ct);
                return TypedResults.NoContent();
            }

            return res == ChangeResult.NotFound ? TypedResults.NotFound() : TypedResults.Forbid();
        })
        .RequireAuthorization()
        .WithName("DeleteListing");

        group.MapGet("/bad", async (ListingService service) =>
        {
            return await service.BadListAsync();
        })
        .WithName("BadList");

        return app;
    }
}
