using System.Security.Claims;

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

        // POST /api/listings/{id}/photo — загрузка фотографии (до 5 штук)
        group.MapPost("/{id:int}/photo",
            async Task<Results<Ok<PhotoResponse>, NotFound, ForbidHttpResult, ValidationProblem>>(
                int id,
                IFormFile file,
                ClaimsPrincipal user,
                ListingService service,
                IWebHostEnvironment env) =>
        {
            var isAdmin = user.IsInRole("Admin");

            var (access, photosCount) = await service.CheckPhotoUploadAccessAsync(
                id,
                user.GetUserId(),
                isAdmin);

            if (access == ChangeResult.NotFound)
                return TypedResults.NotFound();

            if (access == ChangeResult.Forbidden)
                return TypedResults.Forbid();

            if (photosCount >= ListingService.MaxPhotosPerListing)
            {
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["file"] = [$"Максимум {ListingService.MaxPhotosPerListing} фотографий на объявление"]
                    });
            }

            var error = PhotoRules.Check(file);

            if (error is not null)
            {
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["file"] = [error]
                    });
            }

            var extension = Path.GetExtension(file.FileName)
                .ToLowerInvariant();

            var fileName = $"{Guid.NewGuid()}{extension}";
            var uploadsDir = Path.Combine(env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsDir);

            var path = Path.Combine(uploadsDir, fileName);

            await using (var stream = File.Create(path))
            {
                await file.CopyToAsync(stream);
            }

            var url = $"/uploads/{fileName}";
            var savedPhoto = await service.AddPhotoAsync(id, url);

            return TypedResults.Ok(new PhotoResponse(savedPhoto.Id, url));
        })
        .RequireAuthorization()
        .DisableAntiforgery()
        .WithName("UploadListingPhoto");

        // DELETE /api/listings/{id}/photos/{photoId} — удаление одного фото из галереи
        group.MapDelete("/{id:int}/photos/{photoId:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                int photoId,
                ClaimsPrincipal user,
                ListingService service,
                IWebHostEnvironment env) =>
        {
            var isAdmin = user.IsInRole("Admin");

            var (result, deletedUrl) = await service.DeletePhotoByIdAsync(
                id,
                photoId,
                user.GetUserId(),
                isAdmin);

            if (result == ChangeResult.NotFound)
                return TypedResults.NotFound();

            if (result == ChangeResult.Forbidden)
                return TypedResults.Forbid();

            if (deletedUrl is not null)
                DeletePhysicalFile(env.WebRootPath, deletedUrl);

            return TypedResults.NoContent();
        })
        .RequireAuthorization()
        .WithName("DeleteListingPhotoById");

        // DELETE /api/listings/{id}/photo — удаление всех/главного фото объявления
        group.MapDelete("/{id:int}/photo",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service,
                IWebHostEnvironment env) =>
        {
            var isAdmin = user.IsInRole("Admin");

            var (result, deletedUrls) = await service.DeleteAllPhotosAsync(
                id,
                user.GetUserId(),
                isAdmin);

            if (result == ChangeResult.NotFound)
                return TypedResults.NotFound();

            if (result == ChangeResult.Forbidden)
                return TypedResults.Forbid();

            foreach (var url in deletedUrls)
                DeletePhysicalFile(env.WebRootPath, url);

            return TypedResults.NoContent();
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
        {
            var isAdmin = user.IsInRole("Admin");

            return await service.UpdateAsync(
                id,
                request,
                user.GetUserId(),
                isAdmin) switch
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

        // DELETE /api/listings/{id} — удаление объявления и файлов его фото
        group.MapDelete("/{id:int}",
            async Task<Results<NoContent, NotFound, ForbidHttpResult>>(
                int id,
                ClaimsPrincipal user,
                ListingService service,
                IWebHostEnvironment env) =>
        {
            var isAdmin = user.IsInRole("Admin");

            var (result, deletedUrls) = await service.DeleteAsync(
                id,
                user.GetUserId(),
                isAdmin);

            if (result == ChangeResult.NotFound)
                return TypedResults.NotFound();

            if (result == ChangeResult.Forbidden)
                return TypedResults.Forbid();

            foreach (var url in deletedUrls)
                DeletePhysicalFile(env.WebRootPath, url);

            return TypedResults.NoContent();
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

    private static void DeletePhysicalFile(string? webRootPath, string url)
    {
        if (string.IsNullOrWhiteSpace(webRootPath) || string.IsNullOrWhiteSpace(url))
            return;

        var relativePath = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(webRootPath, relativePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
