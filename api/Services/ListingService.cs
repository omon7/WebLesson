using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Data.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ListingsApi.Services;

public enum ChangeResult
{
    Ok,
    NotFound,
    Forbidden
}

// Result — как прошло; PhotoId и Url — если Ok; Error — текст, если файл не подошёл
public record PhotoResult(
    ChangeResult Result,
    int? PhotoId = null,
    string? Url = null,
    string? Error = null
);

public class ListingService(
    AppDbContext db,
    IPhotoStorage photos,
    ILogger<ListingService> logger)
{
    public const int MaxPhotosPerListing = 5;

    // Получение страницы объявлений
    public async Task<PagedResponse<ListingResponse>> GetPageAsync(
        int? districtId,
        decimal? maxPrice,
        int page,
        int pageSize,
        string sort)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = db.Listings
            .AsNoTracking()
            .Include(x => x.District)
            .Include(x => x.Photos)
            .AsQueryable();

        if (districtId is not null)
            query = query.Where(x => x.DistrictId == districtId);

        if (maxPrice is not null)
            query = query.Where(x => x.Price <= maxPrice);

        query = sort switch
        {
            "price_asc" => query.OrderBy(x => x.Price),
            "price_desc" => query.OrderByDescending(x => x.Price),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };

        var total = await query.CountAsync();

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResponse<ListingResponse>(
            items.Select(ToResponse).ToList(),
            total,
            page,
            pageSize
        );
    }

    // Объявления текущего пользователя
    public async Task<List<ListingResponse>> GetMineAsync(int userId)
    {
        var listings = await db.Listings
            .AsNoTracking()
            .Include(x => x.District)
            .Include(x => x.Photos)
            .Where(x => x.OwnerId == userId)
            .OrderBy(x => x.Id)
            .ToListAsync();

        return listings.Select(ToResponse).ToList();
    }

    // Получение одного объявления
    public async Task<ListingResponse?> GetAsync(int id)
    {
        var listing = await db.Listings
            .AsNoTracking()
            .Include(x => x.District)
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == id);

        return listing is null ? null : ToResponse(listing);
    }

    // Создание объявления
    public async Task<ListingResponse?> CreateAsync(
        CreateListingRequest request,
        int ownerId)
    {
        var districtExists = await db.Districts
            .AnyAsync(x => x.Id == request.DistrictId);

        if (!districtExists)
            return null;

        var listing = new Listing
        {
            Title = request.Title,
            Price = request.Price,
            Rooms = request.Rooms,
            DistrictId = request.DistrictId,
            Address = request.Address,
            CreatedAt = DateTime.UtcNow,
            OwnerId = ownerId
        };

        db.Listings.Add(listing);
        await db.SaveChangesAsync();

        var created = await db.Listings
            .AsNoTracking()
            .Include(x => x.District)
            .Include(x => x.Photos)
            .FirstAsync(x => x.Id == listing.Id);

        return ToResponse(created);
    }

    // Изменение объявления
    public async Task<ChangeResult> UpdateAsync(
        int id,
        UpdateListingRequest request,
        int userId,
        bool isAdmin = false)
    {
        var listing = await db.Listings.FindAsync(id);

        if (listing is null)
            return ChangeResult.NotFound;

        if (!isAdmin && listing.OwnerId != userId)
            return ChangeResult.Forbidden;

        listing.Title = request.Title;
        listing.Price = request.Price;
        listing.Rooms = request.Rooms;
        listing.DistrictId = request.DistrictId;
        listing.Address = request.Address;

        await db.SaveChangesAsync();

        return ChangeResult.Ok;
    }

    // Удаление объявления вместе со всеми файлами фотографий
    public async Task<ChangeResult> DeleteAsync(
        int id,
        int userId,
        bool isAdmin = false)
    {
        var listing = await db.Listings
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (listing is null)
            return ChangeResult.NotFound;

        if (!isAdmin && listing.OwnerId != userId)
            return ChangeResult.Forbidden;

        var urls = listing.Photos.Select(p => p.Url).ToList();
        if (!string.IsNullOrEmpty(listing.PhotoUrl) && !urls.Contains(listing.PhotoUrl))
        {
            urls.Add(listing.PhotoUrl);
        }

        db.Listings.Remove(listing);
        await db.SaveChangesAsync();

        foreach (var url in urls)
            photos.Delete(url);

        return ChangeResult.Ok;
    }

    // Загрузка фотографии со всеми проверками (владелец/Admin, лимит 5 фото, PhotoRules, сохранение)
    public async Task<PhotoResult> SetPhotoAsync(
        int id,
        int userId,
        IFormFile file,
        bool isAdmin = false,
        CancellationToken ct = default)
    {
        var listing = await db.Listings
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (listing is null)
            return new(ChangeResult.NotFound);

        if (!isAdmin && listing.OwnerId != userId)
        {
            logger.LogWarning(
                "Пользователь {UserId} пытался сменить фото чужого объявления {ListingId}",
                userId,
                id);
            return new(ChangeResult.Forbidden);
        }

        if (listing.Photos.Count >= MaxPhotosPerListing)
        {
            return new(
                ChangeResult.Ok,
                Error: $"Максимум {MaxPhotosPerListing} фотографий на объявление");
        }

        var error = PhotoRules.Check(file);
        if (error is not null)
            return new(ChangeResult.Ok, Error: error);

        var url = await photos.SaveAsync(file, ct);

        var photo = new ListingPhoto
        {
            ListingId = id,
            Url = url
        };

        listing.Photos.Add(photo);

        if (string.IsNullOrEmpty(listing.PhotoUrl))
        {
            listing.PhotoUrl = url;
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Фото {Url} добавлено к объявлению {ListingId}", url, id);
        return new(ChangeResult.Ok, PhotoId: photo.Id, Url: url);
    }

    // Удаление конкретной фотографии по photoId
    public async Task<ChangeResult> DeletePhotoByIdAsync(
        int listingId,
        int photoId,
        int userId,
        bool isAdmin = false)
    {
        var listing = await db.Listings
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == listingId);

        if (listing is null)
            return ChangeResult.NotFound;

        if (!isAdmin && listing.OwnerId != userId)
            return ChangeResult.Forbidden;

        var photo = listing.Photos.FirstOrDefault(p => p.Id == photoId);
        if (photo is null)
            return ChangeResult.NotFound;

        var deletedUrl = photo.Url;
        listing.Photos.Remove(photo);
        db.ListingPhotos.Remove(photo);

        if (listing.PhotoUrl == deletedUrl)
        {
            listing.PhotoUrl = listing.Photos.FirstOrDefault()?.Url;
        }

        await db.SaveChangesAsync();
        photos.Delete(deletedUrl);

        logger.LogInformation("Фото {Url} удалено из объявления {ListingId}", deletedUrl, listingId);
        return ChangeResult.Ok;
    }

    // Удаление всех фото объявления
    public async Task<ChangeResult> DeleteAllPhotosAsync(
        int listingId,
        int userId,
        bool isAdmin = false)
    {
        var listing = await db.Listings
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == listingId);

        if (listing is null)
            return ChangeResult.NotFound;

        if (!isAdmin && listing.OwnerId != userId)
            return ChangeResult.Forbidden;

        var urls = listing.Photos.Select(p => p.Url).ToList();
        if (!string.IsNullOrEmpty(listing.PhotoUrl) && !urls.Contains(listing.PhotoUrl))
        {
            urls.Add(listing.PhotoUrl);
        }

        db.ListingPhotos.RemoveRange(listing.Photos);
        listing.Photos.Clear();
        listing.PhotoUrl = null;

        await db.SaveChangesAsync();

        foreach (var url in urls)
            photos.Delete(url);

        return ChangeResult.Ok;
    }

    // Преобразование сущности в ответ API
    private static ListingResponse ToResponse(Listing listing)
    {
        var photosList = listing.Photos
            .OrderBy(p => p.Id)
            .Select(p => new ListingPhotoDto(p.Id, p.Url))
            .ToList();

        if (photosList.Count == 0 && !string.IsNullOrEmpty(listing.PhotoUrl))
        {
            photosList.Add(new ListingPhotoDto(0, listing.PhotoUrl));
        }

        var coverUrl = listing.PhotoUrl ?? photosList.FirstOrDefault()?.Url;

        return new ListingResponse(
            listing.Id,
            listing.Title,
            listing.Price,
            listing.Rooms,
            listing.DistrictId,
            listing.District?.Name ?? "",
            listing.Address,
            listing.CreatedAt,
            listing.OwnerId,
            coverUrl,
            photosList
        );
    }

      // Тестовый список
    public async Task<List<string>> BadListAsync()
    {
        var listings = await db.Listings
            .Include(l => l.District)
            .ToListAsync();

        return listings
            .Select(l => $"{l.Title} — {l.District!.Name}")
            .ToList();
    }
}
