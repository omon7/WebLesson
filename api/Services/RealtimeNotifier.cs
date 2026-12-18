using ListingsApi.Data.Entities;
using ListingsApi.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ListingsApi.Services;

public class RealtimeNotifier(IHubContext<ListingsHub, IListingsClient> hub) : IListingNotifier
{
    public Task CreatedAsync(Listing l)
    {
        var payload = new ListingEvent(l.Id, l.Title, l.Price, l.DistrictId);
        return hub.Clients
            .Groups($"district-{l.DistrictId}", "all-listings")
            .ListingCreated(payload);
    }

    public Task UpdatedAsync(Listing l)
    {
        var payload = new ListingEvent(l.Id, l.Title, l.Price, l.DistrictId);
        return hub.Clients.All.ListingUpdated(payload);
    }

    public Task DeletedAsync(int id, string title) =>
        hub.Clients.All.ListingDeleted(new ListingDeletedEvent(id, title));
}
