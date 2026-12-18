using ListingsApi.Data.Entities;

namespace ListingsApi.Services;

public interface IListingNotifier
{
    Task CreatedAsync(Listing listing);
    Task UpdatedAsync(Listing listing);
    Task DeletedAsync(int id, string title);
}
