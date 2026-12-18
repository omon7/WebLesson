using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace ListingsApi.Services;

public class LocalPhotoStorage(IWebHostEnvironment env) : IPhotoStorage
{
    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        var name = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var uploadsDir = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(uploadsDir);

        var path = Path.Combine(uploadsDir, name);
        await using var stream = File.Create(path);
        await file.CopyToAsync(stream, ct);

        return $"/uploads/{name}";
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrWhiteSpace(env.WebRootPath) || string.IsNullOrWhiteSpace(url))
            return;

        var relativePath = url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.Combine(env.WebRootPath, relativePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
