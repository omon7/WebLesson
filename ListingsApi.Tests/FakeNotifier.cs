using ListingsApi.Data.Entities;
using ListingsApi.Services;

namespace ListingsApi.Tests;

public class FakeNotifier : IListingNotifier
{
    public List<string> Events { get; } = [];

    public Task CreatedAsync(Listing l)
    {
        Events.Add($"created:{l.Id}");
        return Task.CompletedTask;
    }

    public Task UpdatedAsync(Listing l)
    {
        Events.Add($"updated:{l.Id}");
        return Task.CompletedTask;
    }

    public Task DeletedAsync(int id, string title)
    {
        Events.Add($"deleted:{id}");
        return Task.CompletedTask;
    }
}

