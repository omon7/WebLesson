namespace ListingsApi.Hubs;

public interface IListingsClient
{
    Task ListingCreated(ListingEvent listing);
    Task ListingUpdated(ListingEvent listing);
    Task ListingDeleted(ListingDeletedEvent listing);
    Task Stats(StatsEvent stats);
}

public record ListingEvent(int Id, string Title, decimal Price, int DistrictId);
public record ListingDeletedEvent(int Id, string Title);
public record StatsEvent(int Total, DateTime At);
