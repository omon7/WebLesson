using ListingsApi.Data;
using ListingsApi.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Background;

public class StatsBroadcaster(
    IServiceScopeFactory scopes,
    IHubContext<ListingsHub, IListingsClient> hub,
    ILogger<StatsBroadcaster> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var total = await db.Listings.CountAsync(stoppingToken);

                await hub.Clients.All.Stats(new StatsEvent(total, DateTime.UtcNow));
                logger.LogDebug("Статистика отправлена: {Total}", total);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Ошибка фоновой задачи статистики");
            }
        }
    }
}
