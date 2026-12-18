using ListingsApi.Data;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Background;

public class OrphanPhotosCleaner(
    IServiceScopeFactory scopes,
    IWebHostEnvironment env,
    ILogger<OrphanPhotosCleaner> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                if (string.IsNullOrWhiteSpace(env.WebRootPath))
                    continue;

                var uploadsDir = Path.Combine(env.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsDir))
                    continue;

                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var mainUrls = await db.Listings
                    .Where(l => l.PhotoUrl != null)
                    .Select(l => l.PhotoUrl!)
                    .ToListAsync(stoppingToken);

                var galleryUrls = await db.ListingPhotos
                    .Select(p => p.Url)
                    .ToListAsync(stoppingToken);

                var activeFiles = mainUrls
                    .Concat(galleryUrls)
                    .Select(Path.GetFileName)
                    .Where(name => !string.IsNullOrEmpty(name))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var allFiles = Directory.GetFiles(uploadsDir);
                var orphanFiles = allFiles
                    .Where(path => !activeFiles.Contains(Path.GetFileName(path)))
                    .ToList();

                logger.LogInformation("Ночная уборка: нашёл {Count} файлов-сирот", orphanFiles.Count);

                foreach (var filePath in orphanFiles)
                {
                    File.Delete(filePath);
                    logger.LogInformation("Удалён файл-сирота: {File}", Path.GetFileName(filePath));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Ошибка фоновой уборки файлов");
            }
        }
    }
}
