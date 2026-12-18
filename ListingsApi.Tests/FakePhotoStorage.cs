using ListingsApi.Services;
using Microsoft.AspNetCore.Http;

namespace ListingsApi.Tests;

public class FakePhotoStorage : IPhotoStorage
{
    public List<string> Saved { get; } = [];
    public List<string> Deleted { get; } = [];

    public Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        Saved.Add(file.FileName);
        return Task.FromResult($"/uploads/{file.FileName}");
    }

    public void Delete(string? url)
    {
        if (!string.IsNullOrWhiteSpace(url))
            Deleted.Add(url);
    }
}
