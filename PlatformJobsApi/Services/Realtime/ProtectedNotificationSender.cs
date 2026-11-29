using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PlatformJobsApi.Data;
using PlatformJobsApi.Hubs;
using PlatformJobsApi.Services.Auth;

namespace PlatformJobsApi.Services.Realtime;

public sealed class ProtectedNotificationSender(PlatformJobsContext db, NotificationConnections connections,
    IHubContext<NotificationsHub> hub)
{
    public async Task<NotificationConnections.Connection> OpenAsync(HubCallerContext context)
    {
        try
        {
            var principal = context.User;
            if (principal?.Identity?.IsAuthenticated != true ||
                !int.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) || userId <= 0 ||
                !Guid.TryParse(principal.FindFirst(AccountTokenValidator.StampClaim)?.Value, out var stamp) || stamp == Guid.Empty ||
                !long.TryParse(principal.FindAll("exp").SingleOrDefault()?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var exp))
                throw new HubException("Notification authorization failed.");
            var connection = new NotificationConnections.Connection(context.ConnectionId, userId, stamp,
                DateTimeOffset.FromUnixTimeSeconds(exp), context.Abort);
            if (!await CanDeliverAsync(connection, null)) throw new HubException("Notification authorization failed.");
            // Owner is the existing notification recipient role. Do not expand HR/Recruiter access.
            var companies = await db.CompanyUsers.AsNoTracking()
                .Where(c => c.UserId == userId && c.Role.RoleScope == "Company" && c.Role.RoleName == "Owner")
                .Select(c => c.CompanyId).Distinct().ToArrayAsync(context.ConnectionAborted);
            foreach (var company in companies) connection.Companies.TryAdd(company, 0);
            if (connection.ExpiresAt <= DateTimeOffset.UtcNow) throw new HubException("Notification authorization failed.");
            connections.Add(connection);
            return connection;
        }
        catch
        {
            connections.Remove(context.ConnectionId);
            context.Abort();
            throw new HubException("Notification authorization failed.");
        }
    }

    public async Task SubscribeAsync(string connectionId, int companyId)
    {
        if (!connections.TryGet(connectionId, out var connection)) throw new HubException("Notification authorization failed.");
        if (!await CanDeliverAsync(connection, companyId))
            throw new HubException("Company subscription is not authorized.");
        connection.Companies.TryAdd(companyId, 0);
    }

    public void Unsubscribe(string connectionId, int companyId)
    {
        if (connections.TryGet(connectionId, out var connection)) connection.Companies.TryRemove(companyId, out _);
    }

    public Task SendUserAsync(int userId, string method, object payload) => SendAsync(userId, null, method, payload);
    public Task SendCompanyAsync(int companyId, string method, object payload) => SendAsync(null, companyId, method, payload);

    private async Task SendAsync(int? userId, int? companyId, string method, object payload)
    {
        foreach (var connection in connections.Snapshot())
        {
            if (userId.HasValue && connection.UserId != userId.Value) continue;
            if (companyId.HasValue && !connection.Companies.ContainsKey(companyId.Value)) continue;
            // Every delivery checks the current database, including idle long-lived connections.
            if (!await CanDeliverAsync(connection, companyId))
            {
                connections.Reject(connection);
                continue;
            }
            await hub.Clients.Client(connection.Id).SendCoreAsync(method, new[] { payload });
        }
    }

    private async Task<bool> CanDeliverAsync(NotificationConnections.Connection connection, int? companyId)
    {
        try
        {
            if (connection.ExpiresAt <= DateTimeOffset.UtcNow) return false;
            if (!await db.Users.AsNoTracking().AnyAsync(u => u.UserId == connection.UserId && u.IsActive && u.SecurityStamp == connection.Stamp))
                return false;
            var companyAllowed = !companyId.HasValue || await db.CompanyUsers.AsNoTracking().AnyAsync(c =>
                c.UserId == connection.UserId && c.CompanyId == companyId.Value &&
                c.Role.RoleScope == "Company" && c.Role.RoleName == "Owner");
            return companyAllowed && connection.ExpiresAt > DateTimeOffset.UtcNow;
        }
        catch
        {
            // No database exception details or token-only fallback; the recipient gets no payload.
            return false;
        }
    }
}
