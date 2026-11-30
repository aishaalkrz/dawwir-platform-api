using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using PlatformJobsApi.Services.Realtime;

namespace PlatformJobsApi.Hubs;

[Authorize]
public sealed class NotificationsHub(ProtectedNotificationSender delivery, NotificationConnections connections) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var session = await delivery.OpenAsync(Context);
        // Personal subscriptions are derived only from the validated identity, never client input.
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{session.UserId}");
        foreach (var companyId in session.Companies.Keys)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"company:{companyId}");
        await base.OnConnectedAsync();
    }

    public async Task JoinCompany(int companyId)
    {
        await delivery.SubscribeAsync(Context.ConnectionId, companyId);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"company:{companyId}");
    }

    public async Task LeaveCompany(int companyId)
    {
        delivery.Unsubscribe(Context.ConnectionId, companyId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"company:{companyId}");
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
