using PlatformJobsApi.Models;

namespace PlatformJobsApi.Services.Interfaces
{
    public interface INotificationService
    {
        Task NotifyJobAppliedAsync(Order order, int actorUserId);
        Task NotifyApplicationStatusChangedAsync(Order order, string newStatus, int actorUserId);

        Task<List<Notification>> GetUserNotificationsAsync(int userId, bool onlyUnread = false);
        Task<bool> MarkAsReadAsync(int notificationId, int userId);
        Task<int> MarkAllAsReadAsync(int userId);
    }
}
