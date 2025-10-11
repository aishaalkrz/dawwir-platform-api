using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PlatformJobsApi.Hubs
{
    [Authorize]
    public class NotificationsHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirst("sub")?.Value
                      ?? Context.User?.FindFirst("userid")?.Value;
            if (!string.IsNullOrWhiteSpace(userId))
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");

            // في حال تود إضافة المستخدم لمجموعات الشركات التي يتبعها (اختياري):
            var companies = Context.User?.FindFirst("company_ids")?.Value; // مثال: "12,18"
            if (!string.IsNullOrWhiteSpace(companies))
            {
                foreach (var c in companies.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"company:{c.Trim()}");
            }

            await base.OnConnectedAsync();
        }
    }
}
