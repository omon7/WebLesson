namespace ListingsApi.Contracts;

// Общие поля для создания и редактирования объявления
public interface IListingFields
{
    string Title { get; }
    decimal Price { get; }
    int Rooms { get; }
    int DistrictId { get; }
    string? Address { get; }
}

public record CreateListingRequest(
    string Title,
    decimal Price,
    int Rooms,
    int DistrictId,
    string? Address
) : IListingFields;

public record UpdateListingRequest(
    string Title,
    decimal Price,
    int Rooms,
    int DistrictId,
    string? Address
) : IListingFields;

public record ListingPhotoDto(
    int Id,
    string Url
);

public record ListingResponse(
    int Id,
    string Title,
    decimal Price,
    int Rooms,
    int DistrictId,
    string DistrictName,
    string? Address,
    DateTime CreatedAt,
    int? OwnerId,
    string? PhotoUrl,
    List<ListingPhotoDto> Photos
);

public record DistrictResponse(
    int Id,
    string Name,
    int ListingsCount
);

// Ответ с одной страницей объявлений
public record PagedResponse<T>(
    List<T> Items,
    int Total,
    int Page,
    int PageSize
);

// Ответ после загрузки фотографии
public record PhotoResponse(
    int Id,
    string PhotoUrl
);
