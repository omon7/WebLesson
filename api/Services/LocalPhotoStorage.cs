using Microsoft.Extensions.Options;

namespace ListingsApi.Services;

public class LocalPhotoStorage(IOptions<StorageOptions> options, IHostEnvironment env) : IPhotoStorage
{
    private readonly string _dir = options.Value.GetFullPath(env);

    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_dir);
        var name = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        var path = Path.Combine(_dir, name);
        await using var stream = File.Create(path);
        await file.CopyToAsync(stream, ct);
        return $"/uploads/{name}";
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        var fileName = Path.GetFileName(url);
        if (string.IsNullOrEmpty(fileName))
            return;

        var path = Path.Combine(_dir, fileName);
        if (File.Exists(path))
            File.Delete(path);
    }
}
