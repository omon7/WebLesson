using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Services;

public enum ChangeResult
{
    Ok,
    NotFound,
    Forbidden
}

public class ListingService
{
    private readonly AppDbContext db;

    public ListingService(AppDbContext db)
    {
        this.db = db;
    }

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
            .AsQueryable();

        // Фильтрация
        if (districtId is not null)
            query = query.Where(x => x.DistrictId == districtId);

        if (maxPrice is not null)
            query = query.Where(x => x.Price <= maxPrice);

        // Сортировка
        query = sort switch
        {
            "price_asc" => query.OrderBy(x => x.Price),
            "price_desc" => query.OrderByDescending(x => x.Price),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };

        // Общее количество
        var total = await query.CountAsync();

        // Получение одной страницы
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
            .FirstAsync(x => x.Id == listing.Id);

        return ToResponse(created);
    }

    // Изменение объявления
    public async Task<ChangeResult> UpdateAsync(
        int id,
        UpdateListingRequest request,
        int userId)
    {
        var listing = await db.Listings.FindAsync(id);

        if (listing is null)
            return ChangeResult.NotFound;

        if (listing.OwnerId != userId)
            return ChangeResult.Forbidden;

        listing.Title = request.Title;
        listing.Price = request.Price;
        listing.Rooms = request.Rooms;
        listing.DistrictId = request.DistrictId;
        listing.Address = request.Address;

        await db.SaveChangesAsync();

        return ChangeResult.Ok;
    }

    // Удаление объявления
    public async Task<ChangeResult> DeleteAsync(
        int id,
        int userId)
    {
        var listing = await db.Listings.FindAsync(id);

        if (listing is null)
            return ChangeResult.NotFound;

        if (listing.OwnerId != userId)
            return ChangeResult.Forbidden;

        db.Listings.Remove(listing);
        await db.SaveChangesAsync();

        return ChangeResult.Ok;
    }

    // Проверка владельца объявления
    public async Task<ChangeResult> CheckOwnerAsync(int id, int userId)
    {
        var listing = await db.Listings.FindAsync(id);

        if (listing is null)
            return ChangeResult.NotFound;

        return listing.OwnerId == userId
            ? ChangeResult.Ok
            : ChangeResult.Forbidden;
    }

    // Сохранение адреса фотографии в базе
    public async Task SetPhotoAsync(int id, string url)
    {
        var listing = await db.Listings.FindAsync(id);

        if (listing is null)
            throw new InvalidOperationException("Объявление не найдено");

        listing.PhotoUrl = url;

        await db.SaveChangesAsync();
    }

    // Преобразование сущности в ответ API
    private static ListingResponse ToResponse(Listing listing)
    {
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
            listing.PhotoUrl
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