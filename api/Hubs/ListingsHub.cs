using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ListingsApi.Hubs;

[Authorize]
public class ListingsHub : Hub<IListingsClient>
{
    public override async Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext();
        var districtRaw = http?.Request.Query["district"].ToString();

        if (int.TryParse(districtRaw, out var districtId) && districtId > 0)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"district-{districtId}");
        }
        else
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "all-listings");
        }

        await base.OnConnectedAsync();
    }

    // Позволяет клиенту переключить район без полного разрыва соединения
    public async Task SetDistrictFilter(int? districtId)
    {
        // Выходим из общих/предыдущих групп
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "all-listings");
        for (var i = 1; i <= 50; i++)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"district-{i}");
        }

        if (districtId is > 0)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"district-{districtId}");
        }
        else
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "all-listings");
        }
    }
}
