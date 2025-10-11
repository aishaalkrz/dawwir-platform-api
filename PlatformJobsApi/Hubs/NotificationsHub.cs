using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace PlatformJobsApi.Hubs
{
    [Authorize]
    public class NotificationsHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            // userId من الـJWT
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                         ?? Context.User?.FindFirst("sub")?.Value
                         ?? Context.User?.FindFirst("userid")?.Value;

            if (!string.IsNullOrWhiteSpace(userId))
                await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");

            // اختياري فقط: انضمام تلقائي حسب claim قديمة إن وُجدت
            var companies =
    Context.User?.FindFirst("company_member_ids")?.Value ??
    Context.User?.FindFirst("company_manager_ids")?.Value ??
    Context.User?.FindFirst("company_ids")?.Value; // توافقًا للخلف

            if (!string.IsNullOrWhiteSpace(companies))
            {
                foreach (var c in companies.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"company:{c.Trim()}");
            }

            await base.OnConnectedAsync();
        }

        // ✅ انضمام ديناميكي تستدعيه الواجهة بعد الاتصال
        public Task JoinCompany(int companyId)
            => Groups.AddToGroupAsync(Context.ConnectionId, $"company:{companyId}");

        // ✅ مغادرة ديناميكية (للانتقال بين شركات أو تغيير الحساب)
        public Task LeaveCompany(int companyId)
            => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"company:{companyId}");
    }
}
